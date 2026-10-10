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
    "com.geurts.gameforge.god": "0.37.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.1.1"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Continue to the [checked practical integration](GameIntegration.md) when implementing game behavior; source inspection alone is not a successful integration.
