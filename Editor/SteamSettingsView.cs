// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God;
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
    internal sealed class SteamSettingsEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Configuration(((SteamSettingsView)item).configuration, item, "Launch configuration"); }
    }
    [CustomEditor(typeof(SteamOverlayInput)), CanEditMultipleObjects]
    internal sealed class SteamOverlayInputEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets)
            {
                var component = (SteamOverlayInput)item; string issue = component.ConfigurationIssue();
                var findings = issue.Length == 0 ? new ForgeAuthoringFinding[0] : new[] { ForgeAuthoringFinding.Detailed("Overlay input", component.actions ? "Gameplay maps" : "Actions", issue, ruleId: "steam_overlay_input", ownerPackageId: SteamBrick.PackageId, remedy: "Correct the selected input references; inspection changes nothing.").ForObject(component, component.actions ? "gameplayMaps" : "actions") };
                yield return ForgeAuthoringObjectResult.Checked(component, findings);
            }
        }
    }
    [CustomEditor(typeof(SteamAchievementBinding)), CanEditMultipleObjects]
    internal sealed class SteamAchievementBindingEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Binding(item, ((SteamAchievementBinding)item).ConfigurationIssue(), "Achievement"); }
    }
    [CustomEditor(typeof(SteamStatBinding)), CanEditMultipleObjects]
    internal sealed class SteamStatBindingEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Binding(item, ((SteamStatBinding)item).ConfigurationIssue(), "Stat"); }
    }
    [CustomEditor(typeof(SteamCloudBinding)), CanEditMultipleObjects]
    internal sealed class SteamCloudBindingEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Binding(item, ((SteamCloudBinding)item).ConfigurationIssue(), "Cloud file"); }
    }
    internal static class SteamAuthoringRules
    {
        internal static ForgeAuthoringObjectResult Binding(Object owner, string issue, string section)
        {
            var findings = issue == null ? new ForgeAuthoringFinding[0] : new[] { ForgeAuthoringFinding.Detailed(section, "Authored binding", issue, ruleId: "steam_authored_binding", ownerPackageId: SteamBrick.PackageId).ForObject(owner) };
            return ForgeAuthoringObjectResult.Checked(owner, findings);
        }
        internal static ForgeAuthoringObjectResult Configuration(SteamConfiguration value, Object owner, string section)
        {
            string issue = value?.Validate() ?? "Load a readable configuration before saving.";
            var findings = issue.Length == 0 ? new ForgeAuthoringFinding[0] : new[] { ForgeAuthoringFinding.Detailed(section, "Launch defaults", issue, ruleId: "steam_configuration_draft", ownerPackageId: SteamBrick.PackageId, remedy: "Correct the draft before saving. Native activation occurs only on a later launch.").ForObject(owner, "configuration") };
            return ForgeAuthoringObjectResult.Checked(owner, findings);
        }
    }
}
