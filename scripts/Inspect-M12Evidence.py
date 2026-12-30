"""Read-only checks and M13 observations from local M12 product runs. Python 3.10+."""

import argparse
import hashlib
import json
import math
from pathlib import Path


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def child(root, name):
    path = (root / name).resolve(strict=True)
    require(path.is_relative_to(root), f"evidence outside {root}")
    return path


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for data in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(data)
    return digest.hexdigest().upper()


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def checked_files(root, files):
    expected = {row["path"] for row in files}
    require(len(files) == len(expected), "duplicate inventory entry")
    require(expected == {p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file()},
            f"inventory changed in {root}")
    for row in files:
        path = child(root, row["path"])
        require(path.stat().st_size == row.get("size", path.stat().st_size) and sha(path) == row["sha256"], path)


def phase(base, product, name):
    records, result = [], {}
    for round_id in range(2):
        folder = child(base, f"route-{round_id}")
        record = load(child(folder, name + "-input.json"))
        ready = load(child(folder, name + "-ready.json"))
        frames = load(child(folder, name + "-frames.json"))
        digest = child(folder, name + "-events.sha256").read_text().strip()
        report = load(child(folder, record["log"]))
        game = report["game"]
        route = game["route"]
        segments = route["segments"]
        require(frames["PlanHash"] == game["planHash"] == ready["PlanHash"] == product["Hash"] and
                frames["Identity"] == product["Identity"] and ready["Run"] == route["run"] and
                ready["Session"] == segments[0]["session"] and report["sessionId"] == segments[-1]["session"] and
                ready["Ticks"] >= 2 and ready["Frames"] >= 3, f"{name} run identity")
        require(report["exitCode"] == report["validationWarnings"] == report["validationErrors"] == 0 and
                not report["shutdownErrors"] and game["dx11DebugLayerEnabled"] and
                report["tick"] == sum(s["ticks"] for s in segments) and
                game["landedHits"] == game["impactRequests"] == sum(s["hits"] for s in segments) and
                game["landedHits"] == int(name == "continue" and not product["Flat"]), f"{name} outcome")
        costs = frames["costs"]
        require(report["renderedFrames"] == len(costs) == sum(s["frames"] for s in segments) and
                all(item["HostFrame"] == n and item["Completed"] and item["Counters"]["Presents"] == 1
                    for n, item in enumerate(costs, 1)), f"{name} presentation sequence")
        require([i["frame"] for i in record["inputs"]] == list(range(1, len(record["inputs"]) + 1)),
                f"{name} input sequence")
        records.append((digest, record["inputs"], record["marks"], route["revision"], route["writes"],
                        [(s["level"], s["operation"], s["checkpoint"], s["ticks"], s["hits"]) for s in segments]))
        if round_id == 0:
            result["screens"] = {label: sha(child(folder, f"{name}-{label}.bmp")) for label in record["shots"]}
            continue

        # The second run replays the exact input recording without diagnostic screenshots.
        require(all(not s["IncludesDiagnosticCapture"] for s in costs), "capture on measurement pass")
        times = sorted(s["CpuWallMilliseconds"] for s in costs)
        memory = report["memoryCheckpoints"]["samples"]
        ledgers = report["resourceMemory"]["samples"]
        result.update(
            events=digest, marks=record["marks"], frames=len(costs), ticks=report["tick"],
            revision=route["revision"], writes=route["writes"], restores=route["restores"],
            hits=game["landedHits"], sound={k: game[k] for k in
                ("interfacePlayed", "effectsPlayed", "audioUnavailable", "cuesDropped")},
            presentationCpuMs={f"p{q}": times[math.ceil(len(times)*q/100)-1] for q in (50, 95, 99)},
            presentationOwnerBytes=sum(c["OwnerThreadAllocatedBytes"] for c in costs),
            uploads={k: sum(c["Counters"][k] for c in costs) for k in costs[0]["Counters"]
                     if k.endswith("UploadedBytes")},
            privateBytes={s["checkpoint"]: s["privateBytes"] for s in memory},
            logicalRendererBytes={s["checkpoint"]: {d["domain"]: d["logicalBytes"] for d in s["ledger"]["domains"]}
                                  for s in ledgers if s.get("ledger")},
        )
    require(records[0] == records[1], f"{name} replay divergence")
    return result


def inspect(directory):
    root = directory.resolve(strict=True)
    evidence, = root.glob("*/m12.json")
    base = evidence.parent
    info = load(evidence)
    package = child(base, info["portable"])
    index = child(package, "game.index.json")
    seal = load(index)
    archive = info["archive"]
    receipt = info["receipt"]
    sdk = child(root, "sdk")
    inventory = child(sdk, "ncma-game-sdk.json")
    checked_files(sdk, [{"path": row["Path"], "size": row["Bytes"], "sha256": row["Sha256"]}
                        for row in load(inventory)] + [{"path": inventory.name, "sha256": sha(inventory)}])
    require(sha(index) == info["Identity"] == archive["Payload"] == receipt["Artifact"]["Identity"] and
            seal["projectId"] == info["ProjectId"] and seal["planHash"] == info["Hash"] and
            sha(child(base, archive["Zip"])) == archive["Sha256"], "product or archive changed")
    checked_files(package, seal["files"] + [{"path": index.name, "sha256": info["Identity"]}])
    checked_files(child(base, "Source"), [{"path": Path(path).as_posix(), "sha256": digest}
                  for path, digest in (item.rsplit("|", 1) for item in info["SourceFiles"])])
    external = load(child(base, "relocated.json"))
    origin = "bundled" if info["mode"] == "SelfContained" else "shared-net8"
    require(external["runtimeOrigin"] == origin and external["Exit"] == 0 and
            external["PlanHash"] == info["Hash"] and external["Identity"] == info["Identity"] and
            receipt["CandidateRun"]["Passed"] and receipt["InstalledRun"]["Passed"] and
            sha(child(base, "preview.json")) == info["trial"]["ReportHash"], "launch evidence")
    steps = {n: phase(base, info, n) for n in ("retry", "continue", "recover", "reopen")}
    require([(s["revision"], s["writes"], s["restores"]) for s in steps.values()] ==
            [(2, 2, 0), (4, 2, 0), (11, 1, 1), (11, 0, 0)], "checkpoint or recovery state")
    return dict(directory=root.name, product=info["Label"], mode=info["mode"], sdk=sha(inventory),
                toolchain=receipt["Target"]["Toolchain"], inputs=info["InputHash"], recipe=info["RecipeHash"],
                plan=info["Hash"], payload=info["Identity"], zip=archive["Sha256"], zipBytes=archive["Bytes"],
                runtime=origin, display=info["game"]["Display"], steps=steps)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("roots", type=Path, nargs="+", help="Windows game evidence folders containing sdk/")
    print(json.dumps([inspect(root) for root in parser.parse_args().roots], ensure_ascii=False, indent=2))
