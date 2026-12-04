# Steam compatibility and evidence

| Boundary | Selected profile |
|---|---|
| Unity | 6000.6.3f1; the maintained warning-repair cohort uses Compatibility's coherent .NET Framework profile |
| Runtime | Windows x64, Mono or IL2CPP; High managed stripping local acceptance; other platforms and real native Steam acceptance unverified |
| Wrapper | Original official Steamworks.NET 2025.164.1, or exact centrally admitted maintained 2025.164.2-geurts.1; unchanged SDK 1.64 |
| Source | c21a8f0e31c56ae8707130967faf491f7dd7c0d8, official rlabrecque/Steamworks.NET UPM subdirectory |
| Native asset | Plugins/steam_api64.dll, PE AMD64, 317080 bytes |
| Native SHA-256 | eb17909a76668cf9ae0b92a618a34a50f6c73d3a6787cb4dd8ce36a8b10bfb75 |
| Required Forge dependency | God 0.49.0; no mandatory optional peers |
| Local guidance | Validated Commandments 0.51.0 or newer before authoring saves |

The facade, Editor UI and neutral God contracts have no Steamworks compile reference. A separate backend assembly references the wrapper only when Unity's assembly-local package versionDefine selects exactly [2025.164.1] or [2025.164.2-geurts.1], with DISABLESTEAMWORKS absent, on Editor/WindowsStandalone64. Missing or incompatible wrapper installations disable the backend while preserving passive local use. The maintained version additionally requires the current independent Compatibility profile to admit the exact prepared source and freshly verify a Windows x64 target and a 64-bit Windows Editor. Unknown versions and missing profile evidence fail closed; neither this package nor its inspector rewrites vendor files or updates packages. Original SDK 1.64 constants, native binaries and receipt SDK-origin commit remain unchanged. Inspector reflection checks API signatures without invoking vendor methods or native loading. Current source, assembly participation, plugin settings, binary architecture and compilation remain separate evidence.

The selected wrapper's Editor importer manages STEAMWORKS_NET unless explicitly disabled in vendor settings, creates a missing sample App ID file, and does not initialize Steam. Its post-build hook writes a version marker beneath Plugins. Forge preserves vendor code and foreign files. Old root DLLs, duplicate SDK imports and SteamManager are conflicts requiring deliberate migration. Arbitrary custom native integrations cannot be discovered reliably; do not configure two owners in one process.

The preparation release must record actual EditMode, PlayMode, standalone local launch and output checks in its release validation evidence. Injected adapter tests establish ordering and cleanup only. They cannot establish successful native initialization, real identity, account entitlement or overlay injection.

**Incomplete native milestone:** no real Steam client/App ID/account test or actual overlay activation/deactivation is certified by this release. Native mode is experimental and requires suitable access and explicit isolated interaction. Overlay rendering must be checked in a Steam-launched standalone; Editor observations do not establish it. Customer launch/restart policy, typed achievements/stats, explicit Remote Storage and preview-only SteamPipe drafts are implemented with injected/local evidence; real-account and depot acceptance remain unverified. Matchmaking and Steam Deck are deferred. Both Mono and IL2CPP support local preparation. Real native Steam acceptance on each backend remains pending.

Primary references: [selected wrapper release](https://github.com/rlabrecque/Steamworks.NET/releases/tag/2025.164.1), [wrapper installation](https://steamworks.github.io/installation/), [Valve API lifecycle](https://partner.steamgames.com/doc/sdk/api), and [Valve overlay requirements](https://partner.steamgames.com/doc/features/overlay). Wrapper code is MIT licensed in its source repository; Valve SDK/native redistribution has its own terms. No vendor SDK or binary is redistributed by this Forge package.

Local Steam preparation selects unique managed assemblies from a current observation and checks compiler sources against a single normalized package root. This check stays passive, and the independent Compatibility owner still admits maintained wrapper sources.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.6.6"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
