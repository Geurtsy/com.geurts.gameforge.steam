// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.Steam
{
    /// <summary>Authored absolute stat setters and an explicit commit trigger. Game events choose when to store.</summary>
    [AddComponentMenu("Geurts Game Forge/Steam/Stat Binding")]
    public sealed class SteamStatBinding : MonoBehaviour
    {
        [ForgeSection("Stat"), BoxGroup("Stat/Values", false), Tooltip("Exact published Steamworks stat API name. Choose the setter matching its dashboard type and constraints.")]
        public string apiName = "STAT_SCORE";
        [ForgeSection("Events"), BoxGroup("Events/Values", false), Tooltip("Actual cache-change or storage result. Setters report LOCAL_CHANGE, not server acknowledgement.")]
        public UnityEvent<string> result = new UnityEvent<string>();
        private int _generation;
        /// <summary>Checks this authored API name without calling Steam.</summary>
        /// <returns>An actionable finding, or null.</returns>
        public string ConfigurationIssue() => SteamServices.ValidApiName(apiName) ? null : "Choose a published stat API name (letters, digits or underscores, at most 128).";
        /// <summary>Resolves the neutral stats provider after checking the authored API name.</summary>
        /// <returns>The provider if available, otherwise null after reporting the issue.</returns>
        private IForgeAchievements Service()
        {
            string issue = ConfigurationIssue(); if (issue != null) { result.Invoke(issue); return null; }
            if (BrickHost.Current?.TryGet<IForgeAchievements>(out var service) == true) return service;
            result.Invoke("No stats provider is available. Local gameplay can continue."); return null;
        }
        /// <summary>Sets the absolute integer cache value from a deliberate UnityEvent.</summary>
        /// <param name="value">Game-owned absolute integer value.</param>
        public void SetInteger(int value) { if (!isActiveAndEnabled) return; var service = Service(); if (service != null) Report(service.SetInteger(apiName, value)); }
        /// <summary>Sets the absolute finite numeric cache value from a deliberate UnityEvent.</summary>
        /// <param name="value">Game-owned absolute floating-point value.</param>
        public void SetNumber(float value) { if (!isActiveAndEnabled) return; var service = Service(); if (service != null) Report(service.SetNumber(apiName, value)); }
        /// <summary>Awaits explicit stats storage. Call at meaningful game milestones, respecting Steam rate limits.</summary>
        public async void Commit()
        {
            if (!isActiveAndEnabled) return; var service = Service(); if (service == null) return; int generation = _generation;
            try { var outcome = await service.CommitAsync(); if (this && isActiveAndEnabled && generation == _generation) Report(outcome); }
            catch (Exception error) { if (this && isActiveAndEnabled && generation == _generation) result.Invoke("Stats request failed: " + error.Message); }
        }
        /// <summary>Publishes the operation status and message on the authored result event.</summary>
        /// <param name="outcome">The stats result to report.</param>
        private void Report(ForgePlatformResult outcome) => result.Invoke(outcome.Status + ": " + outcome.Message);
        /// <summary>Invalidates outstanding asynchronous results when the binding is disabled.</summary>
        private void OnDisable() { _generation++; }
    }
}
