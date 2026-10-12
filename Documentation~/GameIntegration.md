# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Prepare local development, then opt into native testing

1. Install the current Steam brick through the catalogue and complete the current Steam prerequisites when native testing is intended. BigBang handoff always verifies Steamworks.NET, even when God already exists. The Steam brick remains optional after setup; local development defaults to no native initialization.
2. Use the no-code Steam window or GameSteamPreparation.Review on a caller-owned SteamConfiguration draft. Read CanCommit and Finding; opening and review save nothing and launch no Steam code. Retain the original review/fingerprint rather than inventing an approval.
3. After explicit user approval call SaveReviewed and inspect its structured Status, Detail, destination and verification. A changed local file or prerequisite state blocks stale reviews without replacing that content. Re-review current evidence; do not automatically retry or overwrite malformed settings. A successful save applies on the next Play/player launch, not the current service.
4. Local development stays usable without Steam. For deliberate STEAM_DEVELOPMENT_TEST, supply an app context you own and satisfy the current prerequisite/native launch guide. Inspect actual IForgePlatformStatus state supplied through God; do not infer authentication/native success from wrapper compilation or a saved mode. Customer-player launch and preview-only distribution drafts are implemented; actual Steam account/depot acceptance remains unverified. Keep all preparation code Editor-only.

The fixture exercises real passive review, frozen draft, stale save refusal, successful local save and readback while verifying no native host is created. It does not claim Steam client, owned app, callbacks, authentication or customer launch acceptance. Only the marked disposable fixture's exact Steam settings file is temporarily changed/restored.

## Checked source and fixture

This standalone example is outside normal package import. For a deliberate custom extension, adapt the source into the game's existing Scripts location, with the owning package assembly reference. For Editor-only workflows use its Editor subfolder. Create only missing folder-template paths; reuse existing ones and keep foreseeable absolute/generated paths below 260 characters. No example installs optional peers, rewrites scenes or invents game policy. Test source belongs only in a disposable test assembly, never in shipped game code.

<!-- GEURTS-EXAMPLE: Tools~/Examples/GameIntegrationRecipe.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.Steam;
using Geurts.GameForge.Steam.Editor;
namespace Geurts.GameForge.Examples
{
    /// <summary>Separates passive Steam configuration review from an explicitly requested next-launch save.</summary>
    public static class GameSteamPreparation
    {
        /// <summary>Freezes a caller-owned draft without saving, launching Steam or creating a native host.</summary>
        /// <param name="draft">Local development by default; native development testing requires owned app context.</param>
        /// <returns>The frozen JSON, evidence fingerprint and actionable admission finding.</returns>
        public static SteamConfigurationReview Review(SteamConfiguration draft) => SteamPreparation.Review(draft);
        /// <summary>Saves exactly the reviewed state after explicit caller approval; rejects stale or malformed evidence.</summary>
        /// <param name="review">The original successful review, not a reconstructed approval.</param>
        /// <returns>Actual saved destination and verification or a blocking reason.</returns>
        public static ForgeOperationResult SaveReviewed(SteamConfigurationReview review) => SteamPreparation.Save(review);
    }
}
```

The paired [recipe test](../Tools~/Examples/GameIntegrationRecipeTests.cs) is imported with the same owner test assembly in a disposable Unity 6000.6.3f1 project. Its exact executable case is `Geurts.GameForge.Examples.Tests.SteamIntegrationRecipeTests.LocalConfigurationRequiresUnchangedReviewedEvidence`. Release validation records candidate Git pins, compiled source fingerprint, test results and acceptance limits in [AIUsabilityValidation.json](AIUsabilityValidation.json). Read that evidence when validating a release, not as mandatory onboarding.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "packageVersion": "0.3.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.39.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
