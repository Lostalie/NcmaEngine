"""Offline regression for v1 title resource checks. No renderer or game is started."""
from copy import deepcopy
from pathlib import Path
import runpy
import unittest


ownership = runpy.run_path(str(Path(__file__).resolve().parents[2] /
                               "scripts/Inspect-M13Evidence.py"))["title_ownership"]


def title():
    asset = dict(Kind="mesh", Asset="lamp", Revision=1, Hash="mesh", Content="content",
                 Bytes=6480, References=1, Created=10, LastAcquired=16)
    domains = [dict(Domain=i, LiveResources=1, LogicalBytes=256) for i in range(8)]
    return dict(Available=True, OmittedAssets=0, CacheGeneration=1, Voices=0, CueBytes=4200,
                Assets=[asset, dict(asset, Asset="road")],
                Ledger=dict(Generation=1, PureUi=False, Failed=False, ActiveFrame=False, Domains=domains))


class SettledTitleTests(unittest.TestCase):
    def test_reactivation_and_ui_capacity(self):
        before = title()
        after = deepcopy(before)
        after["CacheGeneration"] += 1
        after["Assets"][0].update(Created=20, LastAcquired=27)
        after["Assets"].reverse()
        after["Ledger"]["Domains"][5]["LogicalBytes"] *= 2
        after["Ledger"]["Domains"].reverse()
        self.assertEqual(ownership(before), ownership(after))

    def test_incomplete_samples(self):
        for key, value in (("Available", False), ("OmittedAssets", 1), ("Assets", None), ("Ledger", None)):
            with self.subTest(key=key), self.assertRaises(ValueError):
                ownership(dict(title(), **{key: value}))
        for key, value in (("Generation", 0), ("Failed", True), ("ActiveFrame", True), ("Domains", None)):
            point = title()
            point["Ledger"][key] = value
            with self.subTest(key=key), self.assertRaises(ValueError):
                ownership(point)
        for lane in range(8):
            point = title()
            lanes = point["Ledger"]["Domains"]
            lanes.pop(lane)
            with self.subTest(missing=lane), self.assertRaises(ValueError):
                ownership(point)
            lanes.append(lanes[0])
            with self.subTest(duplicate=lane), self.assertRaises(ValueError):
                ownership(point)

    def test_audio_must_settle_at_every_title(self):
        for key, value in (("Voices", 1), ("Voices", False), ("CueBytes", None), ("CueBytes", -1)):
            with self.subTest(key=key, value=value), self.assertRaises(ValueError):
                ownership(dict(title(), **{key: value}))
        self.assertNotEqual(ownership(title()), ownership(dict(title(), CueBytes=8400)))

    def test_missing_or_invalid_counts_are_not_zero(self):
        for value in (None, False, -1, 0.0, 2**63):
            for key in ("Domain", "LiveResources", "LogicalBytes"):
                point = title()
                point["Ledger"]["Domains"][0][key] = value
                with self.subTest(domain=key, value=value), self.assertRaises(ValueError):
                    ownership(point)
            for key in ("Bytes", "References"):
                point = title()
                point["Assets"][0][key] = value
                with self.subTest(asset=key, value=value), self.assertRaises(ValueError):
                    ownership(point)

    def test_unsigned_asset_and_device_ids(self):
        for valid in (2**63, 2**64 - 1):
            point = title()
            point["Ledger"]["Generation"] = valid
            point["Assets"][0]["Revision"] = valid
            self.assertNotEqual(ownership(title()), ownership(point))
        for invalid in (None, True, -1, 1.0, 2**64):
            point = title()
            point["Assets"][0]["Revision"] = invalid
            with self.subTest(revision=invalid), self.assertRaises(ValueError):
                ownership(point)
            point = title()
            point["Ledger"]["Generation"] = invalid
            with self.subTest(generation=invalid), self.assertRaises(ValueError):
                ownership(point)
        point = title()
        point["Assets"][0]["References"] = 2**31
        with self.assertRaises(ValueError):
            ownership(point)

    def test_changed_title(self):
        fixed = ownership(title())
        for key in ("Revision", "Content", "Hash", "References", "Bytes", "Asset", "Kind"):
            point = title()
            point["Assets"][0][key] = 2 if key in ("Revision", "References", "Bytes") else "other"
            with self.subTest(asset=key):
                self.assertNotEqual(fixed, ownership(point))
        point = title()
        point["Assets"].append(point["Assets"][0])
        self.assertNotEqual(fixed, ownership(point))
        for lane in (0, 1, 3):
            for key in ("LiveResources", "LogicalBytes"):
                point = title()
                point["Ledger"]["Domains"][lane][key] += 1
                with self.subTest(domain=lane, field=key):
                    self.assertNotEqual(fixed, ownership(point))
        point = title()
        point["Ledger"]["Generation"] += 1
        self.assertNotEqual(fixed, ownership(point))


if __name__ == "__main__":
    unittest.main()
