## Windows x64 Steam preparation

Release 0.6.3 reuses one loaded assembly observation and normalizes the package root once per local prerequisite check. Earlier managed callback timing remains in the [0.6.2 evidence](Documentation~/History/AIUsabilityValidation-0.6.2.json).

Steam 0.6.1 introduced account-pinned cloud transfers for optional Save and Load slot saving. It retains the backend for the exact reviewed maintained Steamworks source while keeping the original official pin. Source and Windows x64 admission belong to the independent Compatibility profile. It also extends local Windows x64 preparation to Mono and IL2CPP with matching configuration and build-profile gates. Customer launch, explicit achievement/stat actions, bounded account-qualified Remote Storage and preview-only SteamPipe drafts remain available. Keep local development while no Steamworks partner account or AppID exists. Real Steam launch, overlay, server/cloud and depot acceptance remain unverified.

Start with [onboarding later](Documentation~/SteamworksOnboarding.md), [optional services](Documentation~/OptionalServices.md) and [distribution preparation](Documentation~/Distribution.md). Cloud transfers operate on explicit game data; this release does not automatically synchronize Save and Load slots.

# Geurts Game Forge Steam 0.6.3
Optional Windows x64 Steam preparation for Unity 6000.6.3f1. Local development is the default and never initializes Steam. God owns the lifecycle and neutral platform contracts; this brick owns the conditional Steam adapter.

Start with [Getting started](Documentation~/GettingStarted.md), [Compatibility and acceptance](Documentation~/Compatibility.md), [Lifecycle and recovery](Documentation~/Lifecycle.md), and [supported AI usage](Documentation~/AIUsability.md). The native adapter is experimental: real Steam client/account/App ID, identity and overlay acceptance are outstanding. Customer-player launch and preview-only distribution drafts are implemented; real Steam distribution remains unverified.

God is the only mandatory Forge peer. Install Steamworks.NET separately in the project's Package Manager using the exact source in Compatibility.md. No SDK or vendor package is bundled here.
Optional Geurts Game Forge Windows Steam preparation and platform integration.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "dependencies": {
    "com.geurts.gameforge.god": "0.45.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.6.3"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.

[Steam preparation and validation](Documentation~/SteamReadiness.md) records current source-bound checks and the remaining game/account boundary.
