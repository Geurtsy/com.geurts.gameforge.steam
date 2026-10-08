// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Transient Odin draft. Saving uses the reviewed project-settings service.</summary>
    public sealed class SteamSettingsView : ScriptableObject
    {
        [InlineProperty, HideLabel, Tooltip("Steam defaults applied on the next Play or player launch, never by editing this draft.")]
        public SteamConfiguration configuration = new SteamConfiguration();
    }
    [CustomEditor(typeof(SteamSettingsView))]
    internal sealed class SteamSettingsEditor : ForgeThemedEditor { }
    [CustomEditor(typeof(SteamOverlayInput))]
    internal sealed class SteamOverlayInputEditor : ForgeThemedEditor { }
}
