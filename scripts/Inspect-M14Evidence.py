"""Verify a local M14 batch. Reads artifacts only. Never loads a package DLL or executes game input."""
import argparse
import csv
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import re
import runpy
import zipfile

cadence = runpy.run_path(str(Path(__file__).with_name("Inspect-M13Cadence.py")))
v13 = cadence["evidence"]
require, child, sha, checked = (v13[k] for k in ("require", "child", "sha", "checked"))
APIS = {"dx11": "Direct3D11", "vulkan": "Vulkan", "opengl": "OpenGL"}
MODES = {"Console": "Flat2D", "Guard": "Scene3DWithHud"}
SEGMENTS = ("retry", "continue", "recover", "reopen")
MIB = 1024 * 1024


def content_sha(stream):
    digest = hashlib.sha256()
    for data in iter(lambda: stream.read(1024 * 1024), b""):
        digest.update(data)
    return digest.hexdigest().upper()


def graphics(g, api, validation=False, recover=False):
    require(api in APIS.values() and g["Requested"] == g["Actual"] == g["Compiled"] == api and
            all(type(g[k]) is int and g[k] > 0 for k in ("Generation", "Required", "Features")) and
            g["Features"] & g["Required"] == g["Required"] and
            g["Adapter"] and g["Driver"] and g["ApiVersion"] and g["Validation"] is validation and
            not g["FailedStage"] and (api != "Vulkan" or g["SyncValidation"] is validation), "unverified device")
    frames = g["Frames"]
    require(frames["Pending"] is False and all(type(frames[k]) is int for k in ("Presented", "Abandoned", "Submitted"))
            and frames["Presented"] > 0 and frames["Abandoned"] == int(recover)
            and frames["Submitted"] == frames["Presented"] + frames["Abandoned"]
            and type(g["Recoveries"]) is int and g["Recoveries"] == int(recover), "unbalanced graphics frame accounting")
    if recover:
        fault = g["FirstFault"]
        domain = {"Direct3D11": "HRESULT", "Vulkan": "VkResult", "OpenGL": "GLenum"}[api]
        require(isinstance(fault, dict) and fault["Operation"] == 11 and fault["Result"] == 10
                and fault["Backend"] == list(APIS.values()).index(api) + 1 and fault["NativeDomain"] == domain
                and type(fault["Generation"]) is int and 0 < fault["Generation"] != g["Generation"]
                and type(fault["Frame"]) is int and 0 < fault["Frame"] <= frames["Submitted"],
                "invalid fault identity or recovery generation")
    else:
        require(g["FirstFault"] is None, "unexpected native fault")
    return frames


def verify_launches(folder, api, index, payload, plan, launch):
    # Read the original per-process reports. A launch receipt alone does not
    # establish that the selected module actually presented the current build.
    project = index["projectId"].replace("-", "")
    storage = child(folder, "NcmaProbe-" + project + "/NcmaGames")
    receipt, trial = plan["receipt"], plan["trial"]
    require(sha(child(folder, "trial.json")) == trial["ReportHash"], "changed trial")
    sessions = set()
    for step, item in enumerate((trial, receipt["CandidateRun"], receipt["InstalledRun"], launch)):
        preview, moved = step == 0, step == 3
        slot = plan["game"]["Identity"]["DataSlot"]
        logs = child(storage, ("Previews/" if preview else "") + project + "/" + slot + "/Logs")
        pid = item["ready"]["ProcessId"] if moved else item["ProcessId"]
        paths = [child(logs, f) for f in logs.glob(f"player-{pid}-*.json")]
        matches = [f for f in paths if sha(f) == item["ReportHash"]]
        require(len(matches) == 1, "missing or ambiguous game report")
        report = checked(logs, matches[0])
        g, game = report["graphics"], report["game"]
        present = g["frames"]
        require(report["projectId"] == index["projectId"] and game["payload"] == payload and
                game["planHash"] == index["planHash"] and report["mode"] == "graphical" and
                report["reason"] == "window_closed" and report["tick"] >= 2 and
                report["exitCode"] == report["validationErrors"] == report["validationWarnings"] == 0 and
                not report["shutdownErrors"] and not report["fault"] and not report["reportError"] and
                g["actual"] == g["compiled"] == g["requested"] == api and g["generation"] and
                g["adapter"] and g["apiVersion"] and g["driver"] and not g["validation"] and
                not g["failedStage"] and not g["firstFault"] and not g["recoveries"] and
                present["submitted"] == present["presented"] == report["renderedFrames"] >= 3 and
                not present["pending"] and not present["abandoned"], "game startup or shutdown report")
        route = game["route"]
        sessions.add(route["run"])
        if moved:
            ready = launch["ready"]
            require(ready["Report"] == matches[0].name and ready["PlanHash"] == index["planHash"] and
                    ready["Run"] == route["run"] and ready["Session"] == route["segments"][0]["session"] and
                    0 < ready["Frames"] <= launch["frames"] == report["renderedFrames"] and
                    0 < ready["Ticks"] <= launch["tick"] == report["tick"] and launch["graphics"] == g,
                    "different relocated run")
        else:
            require(item["Passed"] and item["Exited"] and item["ExitCode"] == 0 and
                    item["Frames"] == report["renderedFrames"] and item["Ticks"] == report["tick"] and
                    item["Reason"] == report["reason"] and all(
                        item["Graphics"][k] == g[k[0].lower() + k[1:]] for k in
                        ("Requested", "Actual", "Adapter", "Driver", "ApiVersion", "Validation", "FailedStage")),
                    "trial or startup probe failed")
    require(len(sessions) == 4, "reused startup report")


def verify_product(folder, base, api, sample, runtime):
    folder = folder.resolve(strict=True)
    plan, test, launch = (checked(folder, p) for p in ("export.json", "case.json", "relocated.json"))
    archive = plan["zip"]
    package = child(folder, "Portable")
    index = checked(package, "game.index.json")
    identity = sha(child(package, "game.index.json"))
    require(identity == launch["Identity"] == archive["Payload"] == test["Identity"] and
            index["planHash"] == plan["Hash"] == launch["PlanHash"] and
            index["projectId"] == test["Project"] and index["profileId"] == test["Profile"], "wrong product")
    compiled = {"Direct3D11": "dx11.v2", "Vulkan": "vulkan.v1", "OpenGL": "opengl.v1"}[api]
    require(plan["TargetRecipe"] == "ncma.windows." + compiled, "wrong graphics recipe")
    game = plan["game"]
    require(game["Identity"]["RuntimeMode"] == runtime and game["Display"]["View"] == MODES[sample] and
            game["Schema"] == (2 if api == "Direct3D11" else 4), "invalid runtime or format")
    runtime_data = checked(package, "game.runtime.json")
    require(runtime_data["schema"] == game["Schema"] and
            runtime_data["identity"] == {k[0].lower() + k[1:]: v for k, v in game["Identity"].items()} and
            runtime_data["identity"]["planHash"] == index["planHash"] and
            runtime_data["identity"]["projectId"] == index["projectId"] and
            runtime_data["identity"]["profileId"] == index["profileId"] and
            runtime_data["display"]["view"] == MODES[sample] and
            test["Backend"] == list(APIS.values()).index(api), "different runtime manifest")
    if api == "Direct3D11":
        require("graphics" not in runtime_data and "Graphics" not in game, "changed legacy format")
    else:
        link = game["Graphics"]
        loader = sha(child(package, "plugins/vulkan-1.dll")) if api == "Vulkan" else None
        provider = "ncma.render." + ("flat2d" if sample == "Console" else "scene-hud")
        require(link["Renderer"] == api and link["Programs"] == plan["selection"]["Programs"] and
                link["Provider"] == provider and link["BuildUnit"] == "ncma.render." + api.lower() and
                link["Required"] == plan["selection"]["Required"] and link["RuntimeHash"] == loader and
                link["RendererHash"] == sha(child(package, "plugins/NcmaRenderer.dll")) and
                runtime_data["graphics"] == {k[0].lower() + k[1:]: v for k, v in link.items()} and
                link["Recipe"] == plan["TargetRecipe"], "game graphics identity")
    verify_launches(folder, api, index, identity, plan, launch)
    require(launch["Exit"] == 0 and launch["frames"] > 3 and launch["tick"] > 2 and not launch["soak"],
            "missing relocated launch")
    require(launch["runtimeOrigin"] == ("bundled" if runtime == "SelfContained" else "shared-net8"), "runtime origin")
    g = launch["graphics"]
    files = {f["path"]: (f["size"], f["sha256"]) for f in index["files"]}
    require(len(files) == len(index["files"]) and "NcmaPlayer.exe" in files and
            ("coreclr.dll" in files) == (runtime == "SelfContained"), "unexpected managed runtime")
    files["game.index.json"] = (child(package, "game.index.json").stat().st_size, identity)
    for location in (package, child(folder, "Game")):
        actual = {p.relative_to(location).as_posix() for p in location.rglob("*") if p.is_file()}
        require(actual == set(files), "file closure changed")
        for name, (length, digest) in files.items():
            path = child(location, name)
            require(path.stat().st_size == length and sha(path) == digest, f"modified product {name}")
    sdk = child(base, "sdk" if api == "Direct3D11" else "sdk/backends/" + api)
    require(sha(child(sdk, "ncma-game-sdk.json")) == plan["sdk"]["KitSha256"], "SDK changed")
    for item in plan["selection"]["Files"]:
        name = item["Path"]
        require(files[name] == (item["Bytes"], item["Sha256"]) and sha(child(sdk, name)) == item["Sha256"],
                "different reviewed graphics artifact")
    count = sum(f.endswith(".ncshader") for f in files)
    require(count == (1 if sample == "Console" else 13) and
            ("plugins/vulkan-1.dll" in files) == ("licenses/VulkanRT-License.txt" in files) == (api == "Vulkan") and
            ("plugins/NcmaAnimationKernel.dll" in files) == (sample == "Guard") and
            not any(path.startswith(("backends/", "tools/")) or path.lower().endswith(
                (".hlsl", ".glsl", ".cpp", ".cs", ".pdb", "dxcompiler.dll", "ncmagui.dll", "vklayer_khronos_validation.dll"))
                    for path in files), "graphics closure")
    zip_path = child(folder, archive["Zip"])
    require(sha(zip_path) == archive["Sha256"] and zip_path.stat().st_size == archive["Bytes"], "ZIP digest")
    with zipfile.ZipFile(zip_path) as z:
        require(len(z.infolist()) == len(files) and set(z.namelist()) == set(files), "ZIP membership")
        for entry in z.infolist():
            length, digest = files[entry.filename]
            require(entry.file_size == length, "ZIP file size")
            with z.open(entry) as f:
                require(content_sha(f) == digest, f"ZIP content {entry.filename}")
    return dict(product=identity, source=test["Source"], toolchain=test["Toolchain"], project=test["Project"], sdk=plan["sdk"]["KitSha256"],
                runtime=runtime, plan=plan["Hash"], recipe=plan["RecipeHash"], programs=plan["selection"]["Programs"],
                input=plan["input"], scene=plan["sceneContent"], backend=api, variants=count,
                adapter=g["adapter"], api=g["apiVersion"], driver=g["driver"], launchFrames=launch["frames"],
                unpacked=sum(n for n, _ in files.values()), zip=archive["Bytes"], zipSha256=archive["Sha256"],
                privatePeak=launch["PeakPrivate"], testedDirectory=str(package), archive=str(zip_path))


def probe(root, api):
    folder = child(root, "faults-" + api)
    faults = checked(folder, "faults.json")
    require(faults["name"] == api and faults["simulated"] and faults["LiveResources"] == faults["OutstandingLeases"] == 0
            and len(faults["cases"]) == (14 if api == "Vulkan" else 9), "unbalanced fault matrix")
    if api == "Vulkan":
        for stage, code in (("build", 7), ("loader", 3), ("vulkan_present_queue", 3)):
            result = checked(folder, stage + ".json")
            graphics_data = result["graphics"]
            require(result["exitCode"] == code and not result["tick"] and not result["renderedFrames"] and
                    graphics_data["requested"] == api and graphics_data["actual"] is None and
                    graphics_data["failedStage"] == stage and graphics_data["guidance"], "silent fallback")
    probes = {}
    for kind, expected in (("validation", 26), ("scene", 465), ("windows", 50), ("borderless", 26)):
        row = checked(root, kind + "-" + api + ("/scene.json" if kind == "scene" else "/graphics.json"))
        d = row.get("device", row.get("Device"))
        stats = row["stats"]
        require(d["Backend"] == list(APIS.values()).index(api) and d["PureUi"] == (kind != "scene") and
                stats["ValidationErrors"] == stats["ValidationWarnings"] == 0 and
                stats["SubmittedFrames"] == stats["Presents"] == expected, "API messages or frame discrepancy")
        if kind in ("validation", "scene"):
            require(d["Features"] & 128 and (api != "Vulkan" or d["Features"] & 256), "inactive validation")
        if kind == "scene":
            require(row["checks"] >= 148 and len(row["evidence"]) >= 80, "scene probe coverage")
        if kind == "borderless":
            require(row["Minimized"] and row["CloseRequested"], "minimized close not checked")
        probes[kind] = dict(device=d, presents=stats["Presents"], checks=row.get("checks", len(row.get("cases", []))))
    probes["injections"] = len(faults["cases"])
    return probes


def fingerprint(value):
    return hashlib.sha256(json.dumps(value, ensure_ascii=False, sort_keys=True,
                                     separators=(",", ":")).encode()).hexdigest().upper()


def replay_case(folder, phase, info, validate, recover=False, capture=False):
    data = checked(folder, phase + "-input.json")
    host = checked(folder, data["log"])
    frame = checked(folder, phase + "-frames.json")
    ready = checked(folder, phase + "-ready.json")
    events = child(folder, phase + "-events.sha256").read_text(encoding="ascii").strip()
    g = frame["Graphics"]
    counts = graphics(g, info["backend"], validate, recover)
    game, present = host["game"], host["graphics"]
    route = game["route"]
    require(re.fullmatch("[0-9A-F]{64}", events) and data["inputs"] and
            host["exitCode"] == host["validationWarnings"] == host["validationErrors"] == 0 and
            not host["shutdownErrors"] and not host["fault"] and host["sessionId"] == data["SessionId"] and
            host["tick"] == data["Tick"] and host["renderedFrames"] == counts["Presented"] and
            host["projectId"] == info["project"] and info["product"] == frame["Identity"] == game["payload"] and
            ready["Run"] == route["run"] and ready["PlanHash"] == frame["PlanHash"] == game["planHash"] == info["plan"]
            and all(present[k[0].lower() + k[1:]] == g[k] for k in (
                "Requested", "Compiled", "Actual", "Adapter", "Driver", "ApiVersion", "Generation",
                "VendorId", "DeviceId", "Validation", "SyncValidation", "ResetNotification", "FailedStage", "Recoveries"))
            and present["frames"] == {k[0].lower() + k[1:]: v for k, v in counts.items()} and
            (present["firstFault"] is None if not recover else
             all(present["firstFault"][k[0].lower() + k[1:]] == g["FirstFault"][k] for k in (
                 "Backend", "Generation", "Frame", "Operation", "NativeCode", "DeviceReason", "NativeDomain")))
            and not game["cuesDropped"] and
            game["landedHits"] == game["impactRequests"] and bool(data["shots"]) is capture,
            f"mismatched host report {folder}/{phase}")
    for image in data["shots"]:
        require(child(folder, f"{phase}-{image}.bmp").stat().st_size > 54, "missing capture")
    state = dict(events=events, input=fingerprint([data["inputs"], data["marks"]]), ticks=data["Tick"],
                 hits=game["landedHits"], cues=game["cuesPlayed"], writes=route["writes"],
                 revision=route["revision"], restores=route["restores"], completed=route["completed"],
                 checkpoints=[s["checkpoint"] for s in route["segments"]])
    return state, host, g


def continuity(folder, info, interrupt):
    seconds = 1 if interrupt else 3600
    data = checked(folder, "result.json")
    host = data["report"]
    g = host["Graphics"]
    frames = graphics(g, info["backend"], interrupt, interrupt)
    route = host["Game"]["Route"]
    require(host["ProjectId"] == info["project"] and host["Game"]["PlanHash"] == info["plan"] and
            host["Reason"] == "completed" and not host["Fault"] and not host["ReportError"] and
            host["FixedDeltaSeconds"] == 1 / 60 and host["FrameRateLimit"] == 60 and
            host["Game"]["LandedHits"] == host["Game"]["ImpactRequests"] == host["Game"]["CuesDropped"] == 0 and
            not host["Game"]["FailureStage"] and not route["CloseFailures"] and not route["SaveFailures"] and
            route["Revision"] == 1 and seconds <= data["seconds"] <= host["ElapsedSeconds"],
            "different game or incomplete active interval")
    require(data["kind"] == ("transition" if interrupt else "endurance") and data["target"] == seconds and
            data["Identity"] == info["product"] == host["Game"]["Payload"] and
            data["issued"] and data["complete"] and data["seconds"] >= seconds and data["recovered"] is interrupt and
            data["approvals"] == int(interrupt) and not data["skipped"] and
            not host["ShutdownErrors"] and host["ExitCode"] == host["ValidationErrors"] == host["ValidationWarnings"] == 0
            and frames["Presented"] == host["RenderedFrames"] == host["Tick"] == data["startFrames"] + data["frames"] and
            len(route["Segments"]) == 2 and route["Writes"] == 1 and route["Rejected"] == int(interrupt) and
            not route["Failures"] and route["Segments"][0]["Ticks"] + data["startTick"] == data["startFrames"] and
            route["Segments"][1]["Ticks"] == data["startTick"] + data["frames"],
            "level continuity or presentation failure")
    readings = [json.loads(line) for line in child(folder, "samples.jsonl").read_text("utf-8-sig").splitlines()]
    require(len(readings) == data["readings"] >= 2 and 0 <= readings[0]["elapsed"] < 1 and
            readings[0]["presented"] == data["startFrames"] and readings[0]["Tick"] == data["startTick"] and
            seconds <= readings[-1]["elapsed"] <= data["seconds"] and readings[-1]["presented"] == frames["Presented"] and
            all(p["elapsed"] < seconds for p in readings[:-1]) and
            all(b["elapsed"] >= a["elapsed"] + 5 for a, b in zip(readings, readings[1:-1])) and
            all(b["elapsed"] > a["elapsed"] and b["presented"] > a["presented"] and b["cpu"] >= a["cpu"]
                for a, b in zip(readings, readings[1:])) and
            all(p["Generation"] == g["Generation"] and p["presented"] - data["startFrames"] == p["Tick"] - data["startTick"]
                and math.isfinite(p["cpu"]) and p["cpu"] >= 0 and len(p["Domains"]) == 8
                and {d["Domain"] for d in p["Domains"]} == set(range(8))
                and all(type(d[k]) is int and d[k] >= 0 for d in p["Domains"] for k in ("LiveResources", "LogicalBytes"))
                for p in readings), "invalid continuity samples")
    counters = ("PrivateMemorySize64", "WorkingSet64", "HandleCount")
    require(all(type(p[k]) is int and p[k] > 0 for p in readings for k in counters), "invalid process counters")
    return dict(seconds=data["seconds"], frames=data["frames"], ticks=host["Tick"], reads=len(readings),
                segmentTicks=route["Segments"][1]["Ticks"] - data["startTick"],
                fps=data["frames"] / data["seconds"], graphics=g,
                first={k: readings[0][k] for k in counters}, last={k: readings[-1][k] for k in counters},
                peak={k: max(p[k] for p in readings) for k in counters},
                logicalPeak=max(sum(d["LogicalBytes"] for d in p["Domains"]) for p in readings),
                maxInterval=max(b["elapsed"] - a["elapsed"] for a, b in zip(readings, readings[1:])),
                cpuSeconds=(readings[-1]["cpu"] - readings[0]["cpu"]) / 1000,
                firstDevice=readings[0]["diagnostics"], lastDevice=readings[-1]["diagnostics"],
                series=[] if interrupt else [
                    [p["elapsed"], p["presented"], p["PrivateMemorySize64"], p["WorkingSet64"],
                     p["HandleCount"], sum(d["LogicalBytes"] for d in p["Domains"])] for p in readings])


def replay(folder, info):
    routes, recovery = {}, {}
    for phase in SEGMENTS:
        expected, host, g = replay_case(child(folder, "route-0"), phase, info, True, capture=True)
        again, _, _ = replay_case(child(folder, "repeat"), phase, info, True)
        require(expected == again, "repeat diverged")
        routes[phase] = expected
        if phase in SEGMENTS[:2]:
            again, _, device = replay_case(child(folder, "rebuild"), phase, info, True, True)
            require(expected == again, "rebuild changed gameplay")
            recovery[phase] = device
    return dict(routes=routes, recovery=recovery, transition=continuity(child(folder, "transition"), info, True))


def check_trace(folder, phase, info, config, observed, host, validate, cycles):
    path = child(folder, phase + ".nctrace")
    header, frames, trailer = v13["stream"](path)
    review = checked(folder, phase + "-review.json")
    art = review["baseline"]
    key = host["renderer"]
    require(review["format"] == "ncma.profile-review" and review["version"] == header["Version"] == 1
            and art["Sha256"] == sha(path) and art["Complete"] and art["Run"] == header["Run"] and
            header["Build"].split("/")[0] == config and header["Renderer"] == key and header["Adapter"]
            and header["Driver"] and header["ReusesBuffer"] and header["DebugLayer"] is validate and
            header["Project"] == info["project"] and header["SourceHash"] == info["source"] and
            header["Plan"] == info["plan"] and header["Product"] == info["product"] and
            header["Toolchain"] == info["toolchain"] and header["BudgetMs"] == 40 and
            header["Route"].endswith("/" + phase) and header["ReplayHash"] == trailer["InputDigest"] and
            trailer["EventDigest"] and (header["Width"], header["Height"], header["FrameLimit"]) == (960, 540, 60)
            and not header["VSync"] and header["Dpi"] == 1 and header["FixedDelta"] == 1 / 60, "trace provenance")
    require(trailer["ExitCode"] == trailer["BudgetDrops"] == trailer["QueueDrops"] == 0 and trailer["ShutdownClean"]
            and trailer["Written"] == trailer["Produced"] == len(frames) and trailer["Result"] == host["stateSha256"]
            and trailer["Frames"] == observed["Frames"] and trailer["Ticks"] == observed["Ticks"] and
            all(f["Loop"]["Sequence"] == i and not f["Readback"] and
                f["TickAfter"] - f["TickBefore"] == sum(step["Committed"] for step in f["Steps"])
                for i, f in enumerate(frames, 1)), "trace loss")
    frequency = header["Frequency"]
    active = [f for f in frames if not (f["Paused"] or f["Unfocused"] or f["NoSurface"] or f["State"]["Title"] or
              f["TransitionTicks"] or f["Loop"]["Outcome"])]
    stats, subset = v13["stats"], v13["subset"]
    require(subset(stats(frames, frequency), art["Loops"]) and subset(stats(active, frequency), art["Gameplay"]),
            "incorrect host quantiles")
    require(len(art["Gpu"]) == len(art["lanes"]) == 4 and
            art["Gpu"][0]["Expected"] == sum("Presentation" in f for f in frames), "frame lane missing")
    for index, (lane, values) in enumerate(zip(art["Gpu"], art["lanes"], strict=True)):
        times = values["times"]
        require(lane["Lane"] == index and times["Count"] == lane["Valid"] and
                lane["Expected"] == sum(lane[k] for k in ("Valid", "Pending", "Disjoint", "Invalid", "Failed", "Unknown"))
                and all((times[k] is not None) == bool(lane["Valid"]) for k in ("P50", "P95", "P99")),
                "invalid GPU timing scope")
    after = trailer["AfterShutdown"]
    points = [header["Ready"], *(f["Memory"] for f in frames if "Memory" in f), trailer["BeforeShutdown"], after]
    require(all(p["Available"] for p in points) and "Ledger" not in after, "trace retained renderer")
    usage = v13["activity"](frames, header, art)
    transfers = Counter()
    for frame in frames:
        transfers.update({k: n for k, n in frame.get("Presentation", {}).get("Counters", {}).items()
                          if k.endswith("Bytes")})
    byte_keys = ("PrivateBytes", "WorkingSet", "Handles", "Managed", "GcCommitted")
    result = dict(run=header["Run"], digest=art["Sha256"], input=header["ReplayHash"], initial=header["InitialProgress"],
                  output=trailer["Result"], gpu=art["Gpu"], lanes=art["lanes"], startup=art["StartupMs"],
                  shutdown=art["ShutdownMs"], loops=art["Loops"], gameplay=art["Gameplay"],
                  changed=[f["TransitionTicks"] * 1000 / frequency for f in frames if f["TransitionTicks"]],
                  transitions=art["Transitions"], returns=art["Returns"], writer=trailer["WriterAllocated"],
                  capture=trailer["ObservationAllocated"], ownerBytes=sum(f["Loop"]["OwnerAllocatedBytes"] for f in frames),
                  stableOwnerBytes=sum(f["Loop"]["OwnerAllocatedBytes"] for f in active), bytes=dict(transfers),
                  observations=len(points), peaks={k: max(p[k] for p in points) for k in byte_keys},
                  after={k: after[k] for k in byte_keys},
                  logicalPeak=max(sum(d["LogicalBytes"] for d in p["Ledger"]["Domains"]) for p in points if "Ledger" in p),
                  activity=usage, environment={k: header.get(k) for k in (
                      "Build", "Platform", "Runtime", "Cpu", "Renderer", "DebugLayer", "Adapter", "Driver",
                      "VSync", "Quality", "FrameLimit", "Width", "Height", "Dpi", "FixedDelta", "Mode", "Camera",
                      "Frequency", "Toolchain")})
    if not cycles:
        # The process callback interval can span a transition. Never use the
        # active gameplay P95 or a Present duration to infer this interval.
        timing = observed["Cadence"]
        bounds = cadence["windows"](frames, frequency)
        require(len(bounds) == timing["Samples"] + 1 and math.isfinite(timing["P95Ms"]),
                "missing callback intervals")
        # In the overflow bin the Player records the peak, not an order statistic.
        result["cadenceWindow"] = (cadence["locate"](frames, bounds, frequency, timing)
                                   if timing["P95Ms"] <= 999.9 else None)
    if cycles:
        cycle = checked(folder, phase + "-cycles.json")
        start, end = cycle["start"], cycle["last"]
        steady = frames[start-1:end]
        require(start > 0 and len(steady) == end - start + 1 == 120 and
                all(f["State"]["Generation"] == f["SourceGeneration"] == 4 and
                    not f["State"]["Title"] and f["TickAfter"] == f["TickBefore"] + 1 for f in steady)
                and subset(stats(steady, frequency), cycle["times"]), "steady interval")
        titles = cycle["titles"]
        require(len(titles) == 20 and len(cycle["comparisons"]) == 19, "wrong number of cycles")
        generation, ownership = 0, None
        for i, anchor in enumerate(titles):
            f = frames[anchor["Sequence"]-1]
            p = f["Memory"]
            require(f["State"]["Title"] and not f["State"]["Bodies"] and not f["State"]["Retiring"] and
                    f["State"]["Generation"] == f["SourceGeneration"] > generation and
                    all(p[k] == anchor[k] for k in ("PrivateBytes", "Handles")), "title anchor")
            generation = f["SourceGeneration"]
            now = v13["title_ownership"](p)
            if i:
                diff = cycle["comparisons"][i-1]
                require(now == ownership and diff["SameDevice"] and diff["SameState"] and diff["FullInventory"] and
                        diff["Before"] == titles[0]["Sequence"] and diff["After"] == anchor["Sequence"] and
                        all(diff[k] == anchor[k] - titles[0][k] for k in ("PrivateBytes", "Handles")),
                        "drained title ownership changed")
            ownership = now
        growth = {str(i): {k: titles[i-1][k] - titles[0][k] for k in ("PrivateBytes", "Handles")} for i in (10, 20)}
        result.update(steady=cycle["times"], anchors=titles, growth=growth,
                      reviewGrowth=any(t["PrivateBytes"] > 64 * MIB or t["Handles"] > 32 for t in growth.values()))
    return result


def segment(directory, phase, info, config, validate, profile, reference, sessions, cycles=False):
    state, host, device = replay_case(directory, phase, info, validate)
    recorded = checked(directory, phase + "-measure.json")
    require(state == reference and recorded["Enabled"] is profile and
            recorded["Session"] == host["sessionId"] and recorded["Session"] not in sessions and
            recorded["Events"] == state["events"] and recorded["Frames"] == host["renderedFrames"] and
            recorded["Ticks"] == state["ticks"] and recorded["Hits"] == recorded["Impacts"] == state["hits"]
            and not recorded["Drops"] and recorded["Cadence"]["Samples"] > 0, "changed measurement inputs or output")
    sessions.add(recorded["Session"])
    row = dict(folder=directory.name, phase=phase, backend=info["backend"], profile=profile, validation=validate,
               measurement=recorded, device=device)
    if profile:
        row["trace"] = check_trace(directory, phase, info, config, recorded, host, validate, cycles)
    else:
        require(not (directory / (phase + ".nctrace")).exists(), "unexpected profile")
    return row


def stress(folder, info, config, sessions):
    directory = child(folder, "cycles")
    state, _, _ = replay_case(directory, "retry", info, True)
    rows = []
    for name, profile in (("cycles", False), ("cycleprofile", True)):
        current = child(folder, name)
        row = segment(current, "retry", info, config, not profile, profile, state, sessions, True)
        diagnostics = checked(current, "retry-devices.json")
        require(len(diagnostics) == 20, "incomplete device diagnostics")
        row["deviceSamples"] = diagnostics
        rows.append(row)
    return dict(state=state, validation=rows[0], normal=rows[1])


def compare_frames(root, policy_path, mode, api):
    checker = runpy.run_path(str(Path(__file__).with_name("Inspect-M14Graphics.py")))
    policy = checker["read"](policy_path)
    target = child(root, "diff/" + mode + "-" + api)
    reference = "Direct3D11"

    def load_frames(device):
        key = next(k for k, v in APIS.items() if v == device)
        if mode in ("ui", "scene"):
            path = ("validation" if mode == "ui" else "scene") + "-" + device
        else:
            path = f"{mode.title()}/{key}/route-0"
        return checker["load_frames"](child(root, path), mode, device)

    frames, state, count = load_frames(reference)
    actual, other, unique = load_frames(api)
    expect = {"ui": 3, "scene": 40, "console": 13, "guard": 14}
    require(state == other and frames.keys() == actual.keys() and len(frames) == expect[mode], "frame identity")
    if mode in ("console", "guard"):
        require(min(count, unique) >= policy["replay"]["minimumDistinctFrames"], "insufficient frames")
    report = checked(target, "diff.json")
    require(report["schema"] == policy["schema"] == 1 and report["mode"] == mode and report["backend"] == api
            and report["pairedState"] == checker["digest"](json.dumps(state, sort_keys=True).encode())
            and report["policy"] == sha(policy_path) and policy["reference"] == reference and report["passed"]
            and report["frames"].keys() == frames.keys(), "invalid comparison")
    for name, image in frames.items():
        row = checker["compare"](image, actual[name], mode, policy, child(target, name + ".npz"), verify=True)
        require(row["passed"] and row == report["frames"][name], f"{api} {mode} {name} image mismatch")
    rows = list(report["frames"].values())
    return dict(count=len(rows), matched=sum(v["actual"] == v["reference"] for v in rows),
                maximum=max(v["peak"] for v in rows), over=sum(v["over"] for v in rows),
                changed=sum(v["changed"] for v in rows), digest=sha(child(target, "diff.json")))


def verify_cook(base, api):
    sdk = child(base, "sdk/backends/" + api)
    library = child(sdk, "plugins/NcmaRenderer.dll").read_bytes()
    # A build may use -ShaderSet after the initial cook. Select by the marker
    # in the packaged module, then verify the entire inventory against the SDK.
    candidates = [base.parent] + sorted(base.parent.glob("shaders-*"))
    for output in candidates:
        path = output / "programs" / api / "approval/PortablePrograms.h"
        if not path.is_file():
            continue
        header = child(base.parent, path).read_text(encoding="utf-8")
        match = re.search(r"NCMA_PROGRAMS_V2:" + api.lower() + r":[A-F0-9]{64}", header)
        if match and match[0].encode("ascii") in library:
            break
    else:
        raise ValueError("No matching offline programs for " + api)
    cold, warm = (child(output, stage + "/" + api) for stage in ("programs", "warm"))
    first, second = (checked(p, "approval/cook.json") for p in (cold, warm))
    require(first["backend"] == second["backend"] == api and first["contract"] == second["contract"] == 2
            and first["tools"] == second["tools"] and first["tools"] and
            first["packages"] == second["packages"] == 38 and second["compiled"] == 0 and
            first["hits"] + first["compiled"] == second["hits"] == len(first["programs"]) == 29 and
            sum(p["hit"] for p in first["programs"]) == first["hits"] and
            [dict(p, hit=True) for p in first["programs"]] == second["programs"], "cold and warm cook differ")
    environment = "vulkan1.2" if api == "Vulkan" else "opengl4.5"
    require(len({p["key"] for p in first["programs"]}) == 29 and
            all(p["environment"] == environment and p["digest"] in header for p in first["programs"]),
            "invalid target or missing approved program")
    names = [{f.relative_to(p).as_posix() for f in p.rglob("*") if f.is_file()} for p in (cold, warm)]
    require(names[0] == names[1] and sum(n.endswith((".ncshader", ".nph")) for n in names[0]) == 38,
            "cook closure")
    for name in names[0] - {"approval/cook.json"}:
        digest = sha(child(cold, name))
        require(digest == sha(child(warm, name)) and
                (not name.startswith("assets/") or digest == sha(child(sdk, name))), f"changed program {name}")
    return dict(tools=first["tools"], compiled=first["compiled"], hits=first["hits"], warmHits=second["hits"],
                marker=match[0], packages=first["packages"], receipt=sha(child(cold, "approval/cook.json")))


def check_inputs(root, base):
    batch = checked(root, "batch.json")
    deploy = checked(base, "development.json")
    repo = base.parents[4]
    config = batch["configuration"]
    require(sha(child(base, "development.json")) == batch["deployment"] and
            all(deploy[k] == batch[k] for k in ("configuration", "run", "set", "schema")) and
            config in ("Release", "Debug") and deploy["schema"] == 1 and deploy["backends"] == list(APIS.values()),
            "test deployment changed")
    indexed = {f["path"] for f in deploy["files"]}
    actual = {f.relative_to(base).as_posix() for name in ("editor", "player", "sdk")
              for f in child(base, name).rglob("*") if f.is_file()}
    require(len(indexed) == len(deploy["files"]) and indexed == actual, "deployment inventory changed")
    for file in deploy["files"]:
        path = child(base, file["path"])
        require(path.stat().st_size == file["bytes"] and sha(path) == file["sha256"], f"changed {path}")
    # Optional development backends each carry their own index. They must not
    # become a prerequisite for an editor or an unrelated Player invocation.
    for subdir, api in (("editor", "Direct3D11"), ("player", "Direct3D11"),
                        ("player/backends/Vulkan", "Vulkan"), ("player/backends/OpenGL", "OpenGL")):
        path = child(base, subdir)
        local = checked(path, "deployment-manifest.json")
        require(local["schemaVersion"] == 1 and local["renderer"] == api and not local["production"] and
                local["configuration"] == config and local["publishMode"] == "framework-dependent",
                "wrong host manifest")
        if subdir == "editor":
            require(local["product"] == "NcmaEngine-editor-candidate", "editor cannot bind import worker")
        files = {f["path"]: (f["size"], f["sha256"]) for f in local["files"]}
        expected = {f["path"][len(subdir)+1:]: (f["bytes"], f["sha256"]) for f in deploy["files"]
                    if f["path"].startswith(subdir + "/") and not
                    f["path"][len(subdir)+1:].startswith(("backends/", "tools/game-sdk/", "deployment-manifest.json"))}
        require(files == expected and len(local["files"]) == len(files) and
                all(f"assets/{group}/defaults.json" in files for group in
                    ("shaders", "postprocess", "shadows", "environments")), "missing host library")
    kits = {p[4:]: sha(child(base, p)) for p in indexed if p.startswith("sdk/")}
    embedded = {p[len("editor/tools/game-sdk/"):]: sha(child(base, p))
                for p in indexed if p.startswith("editor/tools/game-sdk/")}
    require(kits and kits == embedded, "editor and standalone SDK mismatch")
    hosts = batch.get("testFiles")
    require(hosts, "missing test host manifest")
    expected = {f["path"] for f in hosts}
    require(len(hosts) == len(expected) and expected ==
            {f.relative_to(root).as_posix() for f in child(root, "hosts").rglob("*") if f.is_file()},
            "incomplete test host")
    for file in hosts:
        require(sha(child(root, file["path"])) == file["sha256"], "test dependency changed")
    for name, key in (("Rendering", "graphicsTests"), ("Editor.Services", "gameTests")):
        kit = "Ncma." + name + ".Tests"
        path = child(root, f"hosts/{kit}/{config}/net8.0/{kit}.dll")
        require(sha(path) == batch[key], "test host changed")
    policy = child(repo, "tests/M14/graphics-policy.json")
    require(sha(policy) == batch["policy"], "changed policy")
    return batch, policy


def audit_commands(root, stage, expected, *, replay=False):
    records = []
    for file in sorted(child(root, "logs").glob(stage + "-*/commands.jsonl"), key=lambda p: p.stat().st_mtime_ns):
        for line in child(root, file).read_text(encoding="utf-8-sig").splitlines():
            record = json.loads(line)
            require(math.isfinite(record["seconds"]) and record["seconds"] > 0 and record["code"] == 0,
                    f"command failed in {file}")
            if replay:
                sample, key, mode = record["name"].split("-", 2)
                args = record["arguments"]
                host = "hosts/Ncma.Editor.Services.Tests/Release/net8.0/Ncma.Editor.Services.Tests.dll"
                require(sample in MODES and key in APIS and Path(record["tool"]).name.lower() == "dotnet.exe" and
                        len(args) == 4 and Path(args[0]) == child(root, host) and args[1] == "--m14-replay" and
                        Path(args[2]) == child(root, f"{sample}/{key}") and args[3] == mode and
                        (stage != "Endurance" or (mode == "endurance" and record["seconds"] >= 3600)),
                        "recorded command differs from replay")
            child(file.parent, record["name"] + ".log")
            records.append((file.parent, record["name"]))
    require(len(records) == len(set(name for _, name in records)) == expected, f"incomplete {stage}")
    return records


def editor_project(root, sample, logs, project):
    sources = [p for p in child(root, sample).iterdir() if re.fullmatch("[0-9a-f]{32}", p.name)]
    require(len(sources) == 1, "unexpected author project count")
    source = child(root, sources[0] / "Source")
    copy = child(logs, "project-" + sample)
    require(checked(copy, "Relay.ncmaproject")["projectId"] == project, "different project in editor")
    files = {p.relative_to(source).as_posix() for p in source.rglob("*") if p.is_file()}
    edited = {p.relative_to(copy).as_posix() for p in copy.rglob("*") if p.is_file()}
    require(files == edited - {"out/asset-authoring/project.lock"} and
            all(sha(child(source, f)) == sha(child(copy, f)) for f in files), "editor modified project content")
    for suffix, api in (("", "Direct3D11"), ("Vulkan", "Vulkan"), ("OpenGL", "OpenGL")):
        profile = checked(copy, f"Settings/BuildProfiles/Release{suffix}.ncexport")
        require(profile.get("renderer", "Direct3D11") == api, "wrong editor profile")
    lines = child(logs, f"editor-{sample}.log").read_text("utf-8-sig").splitlines()
    require("candidate_dx11_scene frames=12; resources released" in lines, "no scene from the editor")
    costs = [json.loads(line)["startupCosts"] for line in lines if line.startswith('{"startupCosts"')]
    require(len(costs) == 1 and [item["Call"] for item in costs[0]["Calls"]] == [0, 1] and
            all(item["Completed"] for item in costs[0]["Calls"]), "incomplete editor startup")
    return dict(project=project, files=len(files), frames=12, report=sha(child(logs, f"editor-{sample}.log")))


def functional(root, base, batch, policy, sessions):
    config = batch["configuration"]
    summary = {"cook": {api: verify_cook(base, api) for api in ("Vulkan", "OpenGL")}}
    for name, count in (("Probes", 1), ("Graphics", 6), ("Windows", 6), ("Faults", 3),
                        ("Refusals", 2), ("Replay", 24), ("Compare", 8), ("Cycles", 12)):
        audit_commands(root, name, count)
    launches = {name: folder for folder, name in audit_commands(root, "Development", 4)}
    require("editor" in launches, "editor smoke")
    for key, api in APIS.items():
        player = "d3d11" if key == "dx11" else key
        log = checked(launches["player-" + player], player + ".json")
        g = log["graphics"]
        require(g["requested"] == g["compiled"] == g["actual"] == api and log["renderedFrames"] > 0 and
                log["tick"] >= 16 and log["exitCode"] == log["validationWarnings"] == log["validationErrors"] == 0
                and not log["shutdownErrors"], "development player")
    summary["probes"] = {api: probe(root, api) for api in APIS.values()}
    exports = {name: folder for folder, name in audit_commands(root, "Export", 4)}
    summary["editor"] = {}
    summary["refusals"] = {}
    cases = {}
    for sample in MODES:
        refusals = checked(root, f"{sample}/refusals/refusals.json")
        require(len({row["test"] for row in refusals}) == len(refusals) == 58 and
                all(row["diagnostic"] for row in refusals), "partial negative tests")
        summary["refusals"][sample] = len(refusals)
        seen = {}
        cases[sample] = group = {}
        for key, api in APIS.items():
            folder = child(root, f"{sample}/{key}")
            print("Verifying", sample, api, flush=True)
            info = verify_product(folder, base, api, sample, batch["runtime"])
            loaded = checked(folder, "loaded.json")
            required = {"NcmaPlatform.dll", "NcmaRenderer.dll", "NcmaText.dll", "glfw3.dll"}
            if sample == "Guard":
                required.update(("NcmaPhysics.dll", "NcmaAnimationKernel.dll"))
            if key == "vulkan":
                required.add("vulkan-1.dll")
            require(set(loaded["native"]) == required and
                    not any(s.startswith(("Ncma.Editor", "Ncma.Import")) for s in loaded["managed"]), "module closure")
            play = replay(folder, info)
            cycles = stress(folder, info, config, sessions)
            for k in ("project", "scene", "source", "input"):
                require(seen.setdefault(k, info[k]) == info[k], f"{sample} {k} changed")
            require(seen.setdefault("replay", play["routes"]) == play["routes"] and
                    seen.setdefault("cycles", cycles["state"]) == cycles["state"], "different gameplay outcomes")
            group[key] = dict(product=info, play=play, stress=cycles)
        require("export-" + sample in exports, "missing game export")
        summary["editor"][sample] = editor_project(root, sample, exports["editor-" + sample], seen["project"])
        for k in ("recipe", "plan", "product", "sdk", "programs"):
            require(len({item["product"][k] for item in group.values()}) == 3, f"unbound {k}")
    summary["cases"] = cases
    summary["images"] = {api: {mode: compare_frames(root, policy, mode, api)
                                for mode in ("ui", "scene", "console", "guard")} for api in ("Vulkan", "OpenGL")}
    return summary



def measure(root, cases, groups, sessions):
    rows, names = [], []

    def add(sample, key, alternative, group, trial, mode):
        info = cases[sample][key]
        folder = child(root, f"{sample}/{key}/{mode}-{trial}")
        previous = None
        for index, phase in enumerate(SEGMENTS[:2]):
            names.append(f"{sample}-{key}-{mode}-{trial}-{index}")
            row = segment(folder, phase, info["product"], "Release", mode in ("validation", "debugprofile"),
                          mode in ("profile", "debugprofile"), info["play"]["routes"][phase], sessions)
            require(row["measurement"]["Pid"] != previous, "reused segment process")
            previous = row["measurement"]["Pid"]
            row.update(sample=sample, key=key, comparison=alternative, group=group, trial=trial, mode=mode)
            rows.append(row)

    for sample in MODES:
        trial = 0
        for alternative in ("vulkan", "opengl"):
            for group in range(1, groups + 1):
                for mode in ("plain", "profile", "profile", "plain"):
                    for key in ("dx11", alternative, alternative, "dx11"):
                        trial += 1
                        add(sample, key, alternative, group, trial, mode)
        for key in APIS:
            for mode in ("validation", "debugprofile"):
                add(sample, key, None, 0, 0, mode)
    recorded = audit_commands(root, "Measure", len(names), replay=True)
    require(names == [n for _, n in recorded], "changed ABBA order")
    return rows


def performance(rows, groups):
    results, costs, validation = [], [], []
    host, inputs = {}, {}
    for row in rows:
        if row["profile"]:
            t = row["trace"]
            e = t["environment"]
            key = (row["sample"], row["phase"])
            signature = [e[k] for k in ("Build", "Platform", "Runtime", "Cpu", "VSync", "Quality", "FrameLimit",
                                         "Width", "Height", "Dpi", "FixedDelta", "Mode", "Camera", "Frequency")]
            require(host.setdefault(key, signature) == signature, "different experiment environment")
            key += (row["key"],)
            identity = (t["input"], t["initial"], e["Adapter"], e["Driver"], e["Toolchain"])
            require(inputs.setdefault(key, identity) == identity, "replay, initial progress or device changed")
        if row["validation"]:
            validation.append(dict(sample=row["sample"], phase=row["phase"], key=row["key"], profile=row["profile"],
                                   measurement=row["measurement"], gpu=row.get("trace", {}).get("gpu")))

    def summary(items):
        measurements = [r["measurement"] for r in items]
        return dict(count=len(items), samples=sum(m["Cadence"]["Samples"] for m in measurements),
                    worstP95=max(m["Cadence"]["P95Ms"] for m in measurements),
                    maxAllocated=max(m["Allocated"] for m in measurements),
                    maxPrivate=max(m["Private"] for m in measurements))

    for sample in MODES:
        for alt in ("vulkan", "opengl"):
            for phase in SEGMENTS[:2]:
                for key in ("dx11", alt):
                    selected = [r for r in rows if r["sample"] == sample and r["comparison"] == alt and
                                r["phase"] == phase and r["key"] == key]
                    label = dict(sample=sample, phase=phase, comparison=alt, key=key)
                    traced = [r["trace"] for r in selected if r["profile"]]
                    require(len(selected) == groups * 8 and len(traced) == groups * 4, "incomplete measurement")
                    budget = v13["thresholds"](traced)
                    results.append(dict(**label, **budget, plain=summary([r for r in selected if not r["profile"]]),
                                        profile=summary([r for r in selected if r["profile"]])))
                    for group in range(1, groups + 1):
                        off, on = (summary([r for r in selected if r["group"] == group and r["profile"] is flag])
                                   for flag in (False, True))
                        allowance = max(2.0, .1 * off["worstP95"])
                        delta = on["worstP95"] - off["worstP95"]
                        costs.append(dict(**label, group=group, plain=off, profile=on, delta=delta, limit=allowance,
                                          ok=delta <= allowance if min(on["samples"], off["samples"]) >= 30 else None))
    return dict(budgets=results, overhead=costs, validation=validation)


def flatten(row):
    m = row["measurement"]
    c = m["Cadence"]
    trace = row.get("trace", {})
    record = {k: row[k] for k in ("sample", "phase", "key", "comparison", "group", "trial", "mode", "profile", "validation")}
    record.update({k: m[k] for k in ("Pid", "Session", "Ticks", "Frames", "Elapsed", "Allocated", "Private",
                                     "Working", "Handles", "Hits", "Cues", "Drops", "Unavailable")})
    record.update({f"cadence{k}": c[k] for k in ("Samples", "P50Ms", "P95Ms", "P99Ms", "PeakMs", "Over80Ms")})
    location = trace.get("cadenceWindow")
    options = location["candidates"] if location else []
    record["cadenceP95Rank"] = location["rank"] if location else None
    record["cadenceP95Starts"] = " | ".join(str(v["start"]) for v in options)
    record["cadenceP95TransitionMs"] = " | ".join(f"{v['transitionMs']:.4f}" for v in options)
    for k in ("startup", "shutdown", "ownerBytes", "stableOwnerBytes", "capture", "writer", "logicalPeak"):
        record[k] = trace.get(k)
    for k in ("loops", "gameplay", "transitions", "returns"):
        for metric in ("Count", "P50", "P95", "P99", "Max", "Exceeded", "LongestStreak"):
            record[k + metric] = trace.get(k, {}).get(metric)
    for k in ("PrivateBytes", "WorkingSet", "Handles", "Managed", "GcCommitted"):
        record["peak" + k] = trace.get("peaks", {}).get(k)
    for k in ("PaletteBytes", "UiUploadedBytes", "MeshUploadedBytes", "ResourceUploadedBytes",
              "EnvironmentUploadedBytes", "SceneCopiedBytes", "SceneConstantBytes", "PostConstantBytes"):
        record[k] = trace.get("bytes", {}).get(k)
    for i, name in enumerate(("Frame", "Main", "Skin", "Ui")):
        lane = trace["gpu"][i] if trace else {}
        for k in ("Expected", "Valid", "Pending", "Invalid", "Disjoint", "Unknown", "Skipped", "Failed"):
            record["gpu" + name + k] = lane.get(k)
        for k in ("P50", "P95", "P99", "Max"):
            record["gpu" + name + k] = trace["lanes"][i]["times"][k] if trace else None
    return record


def write_metrics(output, results, rows):
    # Use only the values just verified by Review. Leave user paths, command
    # lines, raw headers and project / session identifiers in the local logs.
    report = results["performance"]
    batch = results["batch"]
    data = dict(deployment=batch["deployment"], source=sha(output / "summary.json"),
                configuration=batch["configuration"], runtime=batch["runtime"], groups=results["groups"],
                budgets=report["budgets"], overhead=report["overhead"], runs=[], longRuns={})
    columns = ("sample", "phase", "key", "comparison", "group", "trial", "profile", "validation",
               "cadenceSamples", "cadenceP95Ms", "cadenceP95Starts", "cadenceP95TransitionMs",
               "gameplayCount", "gameplayP50",
               "gameplayP95", "gameplayP99", "gameplayExceeded", "gameplayLongestStreak", "gpuFrameValid",
               "gpuFrameExpected", "gpuFrameP95", "Allocated")
    for row in rows:
        flat = flatten(row)
        data["runs"].append({k: flat[k] for k in columns})
    if results["scope"] == "full":
        for sample, group in results["cases"].items():
            data["longRuns"][sample] = {
                key: {k: item["endurance"][k] for k in
                      ("seconds", "frames", "segmentTicks", "reads", "fps", "cpuSeconds", "peak", "logicalPeak", "series")}
                for key, item in group.items()
            }
    template = Path(__file__).with_name("M14Metrics.html").read_text(encoding="utf-8")
    require(template.count("@@M14_METRICS@@") == 1, "metrics data slot")
    payload = json.dumps(data, separators=(",", ":"), allow_nan=False).replace("<", "\\u003c")
    with (output / "metrics.html").open("x", encoding="utf-8", newline="\n") as stream:
        stream.write(template.replace("@@M14_METRICS@@", payload))


def write_json(path, value):
    with path.open("x", encoding="utf-8") as stream:
        json.dump(value, stream, ensure_ascii=False, indent=2, allow_nan=False)
        stream.write("\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("batch", type=Path)
    parser.add_argument("deployment", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--groups", type=int, choices=[1, 2, 3], default=3)
    parser.add_argument("--scope", choices=["functional", "measurement", "full"], default="full")
    args = parser.parse_args()
    root, base = args.batch.resolve(strict=True), args.deployment.resolve(strict=True)
    batch, policy = check_inputs(root, base)
    if batch["configuration"] != "Release":
        require(args.scope == "functional", "only Release can be measured")
    sessions = set()
    results = functional(root, base, batch, policy, sessions)
    results.update(schema=1, scope=args.scope, batch=batch, manual="not evaluated", sourceDirectory=str(root))
    rows = []
    if args.scope != "functional":
        rows = measure(root, results["cases"], args.groups, sessions)
        results["performance"] = performance(rows, args.groups)
        results["groups"] = args.groups
        print("Separate processes", len(rows), "overhead checks over budget",
              sum(r["ok"] is False for r in results["performance"]["overhead"]))
    if args.scope == "full":
        audit_commands(root, "Endurance", 6, replay=True)
        for sample in MODES:
            for key in APIS:
                item = results["cases"][sample][key]
                item["endurance"] = continuity(child(root, f"{sample}/{key}/endurance"), item["product"], False)
    args.output.mkdir(parents=True, exist_ok=False)
    if rows:
        write_json(args.output / "runs.json", rows)
        with (args.output / "runs.csv").open("x", encoding="utf-8-sig", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=list(flatten(rows[0])))
            writer.writeheader()
            writer.writerows(map(flatten, rows))
    write_json(args.output / "summary.json", results)
    if rows:
        write_metrics(args.output, results, rows)
    print("M14", args.scope, "evidence validated. Check budget exceptions and manual items separately.")


if __name__ == "__main__":
    main()
