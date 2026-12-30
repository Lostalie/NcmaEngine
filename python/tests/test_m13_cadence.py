"""Synthetic Player loops with known callback timestamps, independent of the optional DX11 fixtures."""
import hashlib
import json
from pathlib import Path
import random
import runpy
import struct
import tempfile
import unittest


tool = runpy.run_path(str(Path(__file__).resolve().parents[2] / "scripts/Inspect-M13Cadence.py"))
HZ = 10_000_000


def replay(spec):
    """gap, control before presentation, presentation, commit, post-callback work, transition (100 ns)."""
    frames, stamps = [], []
    end = 1_000_000
    previous = None
    for index, (gap, before, draw, commit, work, change) in enumerate(spec, 1):
        start = end + gap
        present = start + before + draw
        stamps.append(present + commit)
        end = stamps[-1] + work + change
        phases = dict.fromkeys(tool["PHASES"], 0)
        phases.update(Control=before + commit + work + change, Presentation=draw)
        loop = dict(Sequence=index, StartedTimestamp=start, EndedTimestamp=end, Outcome=0,
                    PresentReturnTimestamp=present, Phases=phases)
        if previous is not None:
            loop["PresentReturnIntervalTicks"] = present - previous
        previous = present
        frames.append(dict(Loop=loop, Readback=False, Paused=False, Unfocused=False, NoSurface=False,
                           State={"Title": False}, TransitionTicks=change))
    frames.append(dict(Loop=dict(Sequence=len(frames) + 1, StartedTimestamp=end + 1, Outcome=1)))
    actual = [b - a for a, b in zip(stamps, stamps[1:])]
    rank = (len(actual) * 95 + 99) // 100
    buckets = [(t + 999) // 1000 for t in actual]
    summary = dict(Samples=len(actual), P95Ms=sorted(buckets)[rank - 1] / 10, PeakMs=max(actual) / 10000,
                   DurationMs=sum(actual) / 10000, Over80Ms=sum(t > 800000 for t in actual))
    return frames, summary, buckets


def locate(frames, summary):
    return tool["locate"](frames, tool["windows"](frames, HZ), HZ, summary)


def sample():
    return replay([(10, 5, 120000, 20, 40, 0), (10, 10, 160000, 10, 90, 900000),
                   (100, 10, 120200, 20, 30, 0)])[:2]


class CallbackTests(unittest.TestCase):
    def test_transition_belongs_to_opening_loop(self):
        frames, summary = sample()
        frames[2]["State"]["Title"] = True
        result = locate(frames, summary)
        self.assertEqual((result["rank"], result["samples"], result["p95Ms"]), (2, 2, 102.1))
        candidate, = result["candidates"]
        self.assertEqual((candidate["start"], candidate["end"], candidate["transitionMs"]), (2, 3, 90))
        self.assertTrue(candidate["guaranteedBucket"])
        self.assertIn("Transition", candidate["context"])
        self.assertNotIn("Title", candidate["context"])

    def test_preserve_ties_and_paused_context(self):
        frames, summary, _ = replay([(10, 50, 100000, 400, 300, 0)] * 5)
        frames[1].update(Paused=True, NoSurface=True)
        result = locate(frames, summary)
        self.assertEqual([item["start"] for item in result["candidates"]], [1, 2, 3, 4])
        self.assertEqual(result["candidates"][0]["context"], ["Paused", "NoSurface"])
        self.assertFalse(any(item["guaranteedBucket"] for item in result["candidates"]))

    def test_fixed_seed_never_excludes_the_true_p95(self):
        rng = random.Random(13)
        for size in (3, 10, 20, 21, 88, 168, 300):
            for _ in range(8):
                frames, summary, bins = replay([(rng.randrange(1000), rng.randrange(5000), rng.randrange(30000, 300000),
                                                rng.randrange(50000), rng.randrange(30000), rng.choice([0, 0, 1200000]))
                                               for _ in range(size)])
                result = locate(frames, summary)
                possible = {q["start"] for q in result["candidates"]}
                actual = {i for i, b in enumerate(bins, 1) if b / 10 == summary["P95Ms"]}
                self.assertTrue(actual and actual <= possible)
                self.assertTrue(all(q["start"] in actual for q in result["candidates"] if q["guaranteedBucket"]))

    def test_incomplete_or_inconsistent_summary(self):
        frames, summary = sample()
        for field, value in [("Samples", True), ("Samples", 1), ("DurationMs", 1), ("PeakMs", 1),
                             ("Over80Ms", 0), ("P95Ms", 1000), ("P95Ms", 2.6), ("P95Ms", float("nan"))]:
            with self.subTest(field=field, value=value), self.assertRaises(ValueError):
                locate(frames, dict(summary, **{field: value}))

    def test_invalid_loops_and_capture(self):
        for target, key, value in [("frame", "TransitionTicks", 9999999), ("frame", "Readback", True),
                                   ("loop", "Sequence", 0), ("loop", "Outcome", 1),
                                   ("loop", "PresentReturnTimestamp", 0), ("loop", "PacingAdmissionTimestamp", 0),
                                   ("parts", "Control", -1), ("parts", "Input", True), ("terminal", "Outcome", 0)]:
            frames, summary = sample()
            loop = frames[0]["Loop"]
            section = dict(frame=frames[0], loop=loop, parts=loop["Phases"], terminal=frames[-1]["Loop"])
            section[target][key] = value
            with self.subTest(section=target, key=key), self.assertRaises(ValueError):
                locate(frames, summary)

    def test_progress_split_preserves_failed_attempt(self):
        frames, _ = sample()
        frames[1]["Progress"] = dict(Saved=0, Attempts=1, EncodedBytes=101, Total=50000, Flush=30000, Publish=0)
        row, = tool["progress_spans"](frames, HZ)
        self.assertEqual((row["loop"], row["saved"], row["progressMs"], row["flushMs"]), (2, 0, 5, 3))
        span = row["adjacent"]
        self.assertAlmostEqual(span["tailMs"] + span["gapMs"] + span["nextMs"], span["intervalMs"])
        frames[2]["Loop"]["PresentReturnIntervalTicks"] += 1
        with self.assertRaises(ValueError):
            tool["progress_spans"](frames, HZ)
        del frames[2]["Loop"]["PresentReturnTimestamp"]
        self.assertIsNone(tool["progress_spans"](frames, HZ)[0]["adjacent"])
        frames[1]["Progress"]["Publish"] = 30000
        with self.assertRaises(ValueError):
            tool["progress_spans"](frames, HZ)

    def test_digest_review_and_dropped_frames(self):
        frames, summary = sample()
        head = dict(Version=1, Run="run", Frequency=HZ, Route="Guard/continue", Product="p", Plan="plan",
                    SourceHash="src", ReplayHash="input", ReusesBuffer=False)
        tail = dict(Written=len(frames), Produced=len(frames), ExitCode=0, BudgetDrops=0, QueueDrops=0,
                    Frames=3, InputDigest="input", Result="state", ShutdownClean=True)

        def block(item, sign=1):
            data = json.dumps(item).encode()
            return struct.pack("<i", sign * len(data)) + data

        def encode(path):
            raw = b"NCMATR01" + block(head) + b"".join(map(block, frames)) + block(tail, -1)
            sealed = raw + hashlib.sha256(raw).digest()
            path.write_bytes(sealed)
            return hashlib.sha256(sealed).hexdigest().upper()

        with tempfile.TemporaryDirectory() as home:
            path = Path(home) / "test.nctrace"
            row = dict(enabled=True, digest=encode(path), run="run", phase="continue", reuse=False, input="input",
                       output="state", frames=3, folder="abba-0-1", cadence=summary)
            group = dict(type="profile", product="p", scene="Guard", source="src", plan="plan", mode="test", runs=[row])
            review = dict(schema=1, runs=[group])
            index = tool["catalog"](review)
            self.assertEqual(tool["inspect"](path, index)["p95Ms"], summary["P95Ms"])
            self.assertNotIn("p95Ms", tool["inspect"](path))
            with self.assertRaises(ValueError):
                tool["inspect"](path, {})
            with self.assertRaises(ValueError):
                tool["catalog"](dict(review, runs=[group, group]))
            row["input"] = "other"
            with self.assertRaises(ValueError):
                tool["inspect"](path, index)
            tail["QueueDrops"] = 1
            encode(path)
            with self.assertRaises(ValueError):
                tool["inspect"](path)


if __name__ == "__main__":
    unittest.main()
