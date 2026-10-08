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
