Release 0.4.0 supports account-free local preparation and explicit optional services. ForgeCapabilities.json and AIUsabilityValidation.json record exact implemented and unverified scopes.

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.

For create_steam_distribution_draft, pass SteamDistributionReview from SteamDistribution.Review(profile). The same gate serves the window, typed API and automation. Unresolved IDs remain placeholders; save creates preview-only files with UNKNOWN distribution verification. No login, upload, native activation or branch promotion occurs.

# Supported Steam preparation automation

Discover the installed owner `com.geurts.gameforge.steam` through God's operation API 1.0.0. Discovery is descriptive and causes no setup, package request, configuration save or native attempt. `inspect_sources` checks the project-owned settings scope; explicit object selections are reported unavailable. `inspect_steam_preparation` checks the pinned local wrapper profile without starting Steam.

For `save_steam_configuration`, supply a SteamConfigurationReview returned by SteamPreparation.Review with explicit caller-owned draft values. The review freezes JSON and evidence. SteamPreparation.Save and the window share immediate stale-state, configuration, lifecycle, documentation and atomic persistence checks. Never manufacture a review or infer readiness from descriptor presence. A successful save applies on the next launch and does not establish native verification.

<!-- GEURTS-EXAMPLE: Tools~/Examples/AutomationExample.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.Steam;
using Geurts.GameForge.Steam.Editor;

/// <summary>Explicit caller-reviewed local configuration; invoking this method performs the requested save.</summary>
public static class SteamAutomationExample
{
    /// <summary>Reviews explicit local defaults and requests a save through the same owner service as the window.</summary>
    /// <returns>The actual admission/persistence result.</returns>
    public static ForgeOperationResult SaveLocalDefaults() => SteamPreparation.Save(SteamPreparation.Review(new SteamConfiguration()));
}
```

Native activation, account tests, overlay acceptance and customer distribution have no automation operation in this release. Read Compatibility.md and the matching validation evidence. Preserve the consuming project's installed packages and saved configuration during source delivery.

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

## Read only for the task

After the current Commandments entry and manifest, select the row matching the task. Follow additional links only when that work needs them. Release evidence and history are optional during game integration.

| Task | Minimum package reading |
|---|---|
| Configure local development | [Read this section](GettingStarted.md) |
| Review and save configuration | [Read this section](GameIntegration.md) |
| Opt into platform services | [Read this section](OptionalServices.md) |
| Prepare a customer build | [Read this section](Distribution.md) |
| Validate this owner (maintainers) | [Release gate](../Tools~/Validate-Release.ps1) and [recorded evidence](AIUsabilityValidation.json) |

## Supported module settings

This release supports God's legacy `{id, enabled, json}` envelope and optional integer `formatVersion: 1` markers in the envelope or object payload. Malformed JSON, wrong identities, unsupported versions and incompatible known field types/values block configuration-dependent use or writes with the exact file and reason. No automatic migration/reset occurs. Supported unknown members are retained; edits to collections containing unknown element fields are blocked when safe identity retention cannot be established. Older packages may discard newer fields, so use the owning newer package for those files.

Supported payload: SteamConfiguration schemaVersion 1: supported execution mode, developmentAppId and Windows backend Mono. Local development permits AppID zero and never activates native Steam. Native and customer-distribution acceptance remain separate and unverified.

The Editor file is `ProjectSettings/GeurtsGameForge/com.geurts.gameforge.steam.json`; distributed-player overrides stay in their separate persistent-data directory. For manual repair, stop the affected module and close Unity, inspect only this owner's file and the fields above, optionally preserve your own copy outside the managed directory, then repair supported values or deliberately remove that exact file to request defaults. Removing it loses only this module's configuration. Reopen Unity and verify the module before enabling/saving. Other module files and gameplay saves are unaffected.

Continue to the [checked practical integration](GameIntegration.md) when implementing game behavior; source inspection alone is not a successful integration.
