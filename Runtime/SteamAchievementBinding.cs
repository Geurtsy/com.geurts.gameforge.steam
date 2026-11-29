// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.Steam
{
    /// <summary>No-code achievement trigger. A deliberate UnityEvent awaits server storage before firing Acknowledged.</summary>
    [AddComponentMenu("Geurts Game Forge/Steam/Achievement Binding")]
    public sealed class SteamAchievementBinding : MonoBehaviour
    {
        [ForgeSection("Achievement"), BoxGroup("Achievement/Values", false), Tooltip("Exact published Steamworks achievement API name. Preserve its case; this component does not create achievements in Steamworks.")]
        public string apiName = "ACH_FIRST_GOAL";
        [ForgeSection("Events"), BoxGroup("Events/Values", false), Tooltip("Fires only after Steam acknowledges stats storage, while this component is still enabled.")]
        public UnityEvent acknowledged = new UnityEvent();
        [ForgeSection("Events"), BoxGroup("Events/Values", false), Tooltip("Actual outcome and next action. An unavailable session never fires Acknowledged.")]
        public UnityEvent<string> result = new UnityEvent<string>();
        private bool _busy;
        private int _generation;
        /// <summary>Checks authored fields without activating Steam.</summary>
        /// <returns>An actionable finding, or null.</returns>
        public string ConfigurationIssue() => SteamServices.ValidApiName(apiName) ? null : "Choose the exact published achievement API name (letters, digits or underscores, at most 128).";
        /// <summary>Explicit UnityEvent entry point. Unlocks this achievement and awaits one server-storage acknowledgement.</summary>
        public async void UnlockAndCommit()
        {
            if (!isActiveAndEnabled) return;
            if (_busy) { result.Invoke("An achievement request is pending."); return; }
            string issue = ConfigurationIssue();
            if (issue != null) { result.Invoke(issue); return; }
            if (BrickHost.Current?.TryGet<IForgeAchievements>(out var service) != true) { result.Invoke("No achievement provider is available. Local gameplay can continue."); return; }
            _busy = true; int generation = _generation;
            try
            {
                var change = service.Unlock(apiName);
                var outcome = change.Status == FORGE_PLATFORM_OPERATION.LOCAL_CHANGE ? await service.CommitAsync() : change;
                if (!this || !isActiveAndEnabled || generation != _generation) return;
                result.Invoke(outcome.Status + ": " + outcome.Message); if (outcome.Succeeded) acknowledged.Invoke();
            }
            catch (Exception error) { if (this && isActiveAndEnabled && generation == _generation) result.Invoke("Achievement request failed: " + error.Message); }
            finally { _busy = false; }
        }
        /// <summary>Invalidates the visible result generation when the achievement binding is disabled.</summary>
        private void OnDisable() { _generation++; }
    }
}
