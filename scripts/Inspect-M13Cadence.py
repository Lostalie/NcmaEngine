"""Read M13 checkpoint timing and locate callback p95 with a matching review. Read-only, Python 3.10+."""
import argparse
import json
import math
from pathlib import Path
import runpy
import struct

evidence = runpy.run_path(str(Path(__file__).with_name("Inspect-M13Evidence.py")))
require = evidence["require"]
# GetElapsedTime stores whole 100 ns ticks before the upper 0.1 ms histogram bin.
EPS_MS = 0.000101
PHASES = set("Control Platform Intents Agent BeginPresentation Input Simulation Presentation Recovery Pacing".split())


def unsigned(value):
    return type(value) is int and 0 <= value < 2**63


def window(frame):
    """Earliest and latest possible ObserveCadence stamp, in original Stopwatch ticks."""
    loop = frame["Loop"]
    start, end = loop["StartedTimestamp"], loop["EndedTimestamp"]
    parts, transition = loop["Phases"], frame["TransitionTicks"]
    require(unsigned(start) and unsigned(end) and set(parts) == PHASES and all(map(unsigned, parts.values()))
            and sum(parts.values()) == end - start and unsigned(transition) and frame["Readback"] is False
            and unsigned(loop["Outcome"]) and loop["Outcome"] == 0
            and not any(parts[k] for k in ("Intents", "Agent", "BeginPresentation", "Recovery")),
            "expected complete, timed Player loops without readback or recovery")

    # PlayerRunner starts in Control and returns to Control after Presentation.
    # The counter combines BOTH spans. Removing all Control is a lower bound.
    earliest = end - parts["Control"]
    present, admitted = loop.get("PresentReturnTimestamp"), loop.get("PacingAdmissionTimestamp")
    if present is not None:
        require(unsigned(present) and start <= present <= end, "invalid Present return")
        earliest = max(earliest, present)
    if admitted is not None:
        require(unsigned(admitted) and start <= admitted <= end, "invalid pacing admission")
        earliest = max(earliest, admitted + sum(parts[k] for k in ("Platform", "Input", "Simulation", "Presentation")))
    # ObserveFrame runs before recorder.Transition. Missing transition evidence
    # deliberately leaves a wider window (up to End), never a guessed instant.
    latest = end - transition
    require(earliest <= latest, "callback cannot fit between presentation and transition")
    return earliest, latest


def windows(frames, frequency):
    # M13 replays end in one stop without ObserveFrame. The first callback starts the clock.
    require(unsigned(frequency) and frequency and len(frames) >= 3
            and unsigned(frames[-1]["Loop"]["Outcome"]) and frames[-1]["Loop"]["Outcome"] == 1
            and frames[-1]["Loop"].get("PresentReturnTimestamp") is None and "Progress" not in frames[-1]
            and all(unsigned(f["Loop"]["Sequence"]) and f["Loop"]["Sequence"] == i
                    for i, f in enumerate(frames, 1)), "incomplete callback sequence")
    bounds = [window(f) for f in frames[:-1]]
    require(all(x["Loop"]["EndedTimestamp"] <= y["Loop"]["StartedTimestamp"]
                for x, y in zip(frames, frames[1:])), "overlapping Player loops")
    return bounds


def locate(frames, bounds, frequency, cadence):
    """Conservative p95 candidates. No assumption about the order of overlapping intervals."""
    n = len(bounds) - 1
    require(unsigned(cadence["Samples"]) and n == cadence["Samples"], "incomplete callback count")
    require(all(type(cadence[k]) in (int, float) and math.isfinite(cadence[k]) and cadence[k] >= 0
                for k in ("P95Ms", "PeakMs", "DurationMs")), "invalid cadence values")
    p95 = cadence["P95Ms"]
    # GameLaunch returns peak instead of the order statistic in the overflow bin.
    require(p95 <= 999.9 and p95 == round(p95, 1), "p95 is not a regular 0.1 ms bucket")
    scale = 1000 / frequency
    intervals = [((c - b) * scale, (d - a) * scale) for (a, b), (c, d) in zip(bounds, bounds[1:])]
    lows, highs = zip(*intervals)
    first, last = bounds[0], bounds[-1]
    require((last[0] - first[1]) * scale - n * EPS_MS <= cadence["DurationMs"]
            <= (last[1] - first[0]) * scale + n * EPS_MS
            and max(lows) - EPS_MS <= cadence["PeakMs"] <= max(highs) + EPS_MS
            and unsigned(cadence["Over80Ms"])
            and sum(t > 80 + EPS_MS for t in lows) <= cadence["Over80Ms"] <= sum(t > 80 - EPS_MS for t in highs),
            "cadence duration, peak or hitch count does not match trace")

    # If every actual value lies in [lo_i, hi_i], the kth order statistic
    # is bounded by the kth elements of the two independently sorted lists.
    rank = (95 * n + 99) // 100
    lo = max(sorted(lows)[rank - 1], p95 - 0.1 - EPS_MS)
    hi = min(sorted(highs)[rank - 1], p95 + EPS_MS)
    require(lo <= hi, "cadence p95 does not match trace")
    candidates = []
    for i, (low, high) in enumerate(intervals):
        if low > hi or high < lo:
            continue
        opening, closing = frames[i:i+2]
        flags = [key for key in ("Paused", "Unfocused", "NoSurface") if opening[key] or closing[key]]
        # State is captured AFTER AdvanceLevel. The closing loop's own switch
        # is outside this interval, while the opening loop's switch is inside it.
        if opening["State"]["Title"]:
            flags.append("Title")
        if opening["TransitionTicks"]:
            flags.append("Transition")
        candidates.append(dict(start=i + 1, end=i + 2, lowerMs=low, upperMs=high, context=flags,
                               transitionMs=opening["TransitionTicks"] * scale,
                               guaranteedBucket=low > p95 - 0.1 + EPS_MS and high < p95 - EPS_MS))
    require(candidates, "no possible interval in reported bucket")
    return dict(samples=n, rank=rank, p95Ms=p95, candidates=candidates)


def progress_spans(frames, frequency):
    """Partition only adjacent Present returns. Progress times overlap the loop, never add them to it."""
    rows = []
    scale = 1000 / frequency
    for i, frame in enumerate(frames):
        if "Progress" not in frame:
            continue
        loop, write = frame["Loop"], frame["Progress"]
        require(all(unsigned(write[k]) for k in ("Saved", "Attempts", "Total", "Flush", "Publish", "EncodedBytes"))
                and write["Attempts"] > 0 and write["Saved"] <= write["Attempts"]
                and write["Flush"] + write["Publish"] <= write["Total"] <= loop["EndedTimestamp"] - loop["StartedTimestamp"],
                "invalid progress timing")
        span = None
        if i + 1 < len(frames):
            following = frames[i + 1]["Loop"]
            a, b = loop.get("PresentReturnTimestamp"), following.get("PresentReturnTimestamp")
            if a is not None and b is not None:
                end, start = loop["EndedTimestamp"], following["StartedTimestamp"]
                require(a <= end <= start <= b and following["PresentReturnIntervalTicks"] == b - a,
                        "inconsistent adjacent Present returns")
                span = dict(tailMs=(end - a) * scale, gapMs=(start - end) * scale,
                            nextMs=(b - start) * scale, intervalMs=(b - a) * scale)
        rows.append(dict(loop=i + 1, saved=write["Saved"], attempts=write["Attempts"], bytes=write["EncodedBytes"],
                         progressMs=write["Total"] * scale, flushMs=write["Flush"] * scale,
                         publishMs=write["Publish"] * scale, adjacent=span))
    return rows


def catalog(review):
    require(review.get("schema") == 1, "expected M13 review schema 1")
    index = {}
    for group in review["runs"]:
        if group["type"] != "profile":
            continue
        for row in group["runs"]:
            if row["enabled"]:
                digest = row["digest"]
                require(digest not in index, "ambiguous trace digest in review")
                index[digest] = group, row
    return index


def inspect(path, index=None):
    require(path.is_file() and 56 <= path.stat().st_size <= 128 * 1024**2, "trace budget")
    digest = evidence["sha"](path)
    if index is not None:
        require(digest in index, "no matching recorded trace in this review")
    header, frames, tail = evidence["stream"](path)
    require(unsigned(header["Version"]) and header["Version"] == 1 and header["ReplayHash"] == tail["InputDigest"]
            and all(unsigned(tail[k]) and tail[k] == 0 for k in ("ExitCode", "BudgetDrops", "QueueDrops"))
            and tail["ShutdownClean"] is True and tail["Written"] == tail["Produced"] == len(frames)
            and evidence["sha"](path) == digest, "trace changed or recording is incomplete")
    frequency = header["Frequency"]
    bounds = windows(frames, frequency)
    result = dict(digest=digest, route=header["Route"], writes=progress_spans(frames, frequency))
    if index is None:
        return result
    group, row = index[digest]
    require(header["Run"] == row["run"]
            and header["Route"] == group["scene"] + "/" + row["phase"]
            and header["Product"] == group["product"] and header["SourceHash"] == group["source"]
            and header["Plan"] == group["plan"] and header["ReusesBuffer"] == row["reuse"]
            and header["ReplayHash"] == row["input"] and tail["Result"] == row["output"]
            and tail["Frames"] == row["frames"], "trace and review disagree")
    return dict(**result, scene=group["scene"], mode=group["mode"], phase=row["phase"], folder=row["folder"],
                **locate(frames, bounds, frequency, row["cadence"]))


def display(result):
    yield f"{result['route']}  {result['digest'][:12]}  progress records {len(result['writes'])}"
    for row in result["writes"][:12]:
        span = row["adjacent"]
        timing = (f"{span['tailMs']:.4f} + {span['gapMs']:.4f} + {span['nextMs']:.4f} = {span['intervalMs']:.4f} ms"
                  if span else "no adjacent Present returns")
        yield (f"  #{row['loop']}  saved {row['saved']}/{row['attempts']}  {row['bytes']} B  "
               f"progress {row['progressMs']:.4f} ms (flush {row['flushMs']:.4f}, publish {row['publishMs']:.4f})")
        yield f"    Present tail + gap + next  {timing}"
    if len(result["writes"]) > 12:
        yield "  More writes are available with --json."
    if "candidates" not in result:
        return
    choices = result["candidates"]
    yield (f"{result['scene']} {result['mode']} {result['folder']}/{result['phase']}  "
           f"p95 {result['p95Ms']:.1f} ms  rank {result['rank']}/{result['samples']}  candidates {len(choices)}")
    for item in sorted(choices, key=lambda x: not x["guaranteedBucket"])[:12]:
        mark = "same bin" if item["guaranteedBucket"] else "possible"
        yield (f"  #{item['start']} -> #{item['end']}  {item['lowerMs']:.4f}..{item['upperMs']:.4f} ms  "
               f"{mark}  transition {item['transitionMs']:.4f} ms  {' '.join(item['context'])}")
    if len(choices) > 12:
        yield "  More candidates are available with --json."


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--review", type=Path, help="also locate callback p95 using the matching M13-review.json")
    cli.add_argument("traces", type=Path, nargs="+", help="one or more recorded M13 replay .nctrace files")
    cli.add_argument("--json", action="store_true", help="emit all possible intervals as JSON")
    args = cli.parse_args()
    try:
        index = catalog(evidence["load"](args.review)) if args.review else None
        results = [inspect(path, index) for path in args.traces]
    except (OSError, ValueError, KeyError, TypeError, IndexError, AttributeError, ArithmeticError, struct.error) as error:
        cli.error(str(error))
    if args.json:
        print(json.dumps(results, allow_nan=False))
    else:
        for result in results:
            print(*display(result), sep="\n")


if __name__ == "__main__":
    main()
