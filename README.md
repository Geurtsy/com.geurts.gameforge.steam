## Windows x64 Steam preparation

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](Documentation~/AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.

Release 0.4.0 adds explicit rich presence, bounded client/friend/DLC observations, overlay and screenshot requests, and account-bound cloud consent on the existing Windows x64 session. Customer launch, explicit achievement/stat actions, bounded account-qualified Remote Storage and preview-only SteamPipe drafts remain available. Keep local development while no Steamworks partner account or AppID exists. Real Steam launch, overlay, server/cloud and depot acceptance remain unverified.

Inspect the [feature coverage matrix](Documentation~/FeatureCoverage.md). Start with [onboarding later](Documentation~/SteamworksOnboarding.md), [optional services](Documentation~/OptionalServices.md) and [distribution preparation](Documentation~/Distribution.md). Cloud transfers operate on explicit game data; this release does not automatically synchronize Save and Load slots.

# Geurts Game Forge Steam 0.4.0
Optional Windows x64 Steam preparation for Unity 6000.6.3f1. Local development is the default and never initializes Steam. God owns the lifecycle and neutral platform contracts; this brick owns the conditional Steam adapter.

Start with [Getting started](Documentation~/GettingStarted.md), [Compatibility and acceptance](Documentation~/Compatibility.md), [Lifecycle and recovery](Documentation~/Lifecycle.md), and [supported AI usage](Documentation~/AIUsability.md). The native adapter is experimental: real Steam client/account/App ID, identity and overlay acceptance are outstanding. Customer-player launch and preview-only distribution drafts are implemented; real Steam distribution remains unverified.

God is the only mandatory Forge peer. Install Steamworks.NET separately in the project's Package Manager using the exact source in Compatibility.md. No SDK or vendor package is bundled here.
Optional Geurts Game Forge Windows Steam preparation and platform integration.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "dependencies": {
    "com.geurts.gameforge.god": "0.40.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.4.0"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.

[Steam preparation and validation](Documentation~/SteamReadiness.md) records current source-bound checks and the remaining game/account boundary.
