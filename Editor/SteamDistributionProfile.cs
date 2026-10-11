// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Authored account-free SteamPipe preparation. IDs stay zero until assigned in Steamworks.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Steam/Distribution Profile", fileName = "DATA_SteamDistribution")]
    public sealed class SteamDistributionProfile : ScriptableObject
    {
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("Your assigned real game AppID. Zero produces an unresolved template, never an upload-ready script.")]
        public uint appId;
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("Your assigned Windows depot ID. Zero remains unresolved; this tool does not create a depot.")]
        public uint windowsDepotId;
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("Absolute path of the clean Windows x64 Mono player executable. Leave empty to prepare an unresolved template before a build exists.")]
        public string playerExecutable = "";
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("One create-only draft folder under this project's Builds/SteamPipeDrafts. Use a fresh lower_snake_case ID for each review.")]
        public string draftId = "first_review";
        /// <summary>Checks authored values without starting Steam, building or uploading.</summary>
        /// <returns>Blocking authored-field findings, or null; missing partner IDs remain template placeholders.</returns>
        public string ConfigurationIssue() => appId == 480 || windowsDepotId == 480 ? "Sample AppID/depot 480 cannot identify your product." : !SteamDistribution.ValidId(draftId) ? "Use a fresh lower_snake_case draft ID up to 48 characters." : null;
    }
}
