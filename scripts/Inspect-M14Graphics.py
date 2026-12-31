"""Compare M14 framebuffer evidence. Requires Python 3.10+ and NumPy, no image codec."""
import argparse
import hashlib
import json
import re
import struct
from pathlib import Path

import numpy as np


def require(predicate, message):
    if not predicate:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def read(path):
    return json.loads(path.read_bytes())


def rgba(data, width, height):
    require(0 < width <= 4096 and 0 < height <= 4096 and len(data) == width * height * 4, "RGBA size")
    return np.frombuffer(data, dtype=np.uint8).reshape(height, width, 4)


def bitmap(path):
    # The test host writes top-down BGRA with alpha. Generic BMP decoders may drop alpha.
    data = path.read_bytes()
    magic, size, _, offset, header, w, h, planes, bits, codec = struct.unpack_from("<2sIIIIiiHHI", data)
    require((magic, size, offset, header, planes, bits, codec) == (b"BM", len(data), 54, 40, 1, 32, 0), "BMP header")
    return np.ascontiguousarray(rgba(data[54:], w, -h)[:, :, [2, 1, 0, 3]])


def edges(pixels, limit):
    mask = np.zeros(pixels.shape[:2], dtype=bool)
    for axis in (0, 1):
        high = np.abs(np.diff(pixels, axis=axis)).max(axis=2) >= limit
        mask.swapaxes(0, axis)[1:] |= high.swapaxes(0, axis)
        mask.swapaxes(0, axis)[:-1] |= high.swapaxes(0, axis)
    return mask


def dilate(mask, radius):
    side = 2 * radius + 1
    view = np.lib.stride_tricks.sliding_window_view(np.pad(mask, radius), (side, side))
    return view.any(axis=(2, 3))


def worst_tile(mask, step):
    return max(float(mask[y:y + step, x:x + step].mean())
               for y in range(0, mask.shape[0], step) for x in range(0, mask.shape[1], step))


def compare(a, b, mode, policy, store, *, verify=False):
    require(a.shape == b.shape, "resolution mismatch")
    left, right = a.astype(np.int16), b.astype(np.int16)
    diff = np.abs(left - right).astype(np.uint8)
    peak = diff.max(axis=2)
    record = dict(reference=digest(a.tobytes()), actual=digest(b.tobytes()),
                  width=a.shape[1], height=a.shape[0], peak=int(peak.max()),
                  changed=int(np.count_nonzero(peak)))
    ok = True
    masks = {}
    if mode in ("ui", "console"):
        tolerance = policy["ui"]["maximumChannelError"] if mode == "ui" else policy["replay"]["consoleMaximumChannelError"]
        over = peak > tolerance
        ok = not over.any()
    else:
        rules = policy["scene"]
        ref, test = (edges(v, rules["minimumContrastForEdge"]) for v in (left, right))
        near, other = (dilate(v, rules["edgeRadiusPixels"]) for v in (ref, test))
        unmatched = (test & ~near) | (ref & ~other)
        fraction = unmatched.sum() / max(1, np.count_nonzero(ref | test))
        interior = ~near
        missed = (peak > rules["interiorChannelError"]) & interior
        area = missed.sum() / max(1, np.count_nonzero(interior))
        over = unmatched | missed
        # Also check color at edges. A correctly located, recolored letter is still a defect.
        tile = worst_tile(peak > rules["interiorChannelError"], rules["tilePixels"])
        ok = (fraction <= rules["maximumUnmatchedEdgeFraction"] and
              area <= rules["maximumInteriorFractionOverLimit"] and tile <= rules["maximumTileFractionOverLimit"])
        masks.update(referenceEdges=ref, observedEdges=test, interior=interior, unmatched=unmatched)
        record.update(unmatchedFraction=float(fraction), interiorFraction=float(area), worstTile=tile)
        if mode == "scene":
            x, y, r, t = rules["hudRect"]
            expected = np.asarray(rules["hudRgba"])
            error = np.maximum(np.abs(left[y:t, x:r] - expected), np.abs(right[y:t, x:r] - expected)).max(axis=2)
            over[y:t, x:r] |= error > rules["hudMaximumChannelError"]
            record["hudPeak"] = int(error.max())
            ok = ok and record["hudPeak"] <= rules["hudMaximumChannelError"]
        else:
            # Fixed layout for the Guard HUD at the top of the replay viewport.
            hud = peak[:a.shape[0] // 5]
            record["hudPeak"] = int(hud.max())
            over[:hud.shape[0]] |= hud > policy["replay"]["guardHudMaximumChannelError"]
            ok = ok and record["hudPeak"] <= policy["replay"]["guardHudMaximumChannelError"]
    if mode in ("console", "guard"):
        ranges = []
        for v in (left, right):
            luma = (v[:, :, :3].astype(np.int32) @ [2126, 7152, 722]) // 10000
            ranges.append(int(luma.max() - luma.min()))
        record["luminanceRange"] = ranges
        ok = ok and min(ranges) >= policy["replay"]["minimumLuminanceRange"]
    record.update(over=int(over.sum()), passed=bool(ok))
    expected = dict(delta=diff, over=over, yx=np.argwhere(over).astype(np.uint16), **masks)
    if verify:
        with np.load(store, allow_pickle=False) as saved:
            require(sorted(saved.files) == sorted(expected), "mask list changed")
            for name, array in expected.items():
                value = saved[name]
                require(value.dtype == array.dtype and np.array_equal(value, array), f"{store} {name}")
    else:
        with store.open("xb") as output:
            np.savez_compressed(output, **expected)
    return record

def load_frames(root, mode, api):
    checks = {}
    images = {}
    if mode in ("console", "guard"):
        export = read(root.parent / "export.json")
        checks["content"] = export["sceneContent"]
        checks["input"] = export["input"]
        unique = set()
        for phase in ("retry", "continue", "recover", "reopen"):
            run = read(root / (phase + "-input.json"))
            frames = read(root / (phase + "-frames.json"))
            gpu = frames["Graphics"]
            require(gpu["Requested"] == gpu["Compiled"] == gpu["Actual"] == api and gpu["Validation"]
                    and not gpu["FailedStage"] and (api != "Vulkan" or gpu["SyncValidation"]), "replay API")
            require(frames["PlanHash"] == export["Hash"] and run["Reason"] == "completed", "replay plan")
            log = (root / (phase + "-events.sha256")).read_text(encoding="ascii")
            require(re.fullmatch("[0-9A-F]{64}", log), "event digest")
            checks[phase] = [log, run["inputs"], run["marks"], run["Tick"]]
            events = [i["step"]["Image"] for i in run["inputs"] if i["step"]["Image"]]
            require(sorted(run["shots"]) == sorted(events) and events, "missing capture")
            for key, expected in run["shots"].items():
                require(re.fullmatch(r"[A-Za-z0-9_-]+", key), "shot name")
                path = root / (phase + "-" + key + ".bmp")
                pixels = bitmap(path)
                require(digest(pixels.tobytes()) == expected, f"{path} digest")
                unique.add(expected)
                images[path.stem] = pixels
        require(len(list(root.glob("*.bmp"))) == len(images), "unexpected bitmap")
        return images, checks, len(unique)

    info = read(root / ("graphics.json" if mode == "ui" else "scene.json"))
    idx = ["Direct3D11", "Vulkan", "OpenGL"].index(api)
    stats = info["stats"]
    device = info["device" if mode == "ui" else "Device"]
    require(device["Backend"] == idx and device["PureUi"] == (mode == "ui") and device["Adapter"], "device")
    require(stats["Presents"] >= (26 if mode == "ui" else 465) and
            stats["ValidationErrors"] == stats["ValidationWarnings"] == 0, "graphics diagnostics")
    if mode == "ui":
        checks["mode"] = info["mode"]
        require(info["name"] == api and len(info["cases"]) >= 2, "UI probes")
        images["cache"] = rgba((root / "cache.rgba").read_bytes(), 256, 192)
        for row in info["cases"]:
            name = f"frame-{row['frame']}"
            raw = (root / (name + ".rgba")).read_bytes()
            require(digest(raw) == row["sha256"], f"{name} digest")
            images[name] = rgba(raw, row["FramebufferWidth"], row["FramebufferHeight"])
    else:
        checks["checks"] = info["checks"]
        require(info["checks"] >= 148 and info["group"] >= 10 and
                len(info["evidence"]) == 8 * info["group"], "missing scene cases")
        # Per-import clip GUIDs differ. Keep the fixture, pose order, clip time, skin and pass.
        joint = read(root / "joint-images.json")
        checks["clips"] = [[v["fixture"], v["time"], v["duration"]] for v in joint["evidence"]]
        checks["cases"] = [[r["index"], re.sub(r"-[a-f0-9]{32}$", "", r["label"]),
                            r["quality"], r["mode"], r["skin"]] for r in info["evidence"]]
        for i in range(info["group"]):
            for quality in ("Off", "Low", "Medium", "High"):
                name = f"joint-{i}-{quality}"
                images[name] = rgba((root / (name + ".rgba")).read_bytes(), 256, 256)
    require(len(list(root.glob("*.rgba"))) == len(images), "unexpected readback")
    return images, checks, len(images)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("ui", "scene", "console", "guard"))
    parser.add_argument("backend", choices=("Direct3D11", "Vulkan", "OpenGL"))
    parser.add_argument("reference", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    config = Path(__file__).resolve().parents[1] / "tests/M14/graphics-policy.json"
    policy = read(config)
    require(policy["schema"] == 1 and policy["reference"] == "Direct3D11", "policy")
    ref, context, count = load_frames(args.reference, args.mode, policy["reference"])
    other, observed, tests = load_frames(args.candidate, args.mode, args.backend)
    require(context == observed and ref.keys() == other.keys(), "inputs, events or frame keys differ")
    if args.mode in ("console", "guard"):
        require(min(count, tests) >= policy["replay"]["minimumDistinctFrames"], "insufficient unique frames")
    args.output.mkdir(parents=True, exist_ok=False)
    rows = {k: compare(a, other[k], args.mode, policy, args.output / (k + ".npz")) for k, a in ref.items()}
    report = dict(schema=1, mode=args.mode, backend=args.backend, policy=digest(config.read_bytes()),
                  pairedState=digest(json.dumps(context, sort_keys=True).encode()), frames=rows,
                  passed=all(v["passed"] for v in rows.values()))
    (args.output / "diff.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(args.mode, args.backend, len(rows), "images, maximum channel difference",
          max(v["peak"] for v in rows.values()), "failed", [k for k, v in rows.items() if not v["passed"]])
    return 0 if report["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
