#!/usr/bin/env python3
"""Tests for the event map scanner: python3 godot/Tools/event_map_test.py

The fixture is written to a temp folder, not kept as a .cs file under godot/, because
G3MM4.csproj would compile it."""

import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from event_map import same_structure  # noqa: E402
from event_render import pair_status, render  # noqa: E402
from event_scan import scan  # noqa: E402

FIXTURE = '''using System;
using Godot;

public partial class Publisher : Node
{
    public event Action Fired;
    [Signal]
    public delegate void ThingHappenedEventHandler(int value);
    public void Raise() { Fired?.Invoke(); EmitSignal(SignalName.ThingHappened, 1); }
}

public partial class Scroller : Node
{
    public event Action Changed;   // same name as an engine signal
}

public partial class Demo : Node
{
    [Export] public Button A { get; set; }
    [Export] public Button B { get; set; }
    [Export] public Area2D Zone { get; set; }
    [Export] public Publisher Pub { get; set; }
    [Export] public ScrollContainer Scroll { get; set; }
    [Export] public Label Label { get; set; }
    private Action _cached;

    public override void _EnterTree()
    {
        A.Pressed += OnX;
        B.Pressed += OnX;
        A.Toggled += OnT1;
        A.Toggled += OnT2;
        Zone.BodyEntered += OnBody;
        Pub.ThingHappened += OnThing;
        Pub.Fired +=
            OnFired;
        Scroll.GetVScrollBar().Changed += OnScroll;
        Label.Text += token;
        Mystery.Happened += OnMystery;
        Connect(SignalName.Ready, Callable.From(() => OnReady()));
    }

    public override void _ExitTree()
    {
        A.Pressed -= OnX;
        A.Toggled -= OnT1;
        Pub.Fired -= () => OnFired();
        Disconnect(SignalName.Ready, Callable.From(() => OnReady()));
    }
}
'''


class EventMapTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        godot = Path(cls.tmp.name) / "godot"
        (godot / "Game" / "Demo").mkdir(parents=True)
        (godot / "Core").mkdir()
        (godot / "Game" / "Demo" / "Demo.cs").write_text(FIXTURE, encoding="utf-8")
        cls.s = scan(godot, ["Game", "Core"])
        cls.plus = [h for h in cls.s.subs if h.op == "+"]
        cls.minus = [h for h in cls.s.subs if h.op == "-"]

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def sub(self, receiver, member, handler):
        return next(h for h in self.plus if (h.receiver, h.member, h.handler) == (receiver, member, handler))

    def status(self, *key):
        return pair_status(self.sub(*key), self.minus)[0]

    def test_exact_pair_is_ok_and_loose_pair_is_flagged(self):
        self.assertEqual(self.status("A", "Pressed", "OnX"), "ok")
        self.assertEqual(self.status("B", "Pressed", "OnX"), "ok ≈")
        self.assertEqual(self.status("A", "Toggled", "OnT1"), "ok")
        self.assertEqual(self.status("A", "Toggled", "OnT2"), "ok ≈")

    def test_signal_delegate_is_declared_and_raised(self):
        self.assertIn("Publisher", self.s.events["ThingHappened"])
        self.assertEqual(self.sub("Pub", "ThingHappened", "OnThing").owner, "Publisher")
        self.assertIn(("ThingHappened", "Publisher"), {(r.member, r.owner) for r in self.s.raises})

    def test_continuation_line_and_lambda_unsubscribe(self):
        self.assertEqual(self.sub("Pub", "Fired", "OnFired").owner, "Publisher")
        self.assertTrue(any(h.lambda_ and h.member == "Fired" for h in self.minus))

    def test_engine_signal_with_project_namesake_is_not_attributed(self):
        self.assertEqual(self.sub("Scroll.GetVScrollBar()", "Changed", "OnScroll").owner, "?")

    def test_unlisted_members_are_kept_and_text_is_ignored(self):
        self.assertEqual(self.sub("Zone", "BodyEntered", "OnBody").kind, "signal")
        self.assertEqual(self.sub("Mystery", "Happened", "OnMystery").kind, "unknown")
        self.assertFalse(any(h.member == "Text" for h in self.s.subs))

    def test_connect_with_signal_name_and_lambda(self):
        hit = next(h for h in self.plus if h.member == "Ready")
        self.assertTrue(hit.lambda_)
        self.assertTrue(any(h.member == "Ready" and h.lambda_ for h in self.minus))

    def test_render_warns(self):
        text = render(self.s, [], False)
        for label in ("BUG -= lambda", "ok ≈", "sin clasificar", "emisor sin resolver"):
            self.assertIn(label, text)

    def test_check_ignores_line_numbers_only(self):
        self.assertTrue(same_structure("`a/B.cs:10` x", "`a/B.cs:12` x"))
        self.assertFalse(same_structure("`a/B.cs:10` x", "`a/C.cs:10` x"))


if __name__ == "__main__":
    unittest.main()
