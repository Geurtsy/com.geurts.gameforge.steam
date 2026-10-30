# Adding your Steamworks app later

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.

**Version:** 0.4.0

No Steamworks partner account or game AppID is required to author local gameplay, prepare optional bindings or create unresolved distribution drafts. Keep Steam in Local development with both optional services off until you deliberately configure the real app. The package never substitutes sample 480 as your product.

1. Complete [Valve's Steamworks onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding) yourself, including the partner identity, agreements and account details. This framework does not create the account or submit private details.
2. Register the product through Steamworks and obtain its assigned AppID. Valve's [Steam Direct fee guide](https://partner.steamgames.com/doc/gettingstarted/appfee) describes the product fee and applicable process. No fee or account action is performed by this package.
3. Configure the Windows depot, development entitlement/package, launch executable and private test branch using the [SteamPipe guide](https://partner.steamgames.com/doc/sdk/uploading). Enter only the assigned app/depot IDs into the authored profile.
4. Define and publish the exact achievement/stat API names and types, then configure deliberate cloud quotas and either Remote Storage or Auto-Cloud mappings for the selected game files. See [achievements](https://partner.steamgames.com/doc/features/achievements) and [cloud setup](https://partner.steamgames.com/doc/features/cloud).
5. Perform native development tests in fresh processes, then customer-mode Windows x64 Mono builds and private Steam installations. Keep local preparation, native integration verification and game release validation as separate recorded states.

The remaining external acceptance includes actual Steam-launched initialization with your AppID, identity/entitlement, callbacks and shutdown, rendered overlay/input, achievement storage, cloud/account/conflict and another-device behavior, depot installation and clean-machine release checks. Until those occur, the capabilities remain explicitly unverified for real Steam use.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "packageVersion": "0.4.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.40.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
