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
    /// <summary>Exposes the authored Steam launch draft through the shared themed Inspector.</summary>
    [CustomEditor(typeof(SteamSettingsView))]
    internal sealed class SteamSettingsEditor : ForgeThemedEditor
    {
        /// <summary>Collects configuration findings for each inspected launch draft.</summary>
        /// <returns>The independently scoped inspection results.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Configuration(((SteamSettingsView)item).configuration, item, "Launch configuration"); }
    }
    /// <summary>Shows authored input-map eligibility for the Steam overlay component.</summary>
    [CustomEditor(typeof(SteamOverlayInput)), CanEditMultipleObjects]
    internal sealed class SteamOverlayInputEditor : ForgeThemedEditor
    {
        /// <summary>Checks the selected overlay bindings and their configured action maps.</summary>
        /// <returns>The current source findings for each inspected binding.</returns>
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
    /// <summary>Shows authored achievement bindings through the shared Steam Inspector rules.</summary>
    [CustomEditor(typeof(SteamAchievementBinding)), CanEditMultipleObjects]
    internal sealed class SteamAchievementBindingEditor : ForgeThemedEditor
    {
        /// <summary>Checks the source configuration of the selected achievement bindings.</summary>
        /// <returns>The current findings for each achievement binding.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Binding(item, ((SteamAchievementBinding)item).ConfigurationIssue(), "Achievement"); }
    }
    /// <summary>Shows authored stat bindings through the shared Steam Inspector rules.</summary>
    [CustomEditor(typeof(SteamStatBinding)), CanEditMultipleObjects]
    internal sealed class SteamStatBindingEditor : ForgeThemedEditor
    {
        /// <summary>Checks the source configuration of the selected stat bindings.</summary>
        /// <returns>The current findings for each stat binding.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Binding(item, ((SteamStatBinding)item).ConfigurationIssue(), "Stat"); }
    }
    /// <summary>Shows authored cloud file bindings through the shared Steam Inspector rules.</summary>
    [CustomEditor(typeof(SteamCloudBinding)), CanEditMultipleObjects]
    internal sealed class SteamCloudBindingEditor : ForgeThemedEditor
    {
        /// <summary>Checks the source configuration of the selected cloud file bindings.</summary>
        /// <returns>The current findings for each cloud file binding.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return SteamAuthoringRules.Binding(item, ((SteamCloudBinding)item).ConfigurationIssue(), "Cloud file"); }
    }
    /// <summary>Maps shared runtime configuration and binding checks into read-only Editor findings.</summary>
    internal static class SteamAuthoringRules
    {
        /// <summary>Attributes an authored binding issue to its owning component and Editor section.</summary>
        /// <param name="owner">The selected Unity source that owns these authoring findings.</param>
        /// <param name="issue">The actionable configuration issue, or null when admitted.</param>
        /// <param name="section">The authoring section that owns the current result.</param>
        /// <returns>The checked component result and its findings.</returns>
        internal static ForgeAuthoringObjectResult Binding(Object owner, string issue, string section)
        {
            var findings = issue == null ? new ForgeAuthoringFinding[0] : new[] { ForgeAuthoringFinding.Detailed(section, "Authored binding", issue, ruleId: "steam_authored_binding", ownerPackageId: SteamBrick.PackageId).ForObject(owner) };
            return ForgeAuthoringObjectResult.Checked(owner, findings);
        }
        /// <summary>Validates the explicit launch configuration and attributes any failure to the selected source.</summary>
        /// <param name="value">The supplied text or configuration value to validate.</param>
        /// <param name="owner">The selected Unity source that owns these authoring findings.</param>
        /// <param name="section">The authoring section that owns the current result.</param>
        /// <returns>The checked configuration result and its message.</returns>
        internal static ForgeAuthoringObjectResult Configuration(SteamConfiguration value, Object owner, string section)
        {
            string issue = value?.Validate() ?? "Load a readable configuration before saving.";
            var findings = issue.Length == 0 ? new ForgeAuthoringFinding[0] : new[] { ForgeAuthoringFinding.Detailed(section, "Launch defaults", issue, ruleId: "steam_configuration_draft", ownerPackageId: SteamBrick.PackageId, remedy: "Correct the draft before saving. Native activation occurs only on a later launch.").ForObject(owner, "configuration") };
            return ForgeAuthoringObjectResult.Checked(owner, findings);
        }
    }
}
