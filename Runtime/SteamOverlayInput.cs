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
        private BrickRegistry _registry;
        private Action _unsubscribe, _capabilityUnsubscribe;
        private ForgeInputSuspensionLease _lease;
        private void OnEnable() => Connect();
        private void Update() { if (_registry != BrickHost.Current) { Release(); Disconnect(); Connect(); } }
        private void Connect()
        {
            _registry = BrickHost.Current; if (_registry == null) return;
            _unsubscribe = _registry.Subscribe<ForgePlatformOverlayChanged>(Changed);
            _capabilityUnsubscribe = _registry.Subscribe<CapabilityChanged>(change =>
            {
                if (change.Contract != typeof(IForgePlatformStatus)) return;
                if (!change.Available) Release(); else Reconcile();
            });
            Reconcile();
        }
        private void Reconcile()
        {
            if (_registry.TryGet<IForgePlatformStatus>(out var status) && status.Snapshot.ProviderId == "steam")
                Changed(new ForgePlatformOverlayChanged("steam", status.Snapshot.OverlayActive));
        }
        private bool HasValidGameplayMaps() => actions && gameplayMaps != null && gameplayMaps.All(name => !string.IsNullOrWhiteSpace(name) && actions.FindActionMap(name, false) != null);
        private void Changed(ForgePlatformOverlayChanged value)
        {
            if (value.ProviderId != "steam") return;
            if (value.Active != FORGE_PLATFORM_FACT.AVAILABLE) { Release(); return; }
            if (_lease != null || !HasValidGameplayMaps()) return;
            var maps = gameplayMaps.Select(name => actions.FindActionMap(name, true)).ToArray();
            if (maps.Length > 0) _lease = ForgeInputSuspension.Acquire(maps);
        }
        private void Release() { var lease = _lease; _lease = null; lease?.Dispose(); }
        private void Disconnect() { _unsubscribe?.Invoke(); _unsubscribe = null; _capabilityUnsubscribe?.Invoke(); _capabilityUnsubscribe = null; _registry = null; }
        private void OnDisable() { try { Release(); } finally { Disconnect(); } }
    }
}
