"""Stream a local combat capture. Observed HP changes are NOT individual hits.

Usage: python tools/RainDamageProbe/analyze_capture.py CAPTURE [--events FILE]
Accepts an actively written file; ignores its unfinished final JSON line.
"""
import argparse
import collections
import json
import math
import struct
import sys


class Journal:
    def __init__(self):
        self.regions = {}

    def apply(self, row):
        name = row["Region"]
        if row["Type"] == "unreadable":
            self.regions.pop(name, None)
            return
        length = row["Length"]
        if not isinstance(length, int) or not 0 < length <= 0x100000:
            raise ValueError("Invalid region length")
        state = bytearray(length) if row["Full"] else self.regions.get(name)
        # An incremental delta cannot repair a missing initial snapshot.
        if state is None or len(state) != length:
            self.regions.pop(name, None)
            return
        updates = []
        coverage = bytearray(length) if row["Full"] else None
        for address, text in row["Changes"].items():
            offset, data = int(address, 16), bytes.fromhex(text)
            if offset < 0 or offset + len(data) > length:
                raise ValueError("Delta outside region")
            updates.append((offset, data))
            if coverage is not None:
                coverage[offset:offset + len(data)] = b"\1" * len(data)
        if coverage is not None and not all(coverage):
            raise ValueError("Incomplete full snapshot")
        for offset, data in updates:
            state[offset:offset + len(data)] = data
        self.regions[name] = state


def actor_states(data):
    if data is None or len(data) not in (4 * 0x1050, 8 * 0x1050):
        return []
    actors = []
    for native in range(len(data) // 0x1050):
        base = native * 0x1050
        actors.append({
            "NativeActor": native,
            "Header": data[base:base + 0x20].hex(),
            "Name": data[base + 0xB7C:base + 0xB9C].split(b"\0")[0].decode("utf-8", "replace"),
            "Defense": struct.unpack_from("<H", data, base + 0x7A8)[0],
            # Raw values only: remote resistance accuracy is not validated.
            "RawResistances": [x if math.isfinite(x) else None
                               for x in struct.unpack_from("<5f", data, base + 0xC10)],
            "Animation": list(data[base + 0x14:base + 0x16]),
            "Zone": struct.unpack_from("<H", data, base + 0x7F8)[0],
        })
    return actors


def descriptor_state(data):
    if data is None or len(data) < 0xB0:
        return None
    kind = struct.unpack_from("<H", data, 4)[0]
    flags = struct.unpack_from("<H", data, 0x96)[0]
    return {"Kind": kind, "Flags96": flags,
            "OwnerPointer": struct.unpack_from("<I", data, 0xAC)[0],
            "Flags15C": struct.unpack_from("<I", data, 0x15C)[0] if len(data) >= 0x160 else None,
            # 108AF6D0..108AF6F7 uses this only when kind=9, bit15 set,
            # and the attacker argument is null. Not independently proven here.
            "AlternateActorCandidate": flags & 3 if kind == 9 and flags & 0x8000 else None}


def analyze(lines, emit=lambda event: None):
    journal = Journal()
    previous = {}
    transitions = []
    gaps = []
    frames = malformed = drops = loss_total = 0
    source_counts = collections.Counter()
    first = last = None
    last_tick = last_end = None
    last_quest = None
    session_states = []
    last_session = None
    for line in lines:
        try:
            row = json.loads(line)
        except json.JSONDecodeError:
            malformed += 1
            journal.regions.clear()
            previous.clear()
            continue
        kind = row.get("Type")
        if kind in ("delta", "unreadable"):
            journal.apply(row)
            continue
        if kind != "frame":
            continue
        frames += 1
        first = first or row["Utc"]
        last = row["Utc"]
        if last_tick is not None and (row["Tick"] != last_tick + 1
                or (last_end is not None and row["Started"] < last_end)):
            gaps.append(row["Tick"])
            previous.clear()
        last_tick, last_end = row["Tick"], row["Finished"]
        context = journal.regions.get("context")
        session = (row["LocalActor"], context[0x588] if context is not None and len(context) > 0x588 else None)
        if session != last_session:
            session_states.append({"Utc": last, "LocalActor": session[0], "SessionHostCandidate": session[1]})
            last_session = session
        quest = (row["Quest"], row["Floor"], row["LocalActor"])
        if quest != last_quest:
            transitions.append({"Utc": last, "Quest": quest[0], "Floor": quest[1], "LocalActor": quest[2]})
            previous.clear()
            last_quest = quest
        if row["Quest"] != row["QuestAfter"]:
            previous.clear()
            continue
        current = {}
        for monster in row["Monsters"]:
            sample = monster["Sample"]
            if sample is None:
                continue
            key = (monster["Slot"], monster["Monster"], sample["Entity"])
            hp = sample["Health"]
            current[key] = hp
            if key not in previous or previous[key] <= hp:
                continue
            loss = previous[key] - hp
            drops += 1
            loss_total += loss
            source_counts[str(sample["Actor"])] += 1
            emit({"Utc": last, "Tick": row["Tick"], "Slot": key[0], "Monster": key[1],
                  "Before": previous[key], "Health": hp, "ObservedLossTHP": loss,
                  "DescriptorActorCandidate": sample["Actor"], "Counters": sample["Counters"],
                  "Descriptor": descriptor_state(journal.regions.get(f"descriptor-{key[0]}")),
                  "Players": actor_states(journal.regions.get("players")),
                  "Attribution": "Unassigned: diagnostic candidate only; may contain multiple hits"})
        previous = current
    return {"Frames": frames, "First": first, "Last": last, "MalformedLines": malformed,
            "DiscontinuousTicks": gaps, "Transitions": transitions,
            "SessionStates": session_states,
            "ObservedHealthDrops": drops, "ObservedLossTHP": loss_total,
            "DescriptorCandidateCounts": dict(source_counts),
            "LastPlayers": actor_states(journal.regions.get("players")),
            "Limit": "Non-atomic polling; HP losses are not hit counts or proven player damage"}


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture")
    parser.add_argument("--events")
    args = parser.parse_args()
    with open(args.capture, encoding="utf-8") as source:
        if args.events:
            with open(args.events, "x", encoding="utf-8") as output:
                result = analyze(source, lambda event: output.write(json.dumps(event, allow_nan=False) + "\n"))
        else:
            result = analyze(source)
    print(json.dumps(result, ensure_ascii=False, indent=2))
