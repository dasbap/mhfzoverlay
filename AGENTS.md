# RainOverlay

- Keep `C:\save\perso\mhfz-overlay` unchanged, including user settings and data.
- Never launch the game, overlay, or any live memory probe without an explicit
  user request. Building and running simulated-memory tests are allowed.
- No process injection, hooks, remote writes/allocations, debug privileges,
  elevation, UAC requests, protection changes, or process concealment.
- Validate the exact engine signatures before gameplay reads. Guard every
  pointer and reject partial reads. Clear unavailable data and stale baselines.
- Unknown values stay unavailable. Never infer max HP from first/highest HP.
  Observed HP loss and estimated per-player attribution must be clearly labeled.
- Block duplicates of this application only; leave other overlays alone.
- Keep application state under `%LOCALAPPDATA%\RainOverlay`, with no automatic
  migration from the original project.
- Make local commits at meaningful milestones. Never push or publish without
  an explicit request. `dotnet publish` is a local build step, not distribution.
- Verify with `scripts/Build.ps1` (SDK pinned in global.json); it runs only
  simulated tests, builds, and static auditing. Document remaining limitations.
- Bump the version with `scripts/Bump-Version.ps1` before a new archived build.
  Keep `artifacts/versions/<version>/win-x86` immutable. Build from committed
  sources by default; mark any explicitly allowed dirty build. Preserve the
  source snapshot, manifest, test report, and hashes. Never overwrite old builds.
