"""Build a self-contained side-by-side view from verified M14 framebuffer data."""
import argparse
import base64
import json
from pathlib import Path
import runpy
import zlib

evidence = runpy.run_path(str(Path(__file__).with_name("Inspect-M14Evidence.py")))
graphics = runpy.run_path(str(Path(__file__).with_name("Inspect-M14Graphics.py")))
require, child, sha, checked = (evidence[k] for k in ("require", "child", "sha", "checked"))


def view(summary_path):
    # The report and raw evidence are local outputs of Test-M14Windows/Review.
    # Re-check both targets against the reference and the masks, even if a
    # previous report said they matched. Never include user paths in the page.
    results = checked(summary_path.parent, summary_path.name)
    root = Path(results["sourceDirectory"]).resolve(strict=True)
    require(summary_path.is_relative_to(child(root, "logs")) and results["schema"] == 1 and
            results["scope"] in ("functional", "measurement", "full"), "not an M14 report")
    batch = checked(root, "batch.json")
    policy = Path(__file__).resolve().parents[1] / "tests/M14/graphics-policy.json"
    require(batch == results["batch"] and batch["policy"] == sha(policy), "policy or test batch changed")
    data = dict(build=batch["configuration"], runtime=batch["runtime"], policy=checked(policy.parent, policy.name),
                deployment=batch["deployment"], source=sha(summary_path), modes={}, buffers={})
    for mode in ("guard", "console", "scene", "ui"):
        group = {}
        for api in ("Vulkan", "OpenGL"):
            counts = evidence["compare_frames"](root, policy, mode, api)
            require(counts == results["images"][api][mode], "image report changed")
            report = checked(root, f"diff/{mode}-{api}/diff.json")
            for name, row in report["frames"].items():
                record = group.setdefault(name, dict(name=name, ref=row["reference"], w=row["width"], h=row["height"]))
                require((record["ref"], record["w"], record["h"]) ==
                        (row["reference"], row["width"], row["height"]), "different references")
                record[api] = {k: row[k] for k in ("actual", "changed", "over", "peak", "hudPeak",
                                                  "unmatchedFraction", "interiorFraction", "worstTile") if k in row}
        for key, api in evidence["APIS"].items():
            if mode in ("console", "guard"):
                path = f"{mode.title()}/{key}/route-0"
            else:
                path = ("scene" if mode == "scene" else "validation") + "-" + api
            frames, _, _ = graphics["load_frames"](child(root, path), mode, api)
            require(frames.keys() == group.keys(), "missing frames")
            for name, pixels in frames.items():
                raw = pixels.tobytes()
                digest = group[name]["ref"] if key == "dx11" else group[name][api]["actual"]
                require(graphics["digest"](raw) == digest, "changed readback")
                if digest not in data["buffers"]:
                    data["buffers"][digest] = base64.b64encode(zlib.compress(raw, 6)).decode("ascii")
        data["modes"][mode] = list(group.values())
    return data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("summary", type=Path, help="logs/Review-*/report/summary.json")
    parser.add_argument("output", type=Path, help="new local .html file")
    args = parser.parse_args()
    require(args.output.suffix.lower() == ".html" and not args.output.exists(), "choose a new HTML file")
    data = view(args.summary.resolve(strict=True))
    template = Path(__file__).with_name("M14Frames.html").read_text(encoding="utf-8")
    require(template.count("@@M14_DATA@@") == 1, "template data slot")
    payload = json.dumps(data, separators=(",", ":"), allow_nan=False).replace("<", "\\u003c")
    with args.output.open("x", encoding="utf-8", newline="\n") as stream:
        stream.write(template.replace("@@M14_DATA@@", payload))
    print(f'{sum(len(group) for group in data["modes"].values())} frames, '
          f'{len(data["buffers"])} unique buffers, {args.output.stat().st_size} bytes')


if __name__ == "__main__":
    main()
