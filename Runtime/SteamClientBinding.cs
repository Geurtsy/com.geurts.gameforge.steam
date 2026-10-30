// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.Steam
{
    /// <summary>No-code explicit client observations, named overlay pages and screenshot requests.</summary>
    [AddComponentMenu("Geurts Game Forge/Steam/Client Utilities Binding")]
    public sealed class SteamClientBinding : MonoBehaviour
    {
        [Tooltip("Named Steam overlay page. Opening it does not pause gameplay or purchase content."), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)] public FORGE_OVERLAY_PAGE overlayPage;
        [Tooltip("Explicit DLC AppID to inspect. The check never purchases, installs or uninstalls DLC."), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)] public string contentApplicationId = "";
        [Tooltip("Maximum immediate friends included in one read-only snapshot, from 1 to 500."), MinValue(1), MaxValue(500), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)] public int maximumFriends = 100;
        [Tooltip("Actual read or request outcome; cache/dispatch acceptance does not establish server delivery or rendered UI."), ForgeSection("Results"), BoxGroup("Results/Values", false)] public UnityEvent<string> result = new UnityEvent<string>();
        [Tooltip("Successful DLC observation only; false means not observed as subscribed and installed."), ForgeSection("Results"), BoxGroup("Results/Values", false)] public UnityEvent<bool> contentInstalled = new UnityEvent<bool>();
        [ShowInInspector, ReadOnly, ForgeSection("Results"), BoxGroup("Results/Values", false), MultiLineProperty] public string LastMessage { get; private set; } = "No client action requested.";
        /// <summary>Validates controls without touching Steam.</summary>
        public string ConfigurationIssue() => !Enum.IsDefined(typeof(FORGE_OVERLAY_PAGE), overlayPage) || maximumFriends < 1 || maximumFriends > 500 ? "Choose a supported overlay page and a friend count from 1 to 500." : null;
        /// <summary>Reads current application identity, language, build and local subscription observations.</summary>
        [Button("Read application information"), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)]
        public void ReadApplication() => Invoke(service => { var read = service.GetApplication(); return read.Result.Succeeded ? "App " + read.Value.ApplicationId + " · language " + read.Value.Language + " · build " + read.Value.BuildId + " · subscribed " + read.Value.Subscribed + " · family shared " + read.Value.FamilyShared : read.Result.Status + ": " + read.Result.Message; });
        /// <summary>Reads a bounded friend snapshot; no messages or invitations are sent.</summary>
        [Button("Read friends"), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)]
        public void ReadFriends() => Invoke(service => { var read = service.GetFriends(maximumFriends); return read.Result.Succeeded ? "Observed " + read.Value.Count + " friends (limit " + maximumFriends + "):\n" + string.Join("\n", read.Value.Select(friend => friend.Identity.DisplayName + " · " + friend.State)) : read.Result.Status + ": " + read.Result.Message; });
        /// <summary>Checks the configured DLC without performing a commerce operation.</summary>
        [Button("Check DLC installed"), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)]
        public void CheckContent() => Invoke(service => { var read = service.IsContentInstalled(contentApplicationId); if (read.Result.Succeeded) contentInstalled.Invoke(read.Value); return read.Result.Status + ": " + (read.Result.Succeeded ? "DLC installed: " + read.Value : read.Result.Message); });
        /// <summary>Requests the selected overlay page; game input/pause choices remain game-owned.</summary>
        [Button("Open selected overlay page"), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)]
        public void OpenOverlay() => Invoke(service => { var outcome = service.OpenOverlay(overlayPage); return outcome.Status + ": " + outcome.Message; });
        /// <summary>Explicitly requests a Steam screenshot; does not claim that a file was saved or uploaded.</summary>
        [Button("Request Steam screenshot"), ForgeSection("Client controls"), BoxGroup("Client controls/Values", false)]
        public void RequestScreenshot() => Invoke(service => { var outcome = service.RequestScreenshot(); return outcome.Status + ": " + outcome.Message; });
        /// <summary>Routes controls to the same optional public service as custom code, retaining visible failures.</summary>
        private void Invoke(Func<IForgePlatformClient, string> action)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { LastMessage = "Client controls require Play/player use."; return; }
            if (BrickHost.Current?.TryGet<IForgePlatformClient>(out var service) != true) { LastMessage = "No optional platform client provider is available."; return; }
            try { LastMessage = action(service); result.Invoke(LastMessage); } catch (Exception error) { LastMessage = "Client action or listener failed: " + error.Message; }
        }
    }
}
