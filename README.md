# Geurts Game Forge Steam 0.1.1
Optional Windows x64 Steam preparation for Unity 6000.6.3f1. Local development is the default and never initializes Steam. God owns the lifecycle and neutral platform contracts; this brick owns the conditional Steam adapter.

Start with [Getting started](Documentation~/GettingStarted.md), [Compatibility and acceptance](Documentation~/Compatibility.md), [Lifecycle and recovery](Documentation~/Lifecycle.md), and [supported AI usage](Documentation~/AIUsability.md). The native adapter is experimental: real Steam client/account/App ID, identity and overlay acceptance are outstanding. Customer distribution is deferred.

God is the only mandatory Forge peer. Install Steamworks.NET separately in the project's Package Manager using the exact source in Compatibility.md. No SDK or vendor package is bundled here.
Optional Geurts Game Forge Windows Steam preparation and platform integration.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "dependencies": {
    "com.geurts.gameforge.god": "0.37.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.1.1"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.
