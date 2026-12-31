"""Acceptance examples for the proposed coordinator. No real transports."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def decision(state, request):
    if not state.get("online") or not state.get("owner"):
        return "unavailable"
    if not state.get("target") or not state.get("input"):
        return "unknown_target"
    for key in ("device", "session", "owner", "target", "geometry", "input"):
        if request.get(key) != state[key]:
            return "stale_or_foreign"
    if request["now"] >= state["expires"]:
        return "expired"
    if request["action"] not in state["capabilities"]:
        return "unsupported"
    if state.get("pending"):
        return "verify_first"
    return "eligible"


class Contract(unittest.TestCase):
    def setUp(self):
        self.s = json.loads((ROOT / "contracts/session.json").read_text(encoding="utf8"))
        self.r = self.s.pop("request")

    def test_hybrid(self):
        self.assertNotEqual(self.s["video"], self.s["input"])
        self.assertEqual(decision(self.s, self.r), "eligible")

    def test_rotation_or_reconnection(self):
        for k, value in (("geometry", 5), ("session", "new"), ("input", "usb")):
            with self.subTest(k=k):
                self.assertEqual(decision(dict(self.s, **{k: value}), self.r), "stale_or_foreign")

    def test_competing_controller_or_target(self):
        for k in ("owner", "device", "target"):
            with self.subTest(k=k):
                self.assertEqual(decision(self.s, dict(self.r, **{k: "other"})), "stale_or_foreign")

    def test_disconnect_and_revoke(self):
        for change in ({"online": False}, {"online": None}, {"owner": None}):
            self.assertEqual(decision(self.s | change, self.r), "unavailable")

    def test_target_unknown(self):
        self.assertEqual(decision(dict(self.s, target=None), self.r), "unknown_target")

    def test_expiry_inclusive(self):
        self.assertEqual(decision(self.s, dict(self.r, now=30)), "expired")

    def test_no_clipboard_read(self):
        self.assertEqual(decision(self.s, dict(self.r, action="clipboard.read")), "unsupported")

    def test_paste_not_retried(self):
        self.assertEqual(decision(dict(self.s, pending=True), dict(self.r, action="paste")), "verify_first")
