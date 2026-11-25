# Compatibility checks

Run from the repository root with the .NET 10 SDK and `VINTAGE_STORY` pointing to a
Vintage Story installation:

```powershell
dotnet run --project tests/CompatibilityChecks/CompatibilityChecks.csproj
```

No external test packages or xSkills/xLib binaries are required. These checks patch
compiled stand-ins for the four inspected integration points with the installed
Harmony library. They exercise field and nullable field-address rewrites, nested
contexts, concurrent contexts, exception cleanup, late durability-hook binding,
replacement tools, and shared client/server lifecycle cleanup.

Casting checks exercise the scoped xSkills block lookup, per-mold fill snapshots,
cross-mold pours, unchanged fills, server-only processing, last-pour overflow refunds,
native standalone behavior, and exception cleanup. The casting stand-in records
the received fill delta and simulates bonus/refund side effects; it does not replace
the real xSkills XP and ability system.

Optionally set `PAXEL_XSKILLS_DLL` and `PAXEL_XLIB_DLL` to the installed fork DLLs
before running the checks. This additionally installs the lookup transpiler on the
actual xSkills casting postfix and verifies its null-input guard. It is a binary
compatibility check, not a substitute for in-game XP and ability tests.

The stand-ins intentionally do not implement the skill systems. Actual skill
values, experience awards, networking, and gameplay must also be tested in Vintage
Story with xSkills Fork and xLib Fork installed.

Frame handbook checks exercise the actual native display-container row with supported and excluded mold types, preserve existing containers, verify deduplication and cleanup, and validate the simplified block definition. Slideshow rendering is intercepted. Gameplay testing has confirmed container visibility only for supported molds and the icon link to the frame handbook entry.

Packed-frame tooltip checks cover all 34 locales, mixed mold names/colors, empty/partial/full states, capacities, metals, temperatures, six native slots, empty and independent frame items, debug tooltips, and incomplete saved entries. A temperature getter deliberately mutates its input to verify that rendering the tooltip never changes the saved contents.
