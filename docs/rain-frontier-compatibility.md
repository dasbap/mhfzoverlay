# Rain Frontier compatibility (0.41.10 test build)

## Findings from the installed clients

Analysis on 2026-10-23 used file reads and query/read-only process handles.
Neither game binary was modified and no code was injected into Rain Frontier.

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| Legacy `mhfo-hd.dll` | 29666816 | CBFCAFB7FAF62E32C8B1FF751A96C6A4A6D1B97D6E2CD14F08C9F4EA0F044E82 |
| Rain `client.exe` | 1137152 | B6E40230BC3914BFA048A31C60CAB4E2CA9D491C5687CD4CAD5FBB2AED8F83C6 |
| Rain `client.dll` | 32520176 | 69B0C000F550D95E7F8D229747BE5D179DFEE17BC8CEAB356E626A27172865F7 |

`client.exe` is PE32/i386 with a 1167360-byte image. `client.dll` has no
MZ/PE header; it is not a byte-identical rename of either legacy DLL. Its disk
encoding and the exact loader/decryption implementation have not been established.

The running client contains a private allocation at `0x10000000`, absent from
`Process.Modules`, containing a PE32 HGE engine. Image size `0x0F11C000` and entry
point `0x015B1DA7` match the legacy HGE DLL. Seven 64-byte code blocks distributed
between RVA `0x1000` and the entry point match exactly. This establishes a known
engine fingerprint, rather than assuming `client.exe` is the engine base.
Some in-memory section header virtual sizes were modified by the loader, so the
resolver does not require a byte-identical section table.

## Runtime architecture

* `GameProcess` keeps the classic and HGE module paths and identifies Rain separately.
* `MemoryModuleResolver` queries committed allocations and requires the known PE
  metadata and all seven SHA-256 code signatures. Multiple matches or an unknown
  engine stop initialization instead of displaying default statistics.
* `GameMemoryReader` translates the HGE module prefix to the validated engine base
  and preserves the complete pointer chain. Historical offset files are reused.
* `AddressModelRainFrontier` reuses the HGE model and replaces its four injected-HP
  scratch addresses with external decoding. The transform follows the historical
  hook, using the entity index, encoded HP, key table, and salts. Active actor
  records provide an entity-array anchor; the anchor's entity index normalizes
  the requested monster slot. Cleared actors are rejected after zone changes.
  Monster pointer chains use the same normalization for parts/status readings.
  Missing entities and out-of-quest states do not produce fabricated health values.
  Encryption keys, salt and encoded HP are checked again after each snapshot;
  a value must remain consistent across frames for 30 ms before it is displayed.
  This prevents transient rekeying samples from polluting the observed maximum.
* Rain never executes the legacy code cave. Classic/HGE injection behavior is
  unchanged. A changed or relocated engine whose code no longer matches must be
  analyzed before adding another fingerprint; there is no heuristic fallback.

## Startup fixes

Game-folder checks use the Rain executable and payload or the available legacy
DLL, and check every required file including files under `dat`. Portable custom
builds cannot update themselves to the upstream release channel. Steam's exact
`gameoverlayui` and `gameoverlayui64` process names are accepted. SQLite migration
is based on schema version 7 rather than overlay version changes; schema comparison
ignores index/trigger enumeration order while retaining SQL and column checks.

## Validation

* Windows x86 self-contained publish succeeded locally with .NET SDK 6.0.428.
* Thirty-two memory/file-profile tests passed, plus the repository's one existing test.
* Live x86 resolver identified the same engine as the independent PowerShell probe.
* Forge: area 257, quest 0, weapon type 11; user confirmed the forge location.
* Velocidrome quest 22013, area 115: damage changed 0 to 394, hit count 0 to 1.
  The user confirmed a single lethal hit. The captured HP decode after death was
  zero (encoded 36490, key 59878, salt 7341, address salt 0x5EC0).
* The new WPF executable started with a validated Rain HGE profile. The existing
  schema at version 7 was accepted without migration or reference-schema restart.
  The user confirmed that information displayed correctly.
* Gore Magala quest 22093 was identified; its timer initialized to 90000 ticks.
  Initial HP was 17000. Testing exposed small-monster HP (25/40) and a bogus
  zero-entity decode (49702) when actors unloaded; the actor-index normalization
  and active-entity checks address these cases. The shared x86 probe read 17000
  across multiple zones and 14793 after combat (40 hits at that capture).
  Further hits reduced HP to 11641 then 10855, while damage and hit counters
  changed. The user confirmed the corrected overlay remained coherent across zones.
* A second overlay startup inside the quest succeeded, with no schema migration.
* Continued 0.41.2 testing exposed transient HP spikes during combat. Version
  0.41.3 adds snapshot consistency checks and cross-frame confirmation. At rest,
  200 successive samples all gave 2814 HP. Living-monster parts/status thresholds
  were also found at the expected HGE offsets; the user confirmed part HP returned.
* In 700 samples during the final Gore Magala attacks, confirmed HP decreased
  from 2728 through 2509, 1210, 669, 165, 43, 1 and 0. No upward HP spike appeared
  in this capture. Version 0.41.3 then failed on quest logging because it tried
  to hash absent `mhfo.dll`. Version 0.41.4 centralizes installation file hashes:
  Rain uses `client.dll`/`client.exe`, and absent optional legacy DLLs have empty
  hashes. Existing SQL columns are retained (`mhfodllHash` stores Rain's engine
  hash; `mhfohddllHash` is empty). File checks and stats export share this profile.
* A repeat Velocidrome kill on 0.41.4 recorded all quest data successfully
  (`runID 1`, quest 22013) and the overlay remained active, as confirmed by the user.
* Actor inspection also identified static player actors with the same active/index
  markers as monsters. These point inside the engine image and are now excluded
  from both HP and part/status entity resolution, with a regression test.

The original EHP/THP formulas and damage-display modes remain in place. EHP uses
decoded HP divided by the monster's defense multiplier; its display can therefore
change when that multiplier changes. Snapshot filtering applies to decoded memory
HP before that conversion, and does not cap legitimate changes in effective HP.

## Solo Hunter's Road (0.41.5)

Live testing used quest 23628: selection room 459 and combat arena 458. The
initial choices (Gypceros 20 / White Monoblos 44) have no loaded monster entities
in the selection room. After selecting Gypceros, the engine reported 7200 raw HP
and defense 0.45. Its death advanced the raw floor counter from 0 to 1.

On the next floor, selecting the right-hand Diablos (14, selection index 1)
loaded physical entity slot 0 with 8400 raw HP and defense 0.5, later 0.55 in
combat. This gives 16800 EHP at defense 0.5. The user confirmed 8400 displayed
and working part HP; further hits reduced raw HP to 6663 and 4839.

The original Road pointer for defense/status could still reference the player.
Both ordinary and Road pointer chains now normalize to validated monster actors.
Rain's Road display uses one active monster, hides unloaded choices, and tracks
the highest confirmed raw HP independently for each floor. Its EHP maximum uses
the same defense conversion as its current HP. Death no longer overwrites a
known maximum with 1 in the HP-bar control. A regression test covers losing HP,
death and resetting the maximum for the next floor.

Pending validation: repeated full game restarts, legacy clients in-game,
multiplayer Road/Raviente/multi-monster encounters,
and every secondary counter. Maximum HP retains the legacy model's observed
maximum behavior; joining an already damaged monster is not a verified source of
its original maximum HP. No claim is made that all gameplay flows are validated.

## Experimental companion DPS graph (0.41.6–0.41.8)

Controlled Bogabadorumu quest 23705 captures used one, two, then three companions,
with the Halk disabled and the player's hit counter remaining zero. The monster's
table at entity + 0x84C + 2 * actor index recorded distinct contributions:

| Party | Entries 1 / 2 / 3 at end of capture |
| --- | --- |
| Miss | 1922 / 0 / 0 |
| Miss, Layla | 393 / 7571 / 0 |
| Miss, Sunny, Layla | 1139 / 227 / 11489 |

These are intermediate counter values, not raw HP removed. Sunny's entry stopped
at 227 after his reported KO. The routine at engine + 0x8C08BE indexes by the
attacker and clamps the ordinary branch to 32767. The source can therefore stop
recording contributions before the monster dies, even for a 30000-THP monster.

Versions 0.41.6–0.41.8 added three colored companion series. Each estimated
THP damage by accumulating counter increments multiplied by the defense sampled
with that increment; DPS is that estimated total divided by elapsed quest time,
using the same time denominator as the player's existing graph. NPC identity is
checked before reading a companion's contribution. Human-player DPS is not enabled.
The legend and chart status explicitly mark these curves as observed estimates.
Version 0.41.7 reads UTF-8 names at actor + 0xB7C (32-byte, NUL-terminated field),
validated live as local actor 0 = the player and companions 1 = miss, 2 = Sunny,
3 = Layla. Missing/invalid names use numbered labels. The legend geometry paints
explicitly match the line colors; the initial 0.41.6 legend incorrectly used
automatic theme colors, making the player's curve appear to be companion 1.

The source does not capture every HP loss: one solo capture included an 81-HP loss
with neither a hit-count increment nor a table increment. Source adjustments,
indirect/status damage, and rounding prevent a claim of exact companion DPS.
Starting with nonzero counters uses the current defense for that historical value
and is marked as joining mid-counter. Counter decreases are flagged as resets.
Saturation makes the affected curve unavailable (a gap), rather than publishing
an artificial zero or continuing to divide a frozen total by time. The tracker
resets with the quest and the existing per-floor graph reset; counter snapshots
are checked for consistency. No game-memory writes or counter resets are used.

Regression tests cover elapsed-quest-time DPS, changing defense, independent
actors/monsters, duplicate readings, saturation, quest reset, NPC identity and
inconsistent snapshots, slot-to-name mapping and invalid name data. The 0.41.6
graph rendered during live combat and the new reader independently returned three
NPC contributions with local actor 0 excluded. A fresh visual check of 0.41.7
confirmed the actual names and matching legend colors (player pink, miss yellow,
Sunny cyan, Layla purple). Layla's counter reached the cap during this live quest;
the graph correctly reported C3 capped/unavailable. No fatal log entry occurred.

Version 0.41.8 clears the DPS chart and companion tracker on QuestID 0 regardless
of QuestState: abandoning the live quest returned to Mezeporta (area 200, QuestID
0) while the old quest-logging reset's QuestState condition was still false,
leaving the old chart visible. The new chart reset does not alter game state or
quest database contents. Saturation status now names the affected companion and
historical initialization is described as partial history.

### Read-only workaround for capped companion contributions (0.41.9)

The chart now uses observed **true HP loss**, rather than multiplying the capped
contribution counter by a sampled defense. It retains the elapsed-quest-time
denominator: cumulative observed damage / elapsed quest seconds. The existing
player DPS and EHP/THP display formulas remain unchanged.

A read-only sampler requests a 10 ms interval independently of the UI refresh
rate. The monster's last attack descriptor at +0x8C8 points to an attacker at
descriptor +0xAC. Only active, matching static actor headers are accepted;
companion identity is checked separately to exclude human players. Body-part
pending damage at +0x854 and attacker bytes at +0xCDE help reject mixed sources.
Recent contribution-counter changes are used only as an ambiguity check, never
as the damage amount. HP changes retain their original source while being
confirmed across at least 30 ms, so a later attack cannot steal that attribution
and a transient low HP decode cannot become damage.

Detected mixed hits, missing or recycled sources, and sampling gaps longer than
100 ms contribute to a separate gray **Unassigned** curve. This is deliberately
an estimate: polling can miss simultaneous attacks, and the last attack source
does not prove ownership of every indirect/status HP loss. Unassigned damage
must not be proportionally redistributed or extrapolated into companion totals.
Earlier damage when attaching mid-quest is not reconstructed. Road floor changes
clear encounter baselines, while a new quest or return to town clears totals.
The sampler requests only query/read process rights and is disposed on close.

Controlled captures on 2026-10-24 used a single companion, then two companions
with the player initially idle. After Layla's contribution stayed at 32767,
109 further HP drops retained her attack source. Replaying that segment through
the new tracker attributes 2732 further THP to Layla. A fresh two-companion
capture began at 30000 THP and ended at 15476: replay accounts for all 14524
THP as 7747 attributed to Layla, 5008 to Graham, 159 to the player and 1610
unassigned. The player joined briefly for eight recorded hits;
his source remained distinct. A reported Magnet Spike ultimate coincided with
the test, but missing-source damage cannot be confidently assigned to it.

Regression coverage includes capped counters, retaining the source at the HP
change, excluding player/unknown damage from bots, transient rekeying values,
mixed hits, sampling gaps, reused Road actor addresses, quest reset and recycled
attack descriptors. Live chart validation of this version is recorded separately
from capture replay; replay alone does not establish exact individual DPS.
The 0.41.9 build started successfully against the restarted Rain client. The user
confirmed companion names and rising curves in the chart; a live sampler read Layla, Graham and
miss, with independent damage increments for Layla and Graham while the player's
hit counter stayed at zero. No ERROR/FATAL entry appeared during that check.

### Attribute Reflect to the player (0.41.10)

A controlled Tigrex test with Reflect +3 / Reflect Z, guarding only, no companions
and no Halk captured six HP losses (159, 170, 155, 181, 136, 136): 29960 to
29023 THP, 937 total. Each loss was attributed to local actor 0 by the coherent
health reader, while the native player damage counter stayed at zero. Thus the
previous `You` curve missed these damage events even though the new reader saw them.

Rain now publishes the sampler's **single observed player total** to the existing
damage history. `You`, total damage, quest-history DPS and damage-number events
share this source for ordinary attacks and Reflect. The native damage-counter
path is bypassed for Rain so those same attacks cannot be counted twice. Other
clients keep their existing counter path. The original DPS denominator and the
THP-to-EHP damage-number display conversion are unchanged.

Publication accumulates multiple observations sharing a time key, ignores repeat
polls of the same total, and resets with the quest/graph. Unknown damage remains
Unassigned. Player attribution now has the same polling, mixed-hit and partial
history limitations as the companion curves; earlier player damage is not
reconstructed when attaching mid-quest.

The captured 937-THP sequence and mixed player/companion/unknown events are covered
by publisher tests, including duplicate polling, a shared time key and quest reset.

## Reproduce

PowerShell 64-bit can generate a header/allocation report without a full memory dump:

```powershell
./scripts/Inspect-GameMemory.ps1 -LegacyDirectory '<old client folder>' -OutputPath "$env:TEMP/game-memory-report.json"
```

Build `scripts/MemoryProbe/MemoryProbe.csproj` for `win-x86` and run the resulting
EXE with an optional sample count and interval in milliseconds (default 1000) to collect JSON records. This
uses the same resolver and HP transform as the overlay and never requests write
rights. Do not commit game binaries, memory dumps, or personal logs.

The Windows workflow builds a pinned Memory.dll source revision, runs the x86
memory tests, and uploads a ZIP including the .NET runtime and app dependencies.
