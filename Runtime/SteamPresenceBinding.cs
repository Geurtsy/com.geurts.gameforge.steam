// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.Steam
{
    /// <summary>Explicit no-code publication of a referenced presence definition with owned cleanup on disable.</summary>
    [AddComponentMenu("Geurts Game Forge/Steam/Rich Presence Binding")]
    public sealed class SteamPresenceBinding : MonoBehaviour
    {
        [SerializeField, Tooltip("Game-authored presence definition; publication is explicit, never inferred from scene names."), Required, ForgeSection("Presence"), BoxGroup("Presence/Values", false)]
        private SteamPresenceDefinition _definition;
        [SerializeField, Tooltip("Actual cache outcome or failure; never certifies friends' displayed status."), ForgeSection("Results"), BoxGroup("Results/Values", false)]
        private UnityEvent<string> _result = new UnityEvent<string>();
        private ForgePresencePublication _publication;
        [ShowInInspector, ReadOnly, ForgeSection("Results"), BoxGroup("Results/Values", false)]
        public string LastMessage { get; private set; } = "No presence published.";
        /// <summary>Validates the typed definition reference without publishing anything.</summary>
        public string ConfigurationIssue() => !_definition ? "Assign an authored Presence Definition." : _definition.ConfigurationIssue();
        /// <summary>Sets an explicit definition without publishing it; release existing presence before changing definitions.</summary>
        public void SetDefinition(SteamPresenceDefinition definition) { Release(); _definition = definition; }
        /// <summary>Publishes the selected fields after releasing this control's previous owned publication.</summary>
        [Button("Publish authored presence"), ForgeSection("Presence"), BoxGroup("Presence/Values", false)]
        public void Publish()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { Report("Presence controls require an active component during Play or in the player."); return; }
            string issue = ConfigurationIssue(); if (issue != null) { Report(issue); return; }
            if (BrickHost.Current?.TryGet<IForgeRichPresence>(out var service) != true) { Report("No optional rich-presence provider is available."); return; }
            try { ReleaseOwned(); _publication = service.Publish(_definition.Fields); Report(_publication.Result.Status + ": " + _publication.Result.Message); }
            catch (Exception error) { Report("Presence publication failed: " + error.Message); }
        }
        /// <summary>Releases only this control's publication; foreign keys and another account are preserved.</summary>
        [Button("Release owned presence"), ForgeSection("Presence"), BoxGroup("Presence/Values", false)]
        public void Release() { try { ReleaseOwned(); Report("Owned presence released; no other writer's fields were cleared."); } catch (Exception error) { Report("Presence cleanup requires attention: " + error.Message); } }
        /// <summary>Disposes the actual provider lease without acquiring another service.</summary>
        private void ReleaseOwned() { var publication = _publication; _publication = null; publication?.Dispose(); }
        /// <summary>Retains status even when a game result listener fails.</summary>
        private void Report(string message) { LastMessage = message; try { _result.Invoke(message); } catch (Exception error) { LastMessage += " Listener failed: " + error.Message; } }
        /// <summary>Releases owned presence when leaving the scene or disabling the component.</summary>
        private void OnDisable() { Release(); }
    }
}
