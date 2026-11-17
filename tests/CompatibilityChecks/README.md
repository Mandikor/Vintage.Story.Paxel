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

The stand-ins intentionally do not implement the skill systems. Actual skill
values, experience awards, networking, and gameplay must also be tested in Vintage
Story with xSkills Fork and xLib Fork installed.
