"""Check local M13 Windows fixtures. No application, assembly or input recording is executed."""
import argparse
from collections import Counter
import csv
import hashlib
import json
import math
from pathlib import Path
import runpy
import struct
import zipfile

# Use the same F08 source, input, relocation and screenshot checks as M12.
m12 = runpy.run_path(str(Path(__file__).with_name("Inspect-M12Evidence.py")))
require, child, sha = (m12[k] for k in ("require", "child", "sha"))
ROUTES = ("retry", "continue")
ARM = (False, True, True, False)


def load(path):
    require(path.stat().st_size <= 64 * 1024**2, "oversized evidence")
    return json.loads(path.read_text(encoding="utf-8-sig"))


def checked(root, name):
    return load(child(root, name))


def stream(path):
    require(56 <= path.stat().st_size <= 128 * 1024**2, "trace budget")
    data = path.read_bytes()
    require(data[:8] == b"NCMATR01" and hashlib.sha256(data[:-32]).digest() == data[-32:], "trace digest")
    offset, rows = 8, []
    while True:
        size, = struct.unpack_from("<i", data, offset)
        offset += 4
        end = offset + abs(size)
        require(0 < abs(size) <= 128 * 1024 and end <= len(data) - 32 and len(rows) <= 32769, "block bounds")
        value = json.loads(data[offset:end])
        if size < 0:
            require(end == len(data) - 32 and len(rows) > 1, "trace trailer")
            return rows[0], rows[1:], value
        view = value.get("View", {})
        if "SameDrawsAs" in view:
            previous = rows[-1]
            require(len(rows) > 1 and previous["Loop"]["Sequence"] == view["SameDrawsAs"] ==
                    value["Loop"]["Sequence"] - 1 and previous["View"]["Cache"] == view["Cache"] and
                    previous["Presentation"]["Generation"] == value["Presentation"]["Generation"] and
                    all(previous[key] == value[key] for key in ("Session", "World", "SourceLevel", "SourceGeneration"))
                    and not view["Scene"]["Draws"], "stale draw reference")
            view["Scene"]["Draws"] = previous["View"]["Scene"]["Draws"]
        if "Scene" in view:
            scene = view["Scene"]
            require(scene["Frame"] == value["Presentation"]["HostFrame"] and len(scene["Draws"]) <= 160 and
                    len(scene["Draws"]) + scene["Omitted"] == scene["Cpu"]["GeometryDraws"] +
                    scene["Cpu"]["ShadowDraws"], "draw count")
        rows.append(value)
        offset = end


def stats(frames, frequency, budget=40):
    values = []
    streak = longest = exceeded = 0
    prev = 0
    for f in frames:
        loop = f["Loop"]
        if loop["Sequence"] != prev + 1:
            streak = 0
        prev = loop["Sequence"]
        dt = loop["EndedTimestamp"] - loop["StartedTimestamp"]
        require(dt == sum(loop["Phases"].values()) and min(loop["Phases"].values()) >= 0, "invalid host clock")
        milliseconds = dt * 1000.0 / frequency
        values.append(milliseconds)
        streak = streak + 1 if milliseconds > budget else 0
        exceeded += int(milliseconds > budget)
        longest = max(longest, streak)
    values.sort()
    n = len(values)
    return {"Count": n, "Exceeded": exceeded if n else None, "LongestStreak": longest if n else None,
            "Max": max(values) if n else None,
            **{f"P{q}": values[math.ceil(n * q / 100) - 1] if n else None for q in (50, 95, 99)}}


def subset(a, b):
    return all(k in b and v == b[k] for k, v in a.items())


def activity(frames, header, art):
    frequency = header["Frequency"]
    ownership, scene_calls, shadow_calls, skin_calls, repeats, quanta = [], 0, 0, 0, 0, 0
    layouts, ui_bytes, stable_bytes, last_ui, last_revision, last_layout = 0, 0, 0, None, None, None
    batch_bytes, character_steps, planes = 0, 0, 0
    by_loop = {f["Loop"]["Sequence"]: f for f in frames}
    markers = {e["Loop"]: e["Name"] for e in art["Markers"]}
    valid, targets, records = {}, set(), []
    for f in frames:
        loop = f["Loop"]["Sequence"]
        view = f.get("View", {})
        presentation = f.get("Presentation", {})
        for key in ("Current", "LastResolved"):
            sample = f.get("FrameGpu", {}).get(key)
            if sample and sample["State"] == 3:
                k = sample["Generation"], sample["Sequence"]
                origin = sample["Generation"], sample["OriginFrame"]
                value = origin, sample["Milliseconds"]
                require(sample["Generation"] == presentation["Generation"] and
                        sample["OriginFrame"] <= presentation["HostFrame"] and valid.setdefault(k, value) == value,
                        "frame timing reassigned or conflicting")
        if presentation:
            targets.add((presentation["Generation"], presentation["HostFrame"]))
        if "Scene" in view:
            scene = view["Scene"]
            require(not scene["Omitted"], "missing bindings for benchmark scene")
            scene_calls += len(scene["Draws"])
            shadow_calls += sum(d["Shadow"] for d in scene["Draws"])
            skin_calls += sum(d["Skinned"] for d in scene["Draws"])
            repeats += int("SameDrawsAs" in view)
        if "Ui" in view:
            transferred = presentation["Counters"]["UiUploadedBytes"]
            ui_bytes += transferred
            if view["Ui"] == last_ui:
                layouts += view["LayoutPasses"] - last_layout
                if view["UiRevision"] == last_revision:
                    stable_bytes += transferred
            last_ui, last_revision, last_layout = view["Ui"], view["UiRevision"], view["LayoutPasses"]
        count = f["TickAfter"] - f["TickBefore"]
        quanta += count
        for kind in ("Characters", "Planes"):
            if kind not in f:
                continue
            require(len(f[kind]) == count, "missing numerical batches")
            for i, item in enumerate(f[kind]):
                if kind == "Characters":
                    actor, batch = item["Character"], item["Movement"]
                    require(actor["PlaySessionId"] == f["Session"] and actor["WorldId"] == f["World"] and
                            actor["Tick"] == f["TickBefore"] + 1 + i and batch["Dimension"] == 3 and
                            actor["Native"]["Sequence"] == batch["Sequence"], "Jolt batch identity")
                    character_steps += 1
                else:
                    batch = item
                    require(batch["Dimension"] == 2, "Box2D batch identity")
                    planes += 1
                batch_bytes += batch["CopiedBytes"]
        io = 0
        for label in ("Preferences", "Progress"):
            if label not in f:
                continue
            x = f[label]
            require(x["Attempts"] > 0 and 0 <= x["Saved"] <= x["Attempts"] and x["EncodedBytes"] >= 0 and
                    min(x["Flush"], x["Publish"]) >= 0 and x["Flush"] + x["Publish"] <= x["Total"], "record accounting")
            io += x["Total"]
            records.append(dict(loop=loop, generation=f["SourceGeneration"], kind=label, attempts=x["Attempts"],
                                saved=x["Saved"], bytes=x["EncodedBytes"], totalMs=x["Total"] * 1000 / frequency,
                                flushMs=x["Flush"] * 1000 / frequency, publishMs=x["Publish"] * 1000 / frequency))
        require(io <= f["Loop"]["EndedTimestamp"] - f["Loop"]["StartedTimestamp"], "record time outside frame")
        r = f.get("Release")
        if r:
            require(bool(r["Remaining"]) == f["State"]["Retiring"] and not r["Remaining"] & ~r["Held"],
                    "lease transition")
            ownership.append(dict(loop=loop, request=r["Request"], generation=r["Generation"], old=r["Previous"],
                                  attempt=r["Attempt"], held=r["Held"], remaining=r["Remaining"], voices=r.get("Voices"),
                                  entries=r.get("CacheEntries"), closeMs=r["Close"] * 1000 / frequency))
    actual = {origin: ms for origin, ms in valid.values() if origin in targets}
    require(len(actual) == art["Gpu"][0]["Valid"], "incorrect frame timing coverage")
    ordered = sorted(actual.values())
    if ordered:
        require(all(art["lanes"][0]["times"]["P"+str(p)] == ordered[math.ceil(p*len(ordered)/100)-1]
                    for p in (50, 95, 99)), "GPU percentiles")
    if ownership:
        outstanding = {}
        for item in ownership:
            key = item["request"]
            if key in outstanding:
                require(outstanding.pop(key) == item["held"], "changed retry owners")
            if item["remaining"]:
                outstanding[key] = item["remaining"]
        require(not outstanding, "level still draining")
    def worst(summary):
        if not summary["Count"]:
            return None
        seq = summary["SlowestLoop"]
        frame = by_loop[seq]
        stages = frame["Loop"]["Phases"]
        return dict(loop=seq, level=frame["SourceLevel"], generation=frame["SourceGeneration"],
                    event=markers.get(seq), ms=summary["Max"], stage=max(stages, key=stages.get),
                    stagesMs={k: v * 1000 / frequency for k, v in stages.items()},
                    steps=len(frame["Steps"]), transitionMs=frame["TransitionTicks"] * 1000 / frequency)
    return dict(draws=scene_calls, shadows=shadow_calls, skins=skin_calls, repeatedDrawLists=repeats, layouts=layouts,
                uiBytes=ui_bytes, unchangedRevisionBytes=stable_bytes, committed=quanta, characterSteps=character_steps,
                planeSteps=planes, physicsBytes=batch_bytes, releases=ownership, recordWrites=records, slowest=worst(art["Loops"]),
                gameplaySlowest=worst(art["Gameplay"]), gpuTimes=art["lanes"])


def title_ownership(point):
    """Compare the settled title across activations, ignoring cache-local creation IDs."""
    def unsigned(value, bits=63):
        # Reject JSON booleans. Counts must fit the editor's signed deltas,
        # whereas renderer generations and asset revisions are full UInt64 IDs.
        return type(value) is int and 0 <= value < 2**bits

    require(isinstance(point, dict) and point.get("Available") is True and
            unsigned(point.get("OmittedAssets")) and point["OmittedAssets"] == 0 and
            isinstance(point.get("Assets"), list) and len(point["Assets"]) <= 128, "incomplete title inventory")
    # These anchors precede the first settings interaction. A live cue here
    # could be missed by comparing only the first and last voice counts.
    require(unsigned(point.get("Voices")) and point["Voices"] == 0 and unsigned(point.get("CueBytes")),
            "unsettled title audio")
    ledger = point.get("Ledger")
    require(isinstance(ledger, dict) and unsigned(ledger.get("Generation"), 64) and ledger["Generation"] > 0 and
            ledger.get("Failed") is False and ledger.get("ActiveFrame") is False and
            isinstance(ledger.get("Domains"), list) and isinstance(ledger.get("PureUi"), bool),
            "unsettled title renderer")
    # RendererResourceDomain v1 has eight entries. Compare Meshes (0), Skin (1)
    # and ScenePipelines (3). UI capacity may grow after opening Settings.
    domains = {}
    for domain in ledger["Domains"]:
        require(isinstance(domain, dict) and all(unsigned(domain.get(key)) for key in
                ("Domain", "LiveResources", "LogicalBytes")), "invalid title ledger reading")
        domains[domain["Domain"]] = domain["LiveResources"], domain["LogicalBytes"]
    require(len(domains) == len(ledger["Domains"]) and set(domains) == set(range(8)),
            "incomplete or duplicate v1 title ledger domains")
    for asset in point["Assets"]:
        require(isinstance(asset, dict) and unsigned(asset.get("Revision"), 64)
                and unsigned(asset.get("Bytes")) and unsigned(asset.get("References"), 31)
                and all(isinstance(asset.get(key), str) and asset[key] for key in ("Kind", "Asset", "Hash"))
                and (asset.get("Content") is None or isinstance(asset["Content"], str)), "invalid title asset")
    assets = Counter((a["Kind"], a["Asset"], a["Revision"], a["Hash"], a.get("Content"),
                      a["Bytes"], a["References"]) for a in point["Assets"])
    return (ledger["Generation"], ledger["PureUi"], domains[0], domains[1], domains[3], assets, point["CueBytes"])


def one(base, info, row, expected, probe):
    folder, phase, measured = row["folder"], row["route"], row["data"]
    directory = child(base, folder)
    recorded = checked(directory, phase + "-measure.json")
    require(recorded == measured and recorded["Session"] not in probe and recorded["Pid"] > 0, "process identity")
    probe.add(recorded["Session"])
    require(recorded["Hits"] == recorded["Impacts"] and not recorded["Drops"] and recorded["Cadence"]["Samples"] > 0,
            "event or cue outcome")
    require(recorded["Events"] == expected == child(directory, phase + "-events.sha256").read_text().strip(),
            "reference output diverged")
    inputs = checked(directory, phase + "-input.json")
    source = checked(base, ("cycle-input/" if folder.startswith("cycle-") else "route-0/") + phase + "-input.json")
    report = checked(directory, inputs["log"])
    require(inputs["inputs"] == source["inputs"] and inputs["marks"] == source["marks"] and not inputs["shots"],
            "changed input, markers or readback")
    require(report["sessionId"] == measured["Session"] and report["game"]["payload"] == info["Identity"] and
            report["game"]["planHash"] == info["PlanHash"] and report["tick"] == measured["Ticks"] and
            report["renderedFrames"] == measured["Frames"] and
            report["exitCode"] == report["validationWarnings"] == report["validationErrors"] == 0 and
            not report["shutdownErrors"], "host report")
    result = dict(folder=folder, phase=phase, enabled=measured["Enabled"], reuse=row["reuse"], session=recorded["Session"],
                  process=recorded["Pid"], frames=recorded["Frames"], events=expected, cadence=measured["Cadence"],
                  allocation=recorded["Allocated"], elapsed=recorded["Elapsed"], private=recorded["Private"],
                  working=recorded["Working"], handles=recorded["Handles"], cues=recorded["Cues"], hits=recorded["Hits"],
                  unavailable=recorded["Unavailable"])
    trace = directory / (phase + ".nctrace")
    if not measured["Enabled"]:
        require(not trace.exists() and not row["reuse"], "trace exists despite opt-out")
        return result
    path = child(directory, trace.name)
    h, frames, t = stream(path)
    review = checked(directory, phase + "-review.json")
    art = review["baseline"]
    require(h["Build"].split("/")[0] == info["configuration"] and h["Renderer"] == "d3d11" and
            h.get("Adapter") and h.get("Driver"), "unidentified benchmark host")
    require(review["format"] == "ncma.profile-review" and review["version"] == h["Version"] == 1 and
            art["Sha256"] == sha(path) and art["Complete"] and h["Run"] == art["Run"] and
            h["ReusesBuffer"] == row["reuse"] and h["SourceHash"] == info["source"] and
            info["kit"] in h["Toolchain"] and h["Plan"] == info["PlanHash"] and h["Product"] == info["Identity"] and
            h["BudgetMs"] == 40 and h["Route"].endswith("/" + phase) and h["ReplayHash"] == t["InputDigest"],
            "trace provenance")
    require(t["ExitCode"] == t["BudgetDrops"] == t["QueueDrops"] == 0 and t["ShutdownClean"] and
            t["Written"] == t["Produced"] == len(frames) and t["Result"] == report["stateSha256"] and
            t["Frames"] == recorded["Frames"] and t["Ticks"] == recorded["Ticks"] and
            all(f["Loop"]["Sequence"] == i and not f["Readback"] and
                f["TickAfter"] - f["TickBefore"] == sum(step["Committed"] for step in f["Steps"])
                for i, f in enumerate(frames, 1)), "trace accounting")
    active = [f for f in frames if not (f["Paused"] or f["Unfocused"] or f["NoSurface"] or f["State"]["Title"] or
              f["TransitionTicks"] or f["Loop"]["Outcome"])]
    require(subset(stats(frames, h["Frequency"]), art["Loops"]) and
            subset(stats(active, h["Frequency"]), art["Gameplay"]), "quantiles or streak")
    gpu, = [lane for lane in art["Gpu"] if lane["Lane"] == 0]
    expected_frames = sum("Presentation" in f for f in frames)
    require(expected_frames == gpu["Expected"] == sum(gpu[k] for k in
            ("Valid", "Pending", "Disjoint", "Invalid", "Failed", "Unknown")), "GPU coverage")
    for side in (h["Ready"], t["BeforeShutdown"], t["AfterShutdown"]):
        require(side["Available"], "resource snapshot unavailable")
    require("Ledger" not in t["AfterShutdown"], "renderer retained after shutdown")
    usage = activity(frames, h, art)
    result.update(activity=usage, run=h["Run"], digest=art["Sha256"], input=h["ReplayHash"], initial=h["InitialProgress"],
                  output=t["Result"], gpu=art["Gpu"], startup=art["StartupMs"], shutdown=art["ShutdownMs"],
                  loops=art["Loops"], gameplay=art["Gameplay"], transitions=art["Transitions"], returns=art["Returns"],
                  writer=t["WriterAllocated"], writerMs=t["WriterTicks"]*1000/h["Frequency"],
                  steadyWriter=t["SteadyWriterAllocated"] / (len(frames) - 1) if len(frames) > 1 else None,
                  capture=t["ObservationAllocated"], captureMs=t["ObservationTicks"]*1000/h["Frequency"],
                  changed=[f["TransitionTicks"]*1000/h["Frequency"] for f in frames if f["TransitionTicks"]],
                  environment={k: h.get(k) for k in ("Build", "Platform", "Runtime", "Cpu", "Renderer", "DebugLayer",
                               "Adapter", "Driver", "VSync", "Quality", "FrameLimit", "Width", "Height", "Dpi", "FixedDelta",
                               "Mode", "Camera", "Frequency", "Toolchain")})
    if folder == "regression":
        delta = frames[7]["Loop"]["Phases"]["Platform"] * 1000 / h["Frequency"]
        require(delta >= 30, "injected work was not found in platform interval")
        result["injectionMs"] = delta
    if folder == "cycle-observed":
        cycle = checked(directory, phase + "-cycle.json")
        steady = checked(directory, phase + "-steady.json")
        require(steady["Run"] == h["Run"] and steady["Sha256"] == result["digest"] and
                steady["last"] - steady["start"] == 119 and
                subset(stats(frames[steady["start"]-1:steady["last"]], h["Frequency"]), steady["times"]), "stable segment")
        titles = [f for f in frames if "Memory" in f and f["State"]["Title"] and f["State"]["Generation"] > 1 and
                  f["SourceGeneration"] == f["State"]["Generation"] and not f["Paused"] and not f["State"]["Retiring"]
                  and not f["Unfocused"] and not f["NoSurface"] and f["State"]["Revision"] == 2]
        # The first settled title frame of each generation precedes settings and audio interaction.
        by_generation = {}
        for frame in titles:
            by_generation.setdefault(frame["State"]["Generation"], frame)
        titles = list(by_generation.values())
        require(len(titles) == 10 and titles[0]["Loop"]["Sequence"] == cycle["Before"]
                and titles[-1]["Loop"]["Sequence"] == cycle["After"] and cycle["SameState"] and
                cycle["SameDevice"] and cycle["FullInventory"] and not any(f["State"]["Bodies"] for f in titles),
                "cycle anchors")
        points = [x["Memory"] for x in titles]
        keys = ("PrivateBytes", "WorkingSet", "Managed", "Allocated", "Handles", "GcCommitted", "GcFragmented",
                "Assemblies", "Contexts", "Voices", "CueBytes", "Gen0", "Gen1", "Gen2")
        require(all(points[-1][k] - points[0][k] == cycle[k] for k in ("PrivateBytes", "Handles", "Allocated",
                    "WorkingSet", "Voices", "CueBytes")), "cycle delta")
        first = title_ownership(points[0])
        for title, point in zip(titles[1:], points[1:], strict=True):
            require(title_ownership(point) == first,
                    f"changed title assets, audio, device or mesh/skin/scene ledger at loop {title['Loop']['Sequence']}")
        result.update(cycle=cycle, steady=steady["times"], anchors=[dict(loop=f["Loop"]["Sequence"],
                      generation=f["State"]["Generation"], **{k: f["Memory"].get(k) for k in keys}) for f in titles],
                      afterShutdown={k: t["AfterShutdown"].get(k) for k in keys},
                      reviewGrowth=cycle["PrivateBytes"] > 64 * 1024**2 or cycle["Handles"] > 32)
    return result


def experiment(base, info, runs):
    groups = info["groups"]
    release = info["configuration"] == "Release"
    require(groups == (3 if release else 1), "ABBA repetitions")
    pairs = []
    for label in ("abba", "writer"):
        for i in range(groups):
            for segment in ROUTES:
                data = [runs[f"{label}-{i}-{n}", segment] for n in range(4)]
                for row, arm in zip(data, ARM):
                    require(row["enabled"] == (label == "writer" or arm) and
                            row["reuse"] == (label == "writer" and arm), "changed ABBA order")
                profiles = [r for r in data if r["enabled"]]
                for key in ("initial", "input", "output", "environment"):
                    require(all(x[key] == profiles[0][key] for x in profiles), "mismatched " + key)
                require(len({x["session"] for x in data}) == 4 and len({x["frames"] for x in data}) == 1,
                        "unpaired runs")
                evidence = checked(base, f"{label}-{i}-{segment}.json")
                comparisons = [evidence] if label == "abba" else [evidence["first"], evidence["last"]]
                require(all(c["FirstDivergence"] is None and c["Aligned"] >= 2 for c in comparisons), "event order")
                known = all(c["Comparable"] for c in comparisons)
                n = min(d["cadence"]["Samples"] for d in data)
                slow = [d["cadence"]["P95Ms"] for d in data]
                control, candidate = max(slow[0], slow[3]), max(slow[1], slow[2])
                time_ok = candidate - control <= max(2, 0.1 * control)
                test = dict(kind=label, group=i, phase=segment, samples=n, comparable=known, p95AllMs=slow,
                            p95A=control, p95B=candidate, cadenceOk=time_ok)
                enough = release and known and n >= 30 and all(x["loops"]["Count"] >= 31 for x in profiles)
                if label == "writer":
                    require([m["Sha256"] for m in evidence["metrics"]] == [d["digest"] for d in data], "writer run mismatch")
                    a = min(data[0]["steadyWriter"], data[3]["steadyWriter"])
                    b = max(data[1]["steadyWriter"], data[2]["steadyWriter"])
                    test.update(baseBytes=a, candidateBytes=b, saves10Percent=a > 0 and b <= a * .9)
                test.update(verdict=("样本或条件不足" if not enough else
                            "超出波动" if not time_ok else "未达收益" if not test.get("saves10Percent", True) else "达标"))
                pairs.append(test)
    return pairs


def thresholds(values):
    """Use the preregistered minima. Missing samples never become zero or a pass."""
    gpu = [row["gpu"][0] for row in values]
    total, valid = sum(x["Expected"] for x in gpu), sum(x["Valid"] for x in gpu)
    changes = [v for row in values for v in row["changed"]]
    n = len(values)
    startup, shutdown = max(r["startup"] for r in values), max(r["shutdown"] for r in values)
    game = [r["gameplay"] for r in values]
    eligible = [v for v in game if v["Count"] >= 30]
    slow = sum(v["P95"] > 40 or v["LongestStreak"] > 3 for v in eligible)
    return dict(traces=n, expected=total, valid=valid, gpuOk=valid >= .20 * total if total >= 30 else None,
                startupMaxMs=startup, shutdownMaxMs=shutdown,
                startupOk=startup <= 10000 if n >= 6 else None, shutdownOk=shutdown <= 3000 if n >= 6 else None,
                transitions=len(changes), transitionMaxMs=max(changes, default=None),
                transitionOk=max(changes) <= 2000 if len(changes) >= 10 else None,
                shortestGameplay=min(v["Count"] for v in game), sufficientRuns=len(eligible), overBudgetRuns=slow,
                gameplayOk=False if slow else (True if len(eligible) == n else None))


def profile(root, manifest):
    info = load(manifest)
    base = manifest.parent
    original = m12["inspect"](root)
    scene = "Console" if checked(base, "m12.json")["Flat"] else "Guard"
    require(info["schema"] == 1 and info["Identity"] == original["payload"] and
            info["PlanHash"] == original["plan"] and info["labFrameBudgetMs"] == 40 and
            sha(child(base, "m13-source.json")) == info["source"] and info["kit"] == original["sdk"],
            "source, SDK or product mismatch")
    runs, sessions = {}, set()
    additional = {("cycle-input", "retry"), ("cycle-observed", "retry"), ("regression", "retry"),
                  ("recovery", "recover"), ("recovery", "reopen")}
    full = {(f"{kind}-{i}-{arm}", part) for i in range(info["groups"]) for kind in ("abba", "writer")
            for arm in range(4) for part in ROUTES}
    require(len(info["rows"]) == len(full | additional) and
            {(r["folder"], r["route"]) for r in info["rows"]} == full | additional, "incomplete groups")
    for row in info["rows"]:
        folder, part = row["folder"], row["route"]
        expected = (child(base, "cycle-input/retry-events.sha256").read_text().strip()
                    if folder.startswith("cycle-") else original["steps"][part]["events"])
        runs[folder, part] = one(base, info, row, expected, sessions)
    measured = [x for x in runs.values() if x["enabled"]]
    require(len({r["run"] for r in measured}) == len(measured), "duplicate trace IDs")
    require(all(r["environment"] == measured[0]["environment"] for r in measured), "changed host")
    pairs = experiment(base, info, runs)
    samples = {}
    for phase in ROUTES:
        values = [r for r in measured if r["folder"].startswith("abba-") and r["phase"] == phase]
        samples[phase] = thresholds(values)
    repeated = runs["cycle-observed", "retry"]
    return dict(type="profile", configuration=info["configuration"], folder=root.name, scene=scene,
                sdk=original["sdk"], source=info["source"], product=original["payload"], plan=original["plan"],
                mode=original["mode"], groups=info["groups"], environment=measured[0]["environment"],
                photos={k: v["screens"] for k, v in original["steps"].items()}, phases=samples, pairs=pairs,
                cycle=repeated["cycle"], steady=repeated["steady"], injection=runs["regression", "retry"]["injectionMs"],
                reviewGrowth=repeated["reviewGrowth"], anchors=repeated["anchors"], afterShutdown=repeated["afterShutdown"],
                runs=list(runs.values()))


def package(root, file):
    meta = load(file)
    base = file.parent
    review = checked(base, "package-review.json")
    require(meta["Schema"] == review["version"] == 1 and review["format"] == "ncma.package-review" and
            review["SameContent"] and review["SameDelivery"] and meta["CacheIdentity"] and
            meta["Cold"]["Identity"] == meta["Warm"]["Identity"] == meta["B"]["Payload"] and
            meta["Warm"]["CacheMisses"] == meta["Cold"]["CacheHits"] == 0 and
            meta["Cold"]["CacheMisses"] == meta["Warm"]["CacheHits"] > 0, "build or cache mismatch")
    sdk = child(root, "sdk")
    sdk_file = child(sdk, "ncma-game-sdk.json")
    m12["checked_files"](sdk, [{"path": row["Path"], "size": row["Bytes"], "sha256": row["Sha256"]}
        for row in load(sdk_file)] + [{"path": sdk_file.name, "sha256": sha(sdk_file)}])
    source = meta.get("Source")
    if source:
        require(sha(child(base, "m13-source.json")) == source, "package source mismatch")
    cfg = checked(sdk, "solvers/box2d/solver.json")["Configuration"]
    mask = meta["Mask"]
    require(mask in (0, 1, 2, 3), "solver mask")
    result = dict(type="package", configuration=cfg, folder=root.name, mask=mask, mode=meta["Mode"], source=source,
                  sdk=sha(sdk_file), hits=meta["Warm"]["CacheHits"], report=sha(child(base, "package-review.json")))
    for side, tag in (("A", "shared"), ("B", "selected")):
        data, receipt = review[side], meta[side]
        summary = data["Summary"]
        actual = mask if side == "B" or not mask else 3
        require(not data["Gaps"] and summary["Required"] == summary["Active"] == mask and
                summary["Binary"] == actual and summary["Mode"] == meta["Mode"] and
                summary["Product"] == receipt["Payload"] and summary["Files"] == receipt["Files"] and
                summary["Coverage"][0] == "首次就绪" and summary["Coverage"][-1] == "退出前", "module observations")
        expanded = child(base, receipt["Extracted"])
        archive = child(base, receipt["Zip"])
        job = expanded.parent.parent
        require(job.name == summary["Job"].replace("-", "") and
                sha(child(job, "build-report.json")) == summary["BuildReport"] and
                sha(child(job, "run-" + summary["LaunchReport"] + ".json")) == summary["LaunchReport"],
                "foreign job or process report")
        require(sha(archive) == receipt["Sha256"] == summary["ZipSha256"] and
                archive.stat().st_size == receipt["Bytes"] == summary["ZipBytes"], "archive changed")
        files = {f["Path"]: f for f in data["Files"]}
        build = checked(job, "build-report.json")
        inputs = build["tools"]["Packages"]
        members = build.get("runtimeFiles", [])
        embedded = meta["Mode"] == "SelfContained"
        require(len(inputs) == int(embedded) and bool(members) == embedded and
                len({m["Path"] for m in members}) == len(members), "runtime source list")
        runtime = {m["Path"] for m in members}
        require(all(m["Package"] == inputs[0]["Path"] and files[m["Path"]]["Sha256"] == m["Sha256"] and
                    files[m["Path"]]["Bytes"] == m["Bytes"] and
                    (m["Entry"].endswith("/" + Path(m["Path"]).name) or
                     m["Path"] == "licenses/dotnet-" + m["Entry"]) for m in members), "runtime member identity")
        require(("System.Net.NetworkInformation.dll" in runtime) == embedded and
                all(f["Category"] != "来源待核" and (f["Category"] != ".NET 运行时" or f["Path"] in runtime)
                    for f in files.values()), "runtime attribution")
        offline, = [m for m in data["Plugins"] if m["Id"] == "game.network"]
        require(offline["Selected"] is False and offline["Packaged"] is False and offline["Loaded"] is False and
                not any("network" in path.lower() and path not in runtime for path in files), "unused game.network")
        require(len(files) == len(data["Files"]) == summary["Files"] and
                sum(f["Bytes"] for f in files.values()) == summary["Bytes"] == summary["ExpandedBytes"] and
                files["game.index.json"]["Sha256"] == summary["Product"] and
                files["game.index.json"]["Bytes"] == summary["IndexBytes"], "directory total")
        with zipfile.ZipFile(archive) as z:
            require(len(z.namelist()) == len(files) and set(z.namelist()) == set(files), "archive inventory")
            for item in z.infolist():
                row = files[item.filename]
                require(item.file_size == row["Bytes"] and item.compress_size == row["CompressedBytes"],
                        "archive entry length")
                digest = hashlib.sha256()
                with z.open(item) as source:
                    for block in iter(lambda: source.read(1024*1024), b""):
                        digest.update(block)
                require(digest.hexdigest().upper() == row["Sha256"], "ZIP content mismatch")
        for location in (expanded, child(base, tag + "/Portable")):
            m12["checked_files"](location, [{"path": k, "size": v["Bytes"], "sha256": v["Sha256"]}
                                           for k, v in files.items()])
        launch = checked(base, tag + "/relocated.json")
        require(launch["Identity"] == summary["Product"] and launch["Exit"] == 0 and
                launch["runtimeOrigin"] == ("bundled" if meta["Mode"] == "SelfContained" else "shared-net8"),
                "relocated launch")
        for bit, name in ((1,"box2d"), (2,"jolt")):
            module, = [x for x in data["Plugins"] if x["Id"] == "ncma.physics." + name]
            require(module["Packaged"] == module["Loaded"] == bool(actual & bit) and
                    module["Selected"] == module["Active"] == bool(mask & bit) and
                    module["ExclusionProven"] == (not bool(actual & bit)), "unproven exclusion")
        if actual in (1,2):
            require(data["Link"]["Mask"] == actual and data["Link"]["Sha256"].upper() ==
                    files["plugins/NcmaPhysics.dll"]["Sha256"], "linked DLL")
        for part in data["Assets"]:
            with child(expanded, part["Container"]).open("rb") as payload:
                payload.seek(part["Offset"])
                block = payload.read(part["Bytes"])
            require(len(block) == part["Bytes"] and hashlib.sha256(block).hexdigest().upper() == part["Sha256"],
                    "asset range")
        result[side] = dict(product=summary["Product"], plan=summary["Plan"], bytes=summary["Bytes"],
                            zip=summary["ZipBytes"], linked=actual, count=summary["Files"], job=summary["Job"],
                            runtimeMembers=len(runtime), runtimeBytes=sum(m["Bytes"] for m in members),
                            launchMs=summary["LaunchMs"], peakPrivate=launch["PeakPrivate"], steps=summary["PlaneSteps"])
    if mask == 1 and meta["Mode"] == "FrameworkDependent":
        record = checked(base, "restored/recovery.json")
        launch = checked(base, "restored/relocated.json")
        cold = child(base, job.parent / record["Job"].replace("-", ""))
        history = child(cold, "journal")
        chain = sorted(history.glob("*.json"))
        steps = [load(child(history, p.name)) for p in chain]
        require(steps[-1]["step"] == record["Step"] == "Restored" and
                steps[-1]["target"]["job"] == record["Job"] and
                steps[-1]["candidateRun"]["passed"] and not steps[-1]["installedRun"]["passed"] and
                steps[-1]["installedRun"]["reason"] == record["Fault"] == "m13_injected_start_failure" and
                steps[-1]["artifact"]["identity"] == record["Rejected"] == result["B"]["product"] and
                steps[-1]["target"]["oldIdentity"] == record["Original"] == result["A"]["product"] ==
                launch["Identity"] and launch["Exit"] == 0 and launch["tick"] > 0 and
                all(j["sequence"] == i+1 and (i == 0 or sha(chain[i-1]) == j["previous"])
                    for i, j in enumerate(steps)), "switch recovery journal")
        def slot(n):
            data = bytes([n])
            return hashlib.sha256(hashlib.sha256(data).digest() + data).hexdigest().upper()
        require(record["BeforeSwitch"] == record["After"] == slot(4) and record["Prior"] == slot(3) and
                record["Continued"] == slot(5), "save changed during rollback")
        m12["checked_files"](child(cold, "rejected"), [{"path": k, "size": v["Bytes"], "sha256": v["Sha256"]}
                              for k, v in files.items()])
        result.update(recovered=True, rollbackJob=record["Job"], rollbackDigest=sha(chain[-1]))
    delta = result["B"]["bytes"] - result["A"]["bytes"]
    compressed = result["B"]["zip"] - result["A"]["zip"]
    require(delta == meta["Delta"] == review["Delta"] == sum(d["Delta"] for d in review["Changes"]) and
            compressed == meta["ArchiveDelta"] == review["ArchiveDelta"], "package deltas")
    result.update(delta=delta, archiveDelta=compressed, goal=(delta<=0 and compressed<=-32768) if mask in (1,2) else None)
    return result


def report(items):
    lines = ["# M13 · 自动核对", "", "每行只对应一个原始目录。Debug 数据仅用于功能诊断。图像、输入和声音仍需人工复核。", ""]
    profiles = [v for v in items if v["type"] == "profile"]
    packages = [v for v in items if v["type"] == "package"]
    if profiles:
        lines.extend(["## 回放与资源", "", "仅对无读回、开关对照组中开启采集的样本检查预算。稳定游玩按进程计算，"
                      "启动、退出、过渡和帧级 GPU 覆盖率按段核对。", "",
                      "| 配置 | 路线 | 交付 | 段 | GPU 有效 / 应测 | 游玩达量 / 总轮数 | 启动最大 ms | 退出最大 ms | 过渡次数 / 最大 ms |",
                      "| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: |"])
        for r in profiles:
            for phase, s in r["phases"].items():
                def status(field):
                    if r["configuration"] != "Release":
                        return ""
                    return {None: " 样本不足", True: " 达标", False: " 超出预算"}[s[field+"Ok"]]
                peak = "—" if not s["transitions"] else f"{s['transitionMaxMs']:.1f}"
                lines.append(f"| {r['configuration']} | {r['scene']} | {r['mode']} | {phase} | "
                             f"{s['valid']} / {s['expected']}{status('gpu')} | "
                             f"{s['sufficientRuns']} / {s['traces']}{status('gameplay')} | "
                             f"{s['startupMaxMs']:.1f}{status('startup')} | {s['shutdownMaxMs']:.1f}{status('shutdown')} | "
                             f"{s['transitions']} / {peak}{status('transition')} |")
        for r in profiles:
            st, cycle = r["steady"], r["cycle"]
            writes = [(a["totalMs"], row["folder"], row["phase"], a) for row in r["runs"]
                      if row["folder"].startswith("abba-") and row["enabled"] for a in row["activity"]["recordWrites"]]
            if writes:
                _, folder, part, a = max(writes, key=lambda v: v[0])
                label = "设置" if a["kind"] == "Preferences" else "进度"
                write_note = (f"最慢的{label}写入位于 {folder}/{part} 循环 {a['loop']}，合计 {a['totalMs']:.2f} ms，"
                              f"其中强制刷新 {a['flushMs']:.2f} ms，替换和解锁 {a['publishMs']:.2f} ms。")
            else:
                write_note = "本批未记录设置和进度文件的分段耗时。"
            growth = "超过复查阈值，需检查各代次和关闭后的占用。" if r["reviewGrowth"] else "未触发增长复查阈值。"
            end = r["afterShutdown"]
            lines.extend(["", f"### {r['configuration']} · {r['scene']} · {r['mode']}", "",
                          f"参考目录 {r['folder']}，{r['groups']} 组。第 8 次平台处理注入后实测 {r['injection']:.1f} ms。",
                          write_note,
                          f"空闲 {st['Count']} 帧，p50 / p95 / p99 为 {st['P50']:.2f} / {st['P95']:.2f} / {st['P99']:.2f} ms，"
                          f"最高 {st['Max']:.2f} ms，超限 {st['Exceeded']} 帧，最长连续 {st['LongestStreak']} 帧。",
                          f"标题页第 1 到第 10 轮，私有字节差 {cycle['PrivateBytes']} B，句柄差 {cycle['Handles']}。{growth}",
                          f"关闭引擎后进程仍占用 {end['PrivateBytes']} B 私有内存、{end['Handles']} 个句柄。"
                          "各轮及关闭后读数见资源 CSV，单次增长无法判定泄漏。",
                          "", "| 对照 | 段 | 组 | 关卡间隔最差 p95 A / B（ms） | 稳态写出 A / B（B/帧） | 结论 |",
                          "| --- | --- | ---: | ---: | ---: | --- |"])
            for p in r["pairs"]:
                writer = f"{p['baseBytes']:.1f} / {p['candidateBytes']:.1f}" if p["kind"] == "writer" else "—"
                title = "复用缓冲区" if p["kind"] == "writer" else "开关采集"
                lines.append(f"| {title} | {p['phase']} | {p['group']+1} | {p['p95A']:.1f} / {p['p95B']:.1f} | "
                             f"{writer} | {p['verdict']} |")
    if packages:
        lines.extend(["", "## 包体对照", "", "| 配置 | 交付 | 求解器 | 目录 A / B（B） | 差（B） | ZIP A / B（B） | 差（B） | 目标 |",
                      "| --- | --- | --- | ---: | ---: | ---: | ---: | --- |"])
        for r in packages:
            a, b = r["A"], r["B"]
            target = {None: "对照", True: "达标", False: "未达标"}[r["goal"]]
            name = ["无", "Box2D", "Jolt", "双物理"][r["mask"]]
            lines.append(f"| {r['configuration']} | {r['mode']} | {name} | {a['bytes']} / {b['bytes']} | {r['delta']} | "
                         f"{a['zip']} / {b['zip']} | {r['archiveDelta']} | {target} |")
    lines.extend(["", "详细分布、覆盖率、摘要与冷暖构建记录见同目录的 JSON。录制间隔按 0.1 ms 桶上界计算，"
                      "循环与 Present 返回间隔取单调时钟原始值。原始记录未包含的读数保留为空。", ""])
    return "\n".join(lines)


def inspect(path):
    root = path.resolve(strict=True)
    matches = list(root.glob("*/m13.json")) + list(root.glob("*/m13-package.json"))
    require(len(matches) == 1, f"expected a completed M13 game fixture under {root}")
    manifest = child(root, matches[0])
    return profile(root, manifest) if manifest.name == "m13.json" else package(root, manifest)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("roots", type=Path, nargs="+", help="Windows game evidence folders containing sdk/")
    parser.add_argument("--out", type=Path, help="fresh review directory, outside the fixture trees")
    parser.add_argument("--complete", action="store_true", help="require both modes, both stories and all masks per configuration")
    args = parser.parse_args()
    items = [inspect(folder) for folder in args.roots]
    if args.complete:
        for cfg in sorted(set(i["configuration"] for i in items)):
            cases = [i for i in items if i["configuration"] == cfg]
            for item in cases:
                if item["type"] == "profile":
                    for row in item["runs"]:
                        if row["enabled"] and row["phase"] == "retry":
                            a = row["activity"]
                            require({w["kind"] for w in a["recordWrites"] if w["saved"]} == {"Preferences", "Progress"}
                                    and any(e["remaining"] for e in a["releases"]) and
                                    any(e["attempt"] > 1 for e in a["releases"]), "missing record writes or lease retries")
            require(len(cases) == 12 and len({v["sdk"] for v in cases}) == 1 and
                    all(v["source"] for v in cases) and len({v["source"] for v in cases}) == 1 and
                    {(v["mode"], v.get("mask", v.get("scene"))) for v in cases} ==
                    {(m, s) for m in ("FrameworkDependent", "SelfContained") for s in ("Console", "Guard", 0, 1, 2, 3)},
                    "incomplete matrix or mixed revisions")
    md = report(items)
    if args.out:
        out = args.out.resolve()
        require(all(not out.is_relative_to(p.resolve()) for p in args.roots), "report inside fixture")
        out.mkdir(parents=True, exist_ok=False)
        (out / "M13-review.json").write_text(json.dumps(dict(schema=1, runs=items), ensure_ascii=False,
                                                        indent=2, allow_nan=False), encoding="utf-8")
        (out / "M13-review.md").write_text(md, encoding="utf-8")
        with (out / "M13-writes.csv").open("x", newline="", encoding="utf-8-sig") as output:
            writer = csv.writer(output)
            columns = ("loop", "generation", "kind", "attempts", "saved", "bytes", "totalMs", "flushMs", "publishMs")
            writer.writerow(["Configuration", "Mode", "Scene", "Folder", "Phase", *columns])
            for item in items:
                for row in item.get("runs", []):
                    for event in row.get("activity", {}).get("recordWrites", []):
                        writer.writerow([item["configuration"], item["mode"], item["scene"], row["folder"], row["phase"],
                                         *(event[k] for k in columns)])
        with (out / "M13-resources.csv").open("x", newline="", encoding="utf-8-sig") as output:
            writer = csv.writer(output)
            names = ("PrivateBytes", "WorkingSet", "Managed", "Allocated", "Handles", "GcCommitted", "GcFragmented",
                     "Assemblies", "Contexts", "Voices", "CueBytes", "Gen0", "Gen1", "Gen2")
            writer.writerow(["Configuration", "Mode", "Scene", "State", "Loop", "Generation", *names])
            for item in items:
                if item["type"] == "profile":
                    for i, anchor in enumerate([*item["anchors"], item["afterShutdown"]], 1):
                        writer.writerow([item["configuration"], item["mode"], item["scene"], i if i <= 10 else "shutdown",
                                         anchor.get("loop"), anchor.get("generation"), *(anchor.get(k) for k in names)])
        with (out / "M13-intervals.csv").open("x", newline="", encoding="utf-8-sig") as output:
            writer = csv.writer(output)
            writer.writerow(["Configuration", "Mode", "Scene", "Folder", "Phase", "Scope", "N", "P50ms", "P95ms", "P99ms",
                             "MaxMs", "Exceeded", "LongestStreak", "GPUValid", "GPUExpected", "SHA256"])
            for item in items:
                for row in item.get("runs", []):
                    prefix = [item["configuration"], item["mode"], item["scene"], row["folder"], row["phase"]]
                    c = row["cadence"]
                    writer.writerow(prefix + ["cadence", c["Samples"], c["P50Ms"], c["P95Ms"], c["P99Ms"],
                                              c["PeakMs"], None, None, None, None, None])
                    if row["enabled"]:
                        for name in ("loops", "gameplay", "transitions", "returns", "steady"):
                            if name not in row:
                                continue
                            s, gpu = row[name], row["gpu"][0]
                            writer.writerow(prefix + [name, s["Count"], s["P50"], s["P95"], s["P99"], s["Max"],
                                              s["Exceeded"], s["LongestStreak"], gpu["Valid"], gpu["Expected"], row["digest"]])
                        for timing, coverage in zip(row["activity"]["gpuTimes"], row["gpu"], strict=True):
                            s = timing["times"]
                            writer.writerow(prefix + ["GPU." + timing["lane"], s["Count"], s["P50"], s["P95"], s["P99"],
                                                      s["Max"], None, None, coverage["Valid"], coverage["Expected"], row["digest"]])
    print(md)


if __name__ == "__main__":
    main()
