"""Diagnostic candidates only; never changes the overlay's attribution.

Usage: python tools/RainDamageProbe/analyze_pending_damage.py CAPTURE
Reads a bounded prefix of a live capture. Per-part source bytes can be stale
or describe only the last of several hits; an exact amount is not proof.
"""
import collections
import datetime
import json
import math
import struct
import sys
from pathlib import Path
from analyze_capture import Journal


def f32(value):
    return struct.unpack('<f', struct.pack('<f', value))[0]


def analyze(path):
    journal = Journal()
    previous = {}
    counts = collections.Counter()
    examples = []
    first = last = None
    end = path.stat().st_size
    with path.open('rb') as source:
        while source.tell() < end:
            line = source.readline()
            if not line:
                break
            try:
                row = json.loads(line)
            except (json.JSONDecodeError, UnicodeDecodeError):
                journal.regions.clear()
                previous.clear()
                continue
            kind = row.get('Type')
            if kind in ('delta', 'unreadable'):
                if row['Region'].startswith(('monster-', 'part-extra-damage-')):
                    journal.apply(row)
                continue
            if kind != 'frame':
                continue
            first = first or row['Utc']
            last = row['Utc']
            now = datetime.datetime.fromisoformat(last.replace('Z', '+00:00')).timestamp()
            for monster in row['Monsters']:
                slot = monster['Slot']
                data = journal.regions.get(f'monster-{slot}')
                sample = monster.get('Sample')
                if data is None or len(data) < 0xD56 or sample is None:
                    previous.pop(slot, None)
                    continue
                parts = struct.unpack_from('<8h', data, 0x854)
                defense = struct.unpack_from('<f', data, 0x89C)[0]
                extra = journal.regions.get(f'part-extra-damage-{slot}')
                extra_zero = (monster.get('ExtraDamageCoherent') is True
                              and extra is not None and len(extra) == 16
                              and not any(struct.unpack('<8h', extra)))
                current = dict(time=now, hp=sample['Health'], parts=parts,
                               source=sample['Actor'], counters=sample['Counters'],
                               owners=data[0xCDE:0xCE6], defense=defense,
                               descriptor=monster['DescriptorPointer'],
                               coherent=monster.get('IceAgeCoherent') is True,
                               periodic=struct.unpack_from('<h', data, 0xD54)[0],
                               extra_zero=extra_zero,
                               identity=(row['Quest'], row['LocalActor'], sample['Entity']))
                old = previous.get(slot)
                previous[slot] = current
                if old is None or old['identity'] != current['identity']:
                    continue
                active = [i for i, raw in enumerate(old['parts']) if raw > 0]
                if not active or any(parts) or not all(raw >= 0 for raw in old['parts']):
                    continue
                counts['ObservedConsumptions'] += 1
                if not math.isfinite(old['defense']) or not 0 < old['defense'] <= 100:
                    continue
                expected = sum(max(1, int(f32(old['parts'][i] * old['defense']))) for i in active)
                loss = old['hp'] - current['hp']
                if loss != expected or loss <= 0:
                    counts['MismatchOrNoHpLoss'] += 1
                    continue
                counts['ExactScaledHpMatch'] += 1
                owners = {old['owners'][i] for i in active}
                actor = old['source']
                if not (actor in range(4) if actor is not None else False):
                    continue
                if not (owners == {actor} and actor == current['source']
                        and old['descriptor'] != 0 and old['descriptor'] == current['descriptor']
                        and old['coherent'] and current['coherent']
                        and old['defense'] == defense and not old['periodic']
                        and not current['periodic'] and 0 <= now - old['time'] <= 0.100):
                    continue
                counts['SameSourceAndDescriptorCandidates'] += 1
                capped = old['counters'][actor] == 32767
                counts['CandidatesAfterActorCap'] += capped
                if old['extra_zero'] and extra_zero:
                    counts['CandidatesWithObservedZeroExtraDamage'] += 1
                    counts['CappedCandidatesWithObservedZeroExtraDamage'] += capped
                if capped and len(examples) < 10:
                    examples.append(dict(Utc=last, Loss=loss, NativeActorCandidate=actor,
                                         ExtraDamageObservedZero=old['extra_zero'] and extra_zero))
    return dict(First=first, Last=last, InputBytes=end, Counts=dict(counts), Examples=examples,
                DiagnosticOnly=True, OverlayAttributionChanged=False,
                Caveat='Exact matches are candidates, not confirmed hits. Mixed hits, stale owners and non-atomic reads remain to exclude.')


if __name__ == '__main__':
    print(json.dumps(analyze(Path(sys.argv[1])), indent=2))
