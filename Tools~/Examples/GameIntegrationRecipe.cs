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
