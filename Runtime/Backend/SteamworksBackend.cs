// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using Geurts.GameForge.God;
using Steamworks;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Steam.Backend
{
    /// <summary>Conditional pinned backend factory. Constructing it does not initialize or load native Steam.</summary>
    [Preserve]
    public sealed class SteamworksBackendFactory : ISteamBackendFactory
    {
        /// <summary>Creates an inactive owned adapter.</summary>
        /// <returns>The adapter, to be started and disposed by one Forge session.</returns>
        public ISteamBackend Create() => new SteamworksBackend();
    }
    internal sealed class SteamworksBackend : ISteamBackend
    {
        private readonly List<IDisposable> _callbacks = new List<IDisposable>();
        private bool _owned, _disposed;
        private float _nextObservation;
        public event Action<SteamObservation> ObservationChanged;
        public event Action<bool> OverlayChanged;
        /// <summary>Initializes in the selected development context and retains owned callbacks after success.</summary>
        /// <param name="expectedAppId">Expected explicit development App ID.</param>
        /// <returns>The actual native observations.</returns>
        public SteamObservation Start(uint expectedAppId)
        {
            if (_owned || _disposed) throw new InvalidOperationException("This adapter cannot be started twice.");
#if UNITY_EDITOR
            var source = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SteamAPI).Assembly);
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating || UnityEditor.EditorUtility.scriptCompilationFailed ||
                source?.source != UnityEditor.PackageManager.PackageSource.Git || source.git?.hash != SteamCompatibility.Commit || source.version != SteamCompatibility.Version)
                throw new InvalidOperationException("The current Editor wrapper source/compilation differs from the tested pin. Reconcile and inspect local preparation before a fresh native test.");
#endif
            if (!Packsize.Test()) throw new InvalidOperationException("Steamworks.NET managed packing is incompatible with this process.");
            var result = SteamAPI.InitEx(out string error);
            if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK) throw new InvalidOperationException("Steam initialization failed (" + result + "): " + error + ". Verify client, App ID launch context, OS user and entitlement; no specific account cause is inferred.");
            _owned = true;
            if (SteamUtils.GetAppID().m_AppId != expectedAppId) throw new InvalidOperationException("Observed Steam App ID differs from the explicitly saved development App ID. Correct the launch context and start a fresh process.");
            _callbacks.Add(Callback<GameOverlayActivated_t>.Create(value => OverlayChanged?.Invoke(value.m_bActive != 0)));
            _callbacks.Add(Callback<SteamServersConnected_t>.Create(value => Refresh()));
            _callbacks.Add(Callback<SteamServersDisconnected_t>.Create(value => Refresh()));
            _callbacks.Add(Callback<PersonaStateChange_t>.Create(value => Refresh()));
            return Read();
        }
        private SteamObservation Read()
        {
            var id = SteamUser.GetSteamID();
            return new SteamObservation(id.IsValid() ? new ForgePlatformIdentity("steam", id.m_SteamID.ToString(CultureInfo.InvariantCulture), SteamFriends.GetPersonaName()) : null,
                SteamUser.BLoggedOn(), SteamUtils.IsOverlayEnabled());
        }
        private void Refresh() { if (_owned && !_disposed) ObservationChanged?.Invoke(Read()); }
        /// <summary>Pumps owned callbacks every eligible frame and refreshes connectivity at bounded intervals.</summary>
        public void Pump()
        {
            if (!_owned || _disposed) return;
            SteamAPI.RunCallbacks();
            if (UnityEngine.Time.unscaledTime >= _nextObservation) { _nextObservation = UnityEngine.Time.unscaledTime + 1f; Refresh(); }
        }
        /// <summary>Detaches every callback and shuts down only a successfully initialized owned session.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            var failures = new List<Exception>();
            for (int index = _callbacks.Count - 1; index >= 0; index--) try { _callbacks[index].Dispose(); } catch (Exception error) { failures.Add(error); }
            _callbacks.Clear();
            if (_owned) { _owned = false; try { SteamAPI.Shutdown(); } catch (Exception error) { failures.Add(error); } }
            if (failures.Count > 0) throw new AggregateException("Steam callback/native cleanup failed.", failures);
        }
    }
}
