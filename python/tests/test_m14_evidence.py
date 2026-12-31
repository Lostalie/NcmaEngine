"""Local regression for the M14 reporting gates. Uses no game, driver or graphics SDK."""
import json
from pathlib import Path
import runpy
from tempfile import TemporaryDirectory
import unittest


audit = runpy.run_path(str(Path(__file__).resolve().parents[2] / "scripts/Inspect-M14Evidence.py"))


def device():
    return dict(Requested="Vulkan", Actual="Vulkan", Compiled="Vulkan", Generation=2, Required=3, Features=7,
                Adapter="adapter", Driver="driver", ApiVersion="1.2", Validation=True, SyncValidation=True,
                FailedStage=None, FirstFault=None, Recoveries=0,
                Frames=dict(Submitted=40, Presented=40, Abandoned=0, Pending=False))


class EvidenceTests(unittest.TestCase):
    def test_requested_backend_capabilities_and_frame_balance(self):
        point = device()
        self.assertEqual(audit["graphics"](point, "Vulkan", True)["Presented"], 40)
        for key, bad in (("Requested", "OpenGL"), ("Actual", "Direct3D11"), ("Compiled", "Direct3D11"),
                         ("Generation", -1), ("Required", 0), ("Features", 5), ("Driver", None),
                         ("Validation", False), ("SyncValidation", False), ("FailedStage", "loader"),
                         ("Recoveries", 1), ("FirstFault", {})):
            with self.subTest(key=key), self.assertRaises(ValueError):
                audit["graphics"]({**point, key: bad}, "Vulkan", True)
        for key, bad in (("Submitted", 41), ("Presented", 0), ("Pending", True),
                         ("Abandoned", 1), ("Abandoned", False)):
            with self.subTest(key=key, bad=bad), self.assertRaises(ValueError):
                audit["graphics"](dict(point, Frames={**point["Frames"], key: bad}), "Vulkan", True)

    def test_recovery_retires_one_frame_from_prior_device(self):
        fault = dict(Backend=2, Generation=1, Operation=11, Frame=5, Result=10, NativeDomain="VkResult")
        point = dict(device(), Recoveries=1, FirstFault=fault)
        point["Frames"].update(Submitted=41, Abandoned=1)
        self.assertEqual(audit["graphics"](point, "Vulkan", True, True)["Abandoned"], 1)
        for key, bad in (("Generation", 2), ("Operation", 0), ("Frame", 0), ("Frame", 42),
                         ("Backend", 3), ("NativeDomain", "HRESULT"), ("Result", 0)):
            with self.subTest(key=key, bad=bad), self.assertRaises(ValueError):
                audit["graphics"](dict(point, FirstFault={**fault, key: bad}), "Vulkan", True, True)

    def test_measurement_log_cannot_hide_failure_or_reuse_a_process_segment(self):
        with TemporaryDirectory() as temporary:
            root = Path(temporary).resolve()
            folder = root / "logs/Measure-a"
            folder.mkdir(parents=True)
            for name in ("retry", "continue"):
                (folder / (name + ".log")).touch()
            row = dict(name="retry", seconds=1, code=0)
            path = folder / "commands.jsonl"
            for other, valid in [(dict(row, name="continue"), True), (row, False),
                                 (dict(row, name="continue", code=3), False),
                                 (dict(row, name="continue", seconds=0), False)]:
                path.write_text(json.dumps(row) + "\n" + json.dumps(other), encoding="utf8")
                if valid:
                    records = audit["audit_commands"](root, "Measure", 2)
                    self.assertEqual([name for _, name in records], ["retry", "continue"])
                else:
                    with self.subTest(other=other), self.assertRaises(ValueError):
                        audit["audit_commands"](root, "Measure", 2)

    def test_long_run_binds_duration_arguments_and_folder_to_the_command(self):
        with TemporaryDirectory() as temporary:
            root = Path(temporary).resolve()
            folder = root / "logs/Endurance-a"
            folder.mkdir(parents=True)
            host = root / "hosts/Ncma.Editor.Services.Tests/Release/net8.0/Ncma.Editor.Services.Tests.dll"
            host.parent.mkdir(parents=True)
            host.touch()
            game = root / "Guard/opengl"
            game.mkdir(parents=True)
            row = dict(name="Guard-opengl-endurance", seconds=3602, code=0, tool="dotnet.exe",
                       arguments=[str(host), "--m14-replay", str(game), "endurance"])
            (folder / (row["name"] + ".log")).touch()
            path = folder / "commands.jsonl"
            path.write_text(json.dumps(row), encoding="utf8")
            self.assertEqual(len(audit["audit_commands"](root, "Endurance", 1, replay=True)), 1)
            for bad in (dict(row, seconds=3599), dict(row, tool="wrong.exe"),
                        dict(row, arguments=[str(host), "--m14-replay", str(root), "endurance"]),
                        dict(row, arguments=[str(host), "--m14-replay", str(game), "transition"])):
                path.write_text(json.dumps(bad), encoding="utf8")
                with self.subTest(bad=bad), self.assertRaises(ValueError):
                    audit["audit_commands"](root, "Endurance", 1, replay=True)

    def test_incomplete_and_slow_intervals_are_not_passes(self):
        point = dict(gpu=[dict(Expected=4, Valid=1)], changed=[2000], startup=10000, shutdown=3000,
                     gameplay=dict(Count=29, P95=40, LongestStreak=3))
        judge = audit["v13"]["thresholds"]
        short = judge([point] * 6)
        for field in ("gpuOk", "gameplayOk", "transitionOk"):
            self.assertIsNone(short[field])
        point["gameplay"]["Count"] = 30
        enough = judge([point] * 10)
        for field in ("gpuOk", "gameplayOk", "transitionOk", "startupOk", "shutdownOk"):
            self.assertIs(enough[field], True)
        point["gameplay"]["LongestStreak"] = 4
        point["gpu"][0]["Valid"] = 0
        missed = judge([point] * 10)
        self.assertIs(missed["gpuOk"], False)
        self.assertIs(missed["gameplayOk"], False)


if __name__ == "__main__":
    unittest.main()
