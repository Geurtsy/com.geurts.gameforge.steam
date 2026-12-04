# Steam preparation 0.6.6
Supports Mono and IL2CPP Windows x64 profiles, rejects saved/profile backend mismatches and records the actual backend in customer receipts. Native acceptance remains false until actual game/account checks succeed.

This release is prepared for Steam development on Windows x64. God remains the shared foundation; the Steam provider and concrete peer integrations retain optional lifetimes. BigBang, Angels and the passive compatibility adapter remain Editor-only.

The minimum Unity Editor is 6000.6.3f1. The [current validation record](AIUsabilityValidation.json) identifies the exact Git candidate and dependencies imported in Unity 6000.6.10f1. It records the Windows x64 Editor checks, default-diagnostic compiler run, installed wrapper check and Play Mode overlay-input lifecycle checks.

The [0.6.1 validation record](History/AIUsabilityValidation-0.6.1.json) retains earlier release evidence. Previous tests covered Windows x64 Mono and IL2CPP player profiles at Unity 6000.6.3f1 and 6000.6.6f1. This release rechecks account-free preparation and the managed lifecycle. The [0.6.5 validation record](History/AIUsabilityValidation-0.6.5.json) retains the passive configuration review measurements. Consumer projects retain their own configuration and explicit adoption boundary.

No game AppID or partner account is available for this delivery. Real native/overlay, published service, cloud/depot and clean-machine checks remain pending. Local native activation stays off. Full physical input, skin/DPI and playback/device matrices and untested future Editors remain unverified.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageVersion": "0.6.6",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageId": "com.geurts.gameforge.steam"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
