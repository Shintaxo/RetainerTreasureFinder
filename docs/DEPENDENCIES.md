# Build dependencies, inspected 2026-12-14

- .NET SDK10.0.403; Microsoft.NETCore.App10.0.14.
- Dalamud.NET.Sdk15.0.0 (locked NuGet graph).
- Official reference archive https://goatcorp.github.io/dalamud-distrib/latest.zip
- Independently downloaded SHA256: e91ca4fc52599221dd754f54c9c965b17ca8329479047b7da75f44082cdcea96.
- Official launcher release metadata https://kamori.goats.dev/Dalamud/Release/VersionInfo?track=release reported assembly15.0.4.3, runtime10.0.14, supportedGameVer2026.11.25.0000.0000, applicable true. Its download identifier equals the measured archive SHA256.
- Version endpoint https://goatcorp.github.io/dalamud-distrib/version reports15.0.4.3. Current shipped assembly reflection saved in current-api.txt; source HEAD alone was not used as binary compatibility proof.
- No Dalamud/FFXIVClientStructs/Lumina runtime binaries are redistributed. User's Dalamud installation supplies them. The downloadable archive is a local build reference, NOT an installed plugin or game modification.
- Root licenses and audited source revisions in SOURCE-AUDIT.md. No third-party plugin implementation copied. Original plugin source MIT.

Rebuild: set DALAMUD_HOME to extracted official DLL directory, then dotnet build RetainerTreasureFinder -c Release. dotnet run --project Tests -c Release uses only .NET, no game/SDK native runtime.
