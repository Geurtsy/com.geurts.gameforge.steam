# Steam preparation 0.4.0

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.
Supports Mono and IL2CPP Windows x64 profiles, rejects saved/profile backend mismatches and records the actual backend in customer receipts. Native acceptance remains false until actual game/account checks succeed.

This candidate is not yet accepted for publication or installation. God remains the shared foundation; the Steam provider and concrete peer integrations retain optional lifetimes. BigBang, Angels and the passive compatibility adapter remain Editor-only.

The minimum Unity Editor is 6000.6.3f1. The observed candidates reached compiler build success without C# warning/error diagnostics, but tests did not complete. Existing graphical checks failed headlessly, and two narrower attempts stalled after compilation without result XML. Final source acceptance, supported vendor baseline, lifecycle tests, stripped Windows Mono/IL2CPP builds and required changed-UI checks remain pending. The previous 0.3.1 results are historical and do not certify this changed source.

The [current validation record](AIUsabilityValidation.json) identifies the candidate fingerprint and false publicationReady state. The [acceptance record](Validation/Steam0400/Acceptance.md) retains complete attempts, dependency pins and remaining checks. The available QC fixture is a private compatibility profile marked publicationAuthorized=false and cannot establish supported release acceptance. Consumer projects retain their existing configuration and explicit adoption boundary.

No game AppID or partner account is available for this delivery. Real native/overlay, published service, cloud/depot and clean-machine checks remain pending. Local native activation stays off. Full physical input, skin/DPI and playback/device matrices and untested future Editors remain unverified.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageVersion": "0.4.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.40.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageId": "com.geurts.gameforge.steam"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
