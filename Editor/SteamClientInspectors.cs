// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God.Editor;
using UnityEditor;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Shared themed authoring and Help for explicit Steam client capabilities.</summary>
    internal abstract class SteamClientInspector : ForgeThemedEditor
    {
        protected override string Help => "Enable the relevant Rich Presence or Client Utilities switch in the Steam configuration and save for a deliberate native session. Local development starts no native backend.\n\nPresence: create a Presence Definition asset, author exact Steam keys and values, and assign it to Rich Presence Binding. Connect Publish to a game-owned state change. Modern friends-list display requires a valid steam_display localization token published in Steamworks. Release or disable the binding before another publication. Only this owner's unchanged keys are cleared; foreign presence and another account are preserved. No scene name or gameplay state is inferred.\n\nClient Utilities Binding exposes application/language/build observations, bounded friends, explicit DLC-installed checks, named overlay pages and screenshot requests. Wire the same methods to UnityEvents in your game. No messages, purchases, DLC installation or uploads are performed. Read outcomes are local observations; overlay/screenshot dispatch is not rendering or saved-file acceptance.\n\nCode: borrow IForgeRichPresence and IForgePlatformClient from the current God host. Dispose the presence publication on your owner's main-thread shutdown. Do not construct another Steam session. Native account, graphics and another-device acceptance remain separate.";
        /// <summary>Evaluates actual authoring controls before any publication or client action.</summary>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var item in targets)
            {
                string issue = item is SteamPresenceDefinition definition ? definition.ConfigurationIssue() : item is SteamPresenceBinding presence ? presence.ConfigurationIssue() : ((SteamClientBinding)item).ConfigurationIssue();
                yield return SteamAuthoringRules.Binding(item, issue, item is SteamClientBinding ? "Client controls" : item is SteamPresenceDefinition ? "Presence fields" : "Presence");
            }
        }
    }
    /// <summary>Themed inspector for reusable presence assets.</summary>
    [CustomEditor(typeof(SteamPresenceDefinition)), CanEditMultipleObjects]
    internal sealed class SteamPresenceDefinitionInspector : SteamClientInspector { }
    /// <summary>Themed inspector for explicit presence publication and release.</summary>
    [CustomEditor(typeof(SteamPresenceBinding))]
    internal sealed class SteamPresenceBindingInspector : SteamClientInspector { }
    /// <summary>Themed inspector for bounded observations and client requests.</summary>
    [CustomEditor(typeof(SteamClientBinding))]
    internal sealed class SteamClientBindingInspector : SteamClientInspector { }
}
