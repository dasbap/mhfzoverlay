import json
import unittest
import struct
from analyze_capture import Journal, analyze
from read_network import BASE, SIZE, observe, routed_actor, submessages


class CaptureTests(unittest.TestCase):
    def test_queue_ignores_stale_capacity_and_preserves_actor_roles(self):
        state = bytearray(SIZE)
        payload = bytes.fromhex("08001402aabbccdd")
        pointer = 0x10000000 + 0xE3CF3D0
        offset = pointer - 0x10000000 - BASE
        packet = struct.pack("<I4B", 16, 2, 0, 19, 0) + payload
        state[offset:offset + len(packet)] = packet
        struct.pack_into("<III", state, 0xE3CC2AC - BASE, 0, 0x8000, pointer)
        self.assertEqual(list(observe(state, 0x10000000)), [])
        struct.pack_into("<I", state, 0xE3CC2AC - BASE, len(packet))
        observed = list(observe(state, 0x10000000))
        self.assertEqual(observed[0][1], 0)  # transport sender
        self.assertEqual(routed_actor(observed[0][3][3]), 1)  # player state
        self.assertIsNone(routed_actor(8))  # monster sync has no routed hit author

    def test_truncated_message_is_never_decoded(self):
        self.assertEqual(list(submessages(bytes.fromhex("1000010200000000"))), [])

    def test_unreadable_region_requires_new_full_snapshot(self):
        journal = Journal()
        full = dict(Type="delta", Region="players", Full=True, Length=4, Changes={"0": "01020304"})
        journal.apply(full)
        journal.apply(dict(Type="unreadable", Region="players"))
        journal.apply(dict(full, Full=False, Changes={"0": "05"}))
        self.assertNotIn("players", journal.regions)
        journal.apply(full)
        self.assertEqual(journal.regions["players"], bytes.fromhex("01020304"))

    def test_reject_out_of_bounds_or_incomplete_snapshots(self):
        for changes in ({"3": "0102"}, {"0": "01"}, {"-1": "01"}):
            with self.subTest(changes=changes), self.assertRaises(ValueError):
                Journal().apply(dict(Type="delta", Region="test", Full=True, Length=4, Changes=changes))

    def test_death_mapping_floor_and_failed_reads_do_not_create_damage(self):
        def frame(tick, hp, local=1, floor=1):
            return dict(Type="frame", Tick=tick, Utc=str(tick), Started=tick * 10,
                        Finished=tick * 10 + 1, Quest=23527, QuestAfter=23527,
                        LocalActor=local, Floor=floor, Monsters=[dict(Slot=0, Monster=126,
                            Sample=None if hp is None else dict(Entity=1234, Health=hp, Actor=0, Counters=[0]*4))])
        rows = [frame(0, 100), frame(1, 90), frame(2, 80, local=0),
                frame(3, None, local=0), frame(4, 50, local=0), frame(5, 40, local=0, floor=2)]
        events = []
        report = analyze([json.dumps(row) for row in rows] + ['{"Type":'], events.append)
        self.assertEqual(report["ObservedLossTHP"], 10)
        self.assertEqual(report["MalformedLines"], 1)
        self.assertEqual(len(events), 1)
        self.assertTrue(events[0]["Attribution"].startswith("Unassigned"))


if __name__ == "__main__":
    unittest.main()
