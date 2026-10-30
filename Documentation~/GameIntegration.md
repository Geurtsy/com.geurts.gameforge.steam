# Practical game integration

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Prepare local development, then opt into native testing

1. Install the current Steam brick through the catalogue and complete the [account-free Steamworks.NET prerequisite](GettingStarted.md) before project setup; native testing remains a separate opt-in. BigBang handoff always verifies Steamworks.NET, even when God already exists. The Steam brick remains optional after setup; local development defaults to no native initialization.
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

Use the [reproducible test setup](#reproduce-the-recipe-test) for the exact sources, assembly and executable case. Release-only evidence stays in [AIUsabilityValidation.json](AIUsabilityValidation.json).

## Reproduce the recipe test

Complete the [account-free Steamworks.NET prerequisite](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsSteamIntegrationTechnique.md#package-prerequisite-and-installation) as part of fixture project setup; native Steam remains off.

Use a new disposable Unity 6000.6.3f1 project at a short root, for example `Z:/CodexData/Work/gft` on CYBORGCORE. Keep the live game closed to these commands. Install God and this package from their exact current catalogue Git pins, import licensed Odin Inspector and Quantum Console separately, and use Unity Test Framework 1.8.0. Include `com.geurts.gameforge.steam` in the disposable manifest's `testables` array so its `Geurts.GameForge.Steam.Editor.Tests` assembly participates. No optional peer brick is required for this recipe.

Close that disposable Editor, then run the published import helper from this package's `Tools~/Examples/` directory:

```powershell
& ./Prepare-RecipeFixture.ps1 -ProjectRoot 'Z:/CodexData/Work/gft' -ConfirmDisposableProject
```

The helper imports the exact example/test sources beneath `Assets/_Project/Scripts/Testing/EditMode/SteamRecipe/`, adds `Recipe.asmref` targeting `Geurts.GameForge.Steam.Editor.Tests`, and creates the exact `integration_recipes_fixture.txt` marker. It creates missing parents only, refuses differing existing files and linked/overlong paths, and installs no packages. Use a fresh fixture if import conflicts; never overwrite game code. Marker text is `Geurts disposable integration recipes v1` followed by a newline.

Then invoke the installed Editor with these arguments (substitute its actual `Unity.exe` path):

```text
-batchmode -nographics -disable-audio -projectPath Z:/CodexData/Work/gft -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Examples.Tests.SteamIntegrationRecipeTests.LocalConfigurationRequiresUnchangedReviewedEvidence -testResults Z:/CodexData/Work/gft/recipe-results.xml -logFile Z:/CodexData/Work/gft/recipe.log
```

Do not add `-quit` to the asynchronous test run. Require completed process exit code 0, an actual passed/non-skipped named case in the XML, and no first-party compiler errors or obsolete warnings. These are workflow checks, not rendered UI, physical-device or native-service acceptance. The imported sources remain test-only; never copy them into shipped game assemblies.

The Steam test changes/restores only its isolated module settings file, including restoring original bytes in `finally`. The marker admits that deliberate fixture mutation; it is never permission to run against a live project. It starts no native Steam host.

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
