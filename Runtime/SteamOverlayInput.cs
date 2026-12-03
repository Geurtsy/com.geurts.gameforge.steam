// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Steam
{
    /// <summary>Opt-in overlay cooperation for explicitly authored gameplay maps. No pause, audio or UI policy is imposed.</summary>
    [AddComponentMenu("Geurts Game Forge/Steam Overlay Input")]
    public sealed class SteamOverlayInput : MonoBehaviour
    {
        [ForgeSection("Overlay input"), BoxGroup("Overlay input/Maps", false), Required, Tooltip("The authored Input Action Asset containing the gameplay maps to suspend.")]
        public InputActionAsset actions;
        [ForgeSection("Overlay input"), BoxGroup("Overlay input/Maps", false), ValidateInput(nameof(HasValidGameplayMaps), "Select existing gameplay map names from the authored Input Action Asset."), Tooltip("Exact map names to suspend only while the Steam overlay is active. Leave UI maps out.")]
        public string[] gameplayMaps = Array.Empty<string>();
        [ForgeSection("Help", false, 100), ShowInInspector, DisplayAsString(false), HideLabel, Tooltip("Setup and recovery for this optional authored input connection.")]
        private string Help => "Assign an Input Action Asset, then list the exact gameplay map names to suspend while the Steam overlay is active. Leave UI maps out unless you deliberately want them suspended. This component imposes no pause or audio policy. Shared leases preserve other owners' suspensions and release this owner's suspension when the overlay closes, its provider disappears or this component disables. Invalid references suspend nothing; correct the inline findings. A native Steam overlay requires separate standalone acceptance. Local development works without native Steam.";
        private BrickRegistry _registry;
        private Action _unsubscribe, _capabilityUnsubscribe;
        private ForgeInputSuspensionLease _lease;
        /// <summary>Observes registry lifecycle changes and connects an already-running provider.</summary>
        private void OnEnable()
        {
            BrickHost.CurrentChanged += Rebind;
            Rebind();
        }

        /// <summary>Releases stale registry and input ownership before connecting to the current registry.</summary>
        private void Rebind()
        {
            if (!isActiveAndEnabled || _registry == BrickHost.Current) return;

            Disconnect();
            try { Release(); }
            finally { Connect(); }
        }
        /// <summary>Subscribes to Steam overlay and provider lifetime changes through the current registry.</summary>
        private void Connect()
        {
            if (!isActiveAndEnabled || _registry != null) return;
            _registry = BrickHost.Current;
            if (_registry == null) return;
            _unsubscribe = _registry.Subscribe<ForgePlatformOverlayChanged>(Changed);
            _capabilityUnsubscribe = _registry.Subscribe<CapabilityChanged>(change =>
            {
                if (change.Contract != typeof(IForgePlatformStatus)) return;
                if (!change.Available) Release(); else Reconcile();
            });
            Reconcile();
        }
        /// <summary>Applies the cached active Steam overlay state when a provider is available.</summary>
        private void Reconcile()
        {
            if (_registry == null || !_registry.TryGet<IForgePlatformStatus>(out var status)) return;
            var snapshot = status.Snapshot;
            Changed(new ForgePlatformOverlayChanged(snapshot.ProviderId, snapshot.OverlayActive));
        }
        /// <summary>Returns the same passive authoring issue used by runtime admission and the Inspector.</summary>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string ConfigurationIssue()
        {
            if (!actions) return "Assign the Input Action Asset containing the gameplay maps to suspend.";
            if (gameplayMaps == null || gameplayMaps.Length == 0) return "Select at least one gameplay map; leave UI maps out unless deliberately selected.";
            foreach (string name in gameplayMaps)
                if (string.IsNullOrWhiteSpace(name) || actions.FindActionMap(name, false) == null) return "Select existing gameplay map names from the authored Input Action Asset: " + (name ?? "<empty>") + ".";
            return "";
        }
        /// <summary>Checks that the authored gameplay maps can be resolved before acquiring a suspension lease.</summary>
        /// <returns>Whether the shared input configuration validator found no issue.</returns>
        private bool HasValidGameplayMaps() => ConfigurationIssue().Length == 0;
        /// <summary>Acquires or releases this component's input suspension in response to Steam overlay state.</summary>
        /// <param name="value">The provider and effective overlay state reported through God.</param>
        private void Changed(ForgePlatformOverlayChanged value)
        {
            if (!isActiveAndEnabled || value.ProviderId != "steam") return;
            if (value.Active != FORGE_PLATFORM_FACT.AVAILABLE) { Release(); return; }
            if (_lease != null || !HasValidGameplayMaps()) return;
            var maps = gameplayMaps.Select(name => actions.FindActionMap(name, true)).ToArray();
            if (maps.Length > 0) _lease = ForgeInputSuspension.Acquire(maps);
        }
        /// <summary>Releases only this component's gameplay map suspension lease.</summary>
        private void Release() { var lease = _lease; _lease = null; lease?.Dispose(); }
        /// <summary>Unsubscribes from the current registry and clears both provider and overlay observers.</summary>
        private void Disconnect() { _unsubscribe?.Invoke(); _unsubscribe = null; _capabilityUnsubscribe?.Invoke(); _capabilityUnsubscribe = null; _registry = null; }
        /// <summary>Releases input and registry ownership when the overlay component is disabled.</summary>
        private void OnDisable()
        {
            BrickHost.CurrentChanged -= Rebind;
            try { Release(); }
            finally { Disconnect(); }
        }
    }
}
