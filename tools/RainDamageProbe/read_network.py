"""Inspect observed messages, never attribute damage from the transport sender.

Uses queue *used lengths*, not stale bytes remaining in their capacity.
The legacy .tools/analyze-network-queues.py scanned entire capacities.
Polling can miss messages, see torn buffers, or observe the same packet twice.
"""
import argparse
import collections
import json
import struct
from analyze_capture import Journal

BASE = 0xE3CBEA8
SIZE = 0xB600
QUEUES = (0xE3CC2AC, 0xE3CF3C0, 0xE3CE398)


def routed_actor(category):
    # 114E1730 dispatch table -> 10900F20(actor 0..7).
    if 1 <= category <= 4:
        return category - 1
    if 11 <= category <= 14:
        return category - 7
    return None


def submessages(data):
    at = 0
    while at + 8 <= len(data):
        length = data[at]  # 114E29E5: movzx edi,cl (one-byte size).
        if length < 8 or at + length > len(data):
            return
        message = data[at:at + length]
        if 1 <= message[3] <= 14:
            yield message
        at += length


def observe(state, engine):
    if len(state) != SIZE:
        return
    for control in QUEUES:
        used, capacity, pointer = struct.unpack_from("<III", state, control - BASE)
        offset = pointer - engine - BASE
        if used > capacity or offset < 0 or offset + used > len(state):
            continue
        at = offset
        end = offset + used
        while at + 8 <= end:
            length = struct.unpack_from("<I", state, at)[0]
            if length < 8 or at + length > end:
                break
            packet = state[at:at + length]
            flags, sender, sequence = packet[4:7]
            start = 12 if flags & 0xF0 else 8
            if sender < 8 and (flags & 15) <= 2:
                for message in submessages(packet[start:]):
                    yield (hex(control), sender, sequence, bytes(message))
            at += length
    # The dispatcher copies just one submessage here; sender is not preserved.
    offset = 0xE3CE3B0 - BASE
    length = state[offset]
    if 8 <= length <= 255:
        for message in submessages(state[offset:offset + length]):
            yield ("dispatcher-scratch", None, None, bytes(message))


def decode(lines, emit, legacy_engine=None):
    journal = Journal()
    engine = legacy_engine
    previous = set()
    counts = collections.Counter()
    for number, line in enumerate(lines):
        try:
            row = json.loads(line)
        except json.JSONDecodeError:
            journal.regions.clear()
            previous.clear()
            continue
        if "Type" not in row and "Changes" in row:
            if legacy_engine is None:
                raise ValueError("Legacy capture requires --legacy-engine (explicit engine base)")
            row = dict(row, Type="delta", Region="network", Full=number == 0, Length=SIZE, Tick=number)
        if row.get("Type") == "capture-start":
            engine = row["Engine"]
        if row.get("Type") not in ("delta", "unreadable") or row["Region"] != "network":
            continue
        journal.apply(row)
        state = journal.regions.get("network")
        if state is None:
            previous.clear()
            continue
        if engine is None:
            raise ValueError("Missing engine base from capture-start")
        current = set(observe(state, engine))
        for region, sender, seq, data in sorted(current - previous, key=lambda x: (x[0], x[3])):
            category, subtype = data[3], data[2]
            counts[(region, category, subtype)] += 1
            emit(dict(Utc=row["Utc"], Tick=row["Tick"], Region=region,
                      TransportSender=sender, Sequence=seq, Category=category, Subtype=subtype,
                      RoutedActor=routed_actor(category), Data=data.hex(),
                      Meaning="Observed message; routed player state and transport sender are not hit attribution"))
        previous = current
    return [dict(Region=k[0], Category=k[1], Subtype=k[2], Observations=v)
            for k, v in counts.most_common()]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture")
    parser.add_argument("output")
    parser.add_argument("--legacy-engine", type=lambda value: int(value, 0))
    args = parser.parse_args()
    with open(args.capture, encoding="utf-8") as source, open(args.output, "x", encoding="utf-8") as output:
        result = decode(source, lambda row: output.write(json.dumps(row) + "\n"), args.legacy_engine)
    print(json.dumps(result, indent=2))
