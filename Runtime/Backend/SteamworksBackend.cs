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
    /// <summary>Owns a reviewed Steamworks.NET session lease and the native callback registrations used by platform services.</summary>
    internal sealed class SteamworksBackend : ISteamBackend, ISteamServicesBackend, ISteamLaunchBackend, ISteamSharedNativeBackend
    {
        private readonly List<IDisposable> _callbacks = new List<IDisposable>();
        private bool _owned, _disposed;
        private float _nextObservation;
        private uint _appId;
        private ForgeNativeSessionLease _lease;
        private SteamNativeSource _pendingSource;
        public event Action<SteamObservation> ObservationChanged;
        public event Action<bool> OverlayChanged;
        public event Action<string> NativeSessionWithdrawn;
        /// <summary>Initializes in the selected development/customer context and retains owned callbacks after success.</summary>
        /// <param name="expectedAppId">Expected explicit development or real customer AppID.</param>
        /// <returns>The actual native observations.</returns>
        public SteamObservation Start(uint expectedAppId)
        {
            if (_owned || _disposed) throw new InvalidOperationException("This adapter cannot be started twice.");
#if UNITY_EDITOR
            var wrapper = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SteamAPI).Assembly);
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating || UnityEditor.EditorUtility.scriptCompilationFailed ||
                wrapper?.source != UnityEditor.PackageManager.PackageSource.Git || wrapper.git?.hash != SteamCompatibility.Commit || wrapper.version != SteamCompatibility.Version)
                throw new InvalidOperationException("The current Editor wrapper source/compilation differs from the tested pin. Reconcile and inspect local preparation before a fresh native test.");
#endif
            if (expectedAppId == 0) throw new InvalidOperationException("An explicit Steam AppID is required.");
            var registry = ForgeNativeSessions.RequireRegistry();
            if (_lease == null && !registry.TryAcquire("steam", expectedAppId.ToString(CultureInfo.InvariantCulture), out _lease))
            {
                _pendingSource = new SteamNativeSource();
                _lease = registry.Reserve("com.geurts.gameforge.steam", "steam", expectedAppId.ToString(CultureInfo.InvariantCulture), _pendingSource);
            }
            if (_pendingSource != null)
            {
                try { _pendingSource.Start(expectedAppId); _lease.Activate(); _pendingSource = null; }
                catch { _lease.Dispose(); _lease = null; throw; }
            }
            if (!_lease.Available || _lease.Context.ApplicationId != expectedAppId.ToString(CultureInfo.InvariantCulture)) throw new InvalidOperationException("The reserved native launch context is no longer available or differs from the requested AppID.");
            _owned = true; _appId = expectedAppId;
            _lease.Own(new CallbackLifetime(this));
            _callbacks.Add(Callback<GameOverlayActivated_t>.Create(value => OverlayChanged?.Invoke(value.m_bActive != 0)));
            _callbacks.Add(Callback<SteamServersConnected_t>.Create(value => Refresh()));
            _callbacks.Add(Callback<SteamServersDisconnected_t>.Create(value => Refresh()));
            _callbacks.Add(Callback<PersonaStateChange_t>.Create(value => Refresh()));
            return Read();
        }
        /// <summary>Reads the connected account identity, login state and overlay availability from the owned Steam session.</summary>
        /// <returns>The observed platform facts for the current session.</returns>
        private SteamObservation Read()
        {
            var id = SteamUser.GetSteamID();
            return new SteamObservation(id.IsValid() ? new ForgePlatformIdentity("steam", id.m_SteamID.ToString(CultureInfo.InvariantCulture), SteamFriends.GetPersonaName()) : null,
                SteamUser.BLoggedOn(), SteamUtils.IsOverlayEnabled());
        }
        /// <summary>Publishes newly observed platform facts while this backend owns an active session.</summary>
        private void Refresh() { if (_owned && !_disposed) ObservationChanged?.Invoke(Read()); }
        /// <summary>Applies the explicitly selected customer restart policy before initialization.</summary>
        /// <param name="appId">The real game AppID for the inactive Windows customer player.</param>
        /// <returns>Whether Steam requested that this process exit after relaunch.</returns>
        public bool RestartIfNecessary(uint appId)
        {
            if (_owned || _disposed || _lease != null || UnityEngine.Application.isEditor || appId == 0 || appId == 480) throw new InvalidOperationException("Customer restart requires an inactive standalone adapter and a real game AppID.");
            var registry = ForgeNativeSessions.RequireRegistry();
            if (registry.TryAcquire("steam", appId.ToString(CultureInfo.InvariantCulture), out _lease)) return false;
            _pendingSource = new SteamNativeSource();
            _lease = registry.Reserve("com.geurts.gameforge.steam", "steam", appId.ToString(CultureInfo.InvariantCulture), _pendingSource);
            _pendingSource.Prepare();
            return SteamAPI.RestartAppIfNecessary(new AppId_t(appId));
        }
        /// <summary>Rejects native service calls after the active session lease has been withdrawn.</summary>
        private void RequireSession() { if (!_owned || _disposed || _lease?.Available != true) throw new InvalidOperationException(_lease?.Reason ?? "This adapter has no active native lease."); }
        public string CurrentUserId { get { RequireSession(); var id = SteamUser.GetSteamID(); return id.IsValid() ? id.m_SteamID.ToString(CultureInfo.InvariantCulture) : null; } }
        public bool Connected { get { RequireSession(); return SteamUser.BLoggedOn(); } }
        /// <summary>Reads an achievement's current Steam cache state.</summary>
        /// <param name="name">The published achievement API name.</param>
        /// <param name="unlocked">Receives the cached unlocked state.</param>
        /// <returns>Whether Steam returned an achievement value.</returns>
        public bool GetAchievement(string name, out bool unlocked) { RequireSession(); return SteamUserStats.GetAchievement(name, out unlocked); }
        /// <summary>Sets an achievement in the current user's local Steam cache.</summary>
        /// <param name="name">The published achievement API name.</param>
        /// <returns>Whether the cache accepted the change.</returns>
        public bool Unlock(string name) { RequireSession(); return SteamUserStats.SetAchievement(name); }
        /// <summary>Reads an integer stat from the current user's Steam cache.</summary>
        /// <param name="name">The published integer stat name.</param>
        /// <param name="value">Receives the cached statistic.</param>
        /// <returns>Whether Steam returned an integer.</returns>
        public bool GetInteger(string name, out int value) { RequireSession(); return SteamUserStats.GetStat(name, out value); }
        /// <summary>Reads a floating-point stat from the current user's Steam cache.</summary>
        /// <param name="name">The published floating-point stat name.</param>
        /// <param name="value">Receives the cached statistic.</param>
        /// <returns>Whether Steam returned a number.</returns>
        public bool GetNumber(string name, out float value) { RequireSession(); return SteamUserStats.GetStat(name, out value); }
        /// <summary>Sets an integer stat in the current user's local cache.</summary>
        /// <param name="name">The published integer stat name.</param>
        /// <param name="value">The authored integer value to set.</param>
        /// <returns>Whether Steam accepted the cache change.</returns>
        public bool SetInteger(string name, int value) { RequireSession(); return SteamUserStats.SetStat(name, value); }
        /// <summary>Sets a floating-point stat in the current user's local cache.</summary>
        /// <param name="name">The published floating-point stat name.</param>
        /// <param name="value">The validated number to set.</param>
        /// <returns>Whether Steam accepted the cache change.</returns>
        public bool SetNumber(string name, float value) { RequireSession(); return SteamUserStats.SetStat(name, value); }
        /// <summary>Checks both cloud opt-ins and reads the currently available Remote Storage quota.</summary>
        /// <param name="availableBytes">Receives quota available for this account and app.</param>
        /// <returns>Whether both opt-ins and quota evidence are available.</returns>
        public bool CloudEnabled(out ulong availableBytes)
        {
            RequireSession(); availableBytes = 0;
            return SteamRemoteStorage.IsCloudEnabledForAccount() && SteamRemoteStorage.IsCloudEnabledForApp() && SteamRemoteStorage.GetQuota(out _, out availableBytes);
        }
        /// <summary>Reads local file existence, byte length and timestamp without starting a transfer.</summary>
        /// <param name="name">The service-scoped native Remote Storage file name.</param>
        /// <returns>The cached file facts, with a negative length for a missing file.</returns>
        public SteamCloudFile InspectFile(string name)
        {
            RequireSession();
            return SteamRemoteStorage.FileExists(name) ? new SteamCloudFile(SteamRemoteStorage.GetFileSize(name), SteamRemoteStorage.GetFileTimestamp(name)) : new SteamCloudFile(-1, 0);
        }
        /// <summary>Registers the current AppID's store result and dispatches the explicit stats commit.</summary>
        /// <param name="complete">The service callback observing the native store result.</param>
        /// <returns>The owned registration that can be withdrawn on timeout or shutdown.</returns>
        public IDisposable BeginStore(Action<SteamNativeCompletion> complete)
        {
            RequireSession();
            var callback = Own(Callback<UserStatsStored_t>.Create(value => { if (value.m_nGameID == _appId) complete(new SteamNativeCompletion(value.m_eResult == EResult.k_EResultOK, "Steam stats storage: " + value.m_eResult)); }));
            try { if (!SteamUserStats.StoreStats()) { callback.Dispose(); complete(new SteamNativeCompletion(false, "Steam refused StoreStats. Check published stats and rate limits; no server acknowledgement.")); } }
            catch { callback.Dispose(); throw; }
            return callback;
        }
        /// <summary>Dispatches a bounded cache read and verifies the returned offset, length and payload status.</summary>
        /// <param name="name">The scoped native Remote Storage file name.</param>
        /// <param name="length">The expected read length in bytes.</param>
        /// <param name="complete">The service callback receiving the recorded outcome.</param>
        /// <returns>The owned native call-result registration.</returns>
        public IDisposable BeginRead(string name, int length, Action<SteamNativeCompletion> complete)
        {
            RequireSession();
            var result = CallResult<RemoteStorageFileReadAsyncComplete_t>.Create((value, failed) =>
            {
                if (failed || value.m_eResult != EResult.k_EResultOK || value.m_cubRead != length || value.m_nOffset != 0) { complete(new SteamNativeCompletion(false, "Steam async read failed: " + value.m_eResult + ", I/O failure=" + failed)); return; }
                var buffer = new byte[length];
                bool ok = SteamRemoteStorage.FileReadAsyncComplete(value.m_hFileReadAsync, buffer, (uint)length);
                complete(new SteamNativeCompletion(ok, ok ? "Steam cache read completed." : "Steam refused the completed read buffer.", ok ? buffer : null));
            });
            var owned = Own(result);
            try
            {
                var call = SteamRemoteStorage.FileReadAsync(name, 0, (uint)length);
                if (call == SteamAPICall_t.Invalid) { owned.Dispose(); complete(new SteamNativeCompletion(false, "Steam refused asynchronous cache read.")); } else result.Set(call);
            }
            catch { owned.Dispose(); throw; }
            return owned;
        }
        /// <summary>Dispatches a complete cache write and reports availability of a reliable native result.</summary>
        /// <param name="name">The scoped native Remote Storage file name.</param>
        /// <param name="bytes">The retained payload for the write.</param>
        /// <param name="complete">The service callback receiving the recorded outcome.</param>
        /// <returns>The owned native call-result registration.</returns>
        public IDisposable BeginWrite(string name, byte[] bytes, Action<SteamNativeCompletion> complete)
        {
            RequireSession();
            var result = CallResult<RemoteStorageFileWriteAsyncComplete_t>.Create((value, failed) => complete(new SteamNativeCompletion(!failed && value.m_eResult == EResult.k_EResultOK, "Steam async cache write: " + value.m_eResult + ", I/O failure=" + failed, uncertain: failed)));
            var owned = Own(result);
            try
            {
                var call = SteamRemoteStorage.FileWriteAsync(name, bytes, (uint)bytes.Length);
                if (call == SteamAPICall_t.Invalid) { owned.Dispose(); complete(new SteamNativeCompletion(false, "Steam refused asynchronous cache write. Check byte/file quotas and storage.")); } else result.Set(call);
            }
            catch { owned.Dispose(); throw; }
            return owned;
        }
        /// <summary>Adds a disposable native callback to this backend's cleanup inventory.</summary>
        /// <param name="callback">The callback registration to own.</param>
        /// <returns>A disposable registration that removes itself on release.</returns>
        private IDisposable Own(IDisposable callback)
        {
            var owned = new Registration(this, callback); _callbacks.Add(owned); return owned;
        }
        /// <summary>Tracks one native callback and withdraws it from the owning backend on disposal.</summary>
        private sealed class Registration : IDisposable
        {
            private readonly SteamworksBackend _owner;
            private IDisposable _callback;
            /// <summary>Records the backend and the exact callback this token owns.</summary>
            /// <param name="owner">The backend that tracks the registration.</param>
            /// <param name="callback">The native registration released by this token.</param>
            internal Registration(SteamworksBackend owner, IDisposable callback) { _owner = owner; _callback = callback; }
            /// <summary>Releases this owned callback once and removes its tracking entry before disposing it.</summary>
            public void Dispose() { var callback = _callback; if (callback == null) return; _callback = null; _owner._callbacks.Remove(this); callback.Dispose(); }
        }
        /// <summary>Pumps owned callbacks every eligible frame and refreshes connectivity at bounded intervals.</summary>
        public void Pump()
        {
            if (_disposed) return;
            RequireSession(); _lease.Pump(UnityEngine.Time.frameCount); RequireSession();
            if (UnityEngine.Time.unscaledTime >= _nextObservation) { _nextObservation = UnityEngine.Time.unscaledTime + 1f; Refresh(); }
        }
        /// <summary>Detaches every callback and shuts down only a successfully initialized owned session.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            var failures = new List<Exception>();
            try { CloseCallbacks(); } catch (Exception error) { failures.Add(error); }
            try { _lease?.Dispose(); } catch (Exception error) { failures.Add(error); }
            _lease = null; _pendingSource = null; _owned = false;
            if (failures.Count > 0) throw new AggregateException("Steam callback/native cleanup failed.", failures);
        }
        /// <summary>Releases registrations while native Steam is still alive, including provider withdrawal.</summary>
        private void CloseCallbacks()
        {
            var failures = new List<Exception>(); var callbacks = _callbacks.ToArray();
            for (int index = callbacks.Length - 1; index >= 0; index--) try { callbacks[index].Dispose(); } catch (Exception error) { failures.Add(error); }
            _callbacks.Clear(); _owned = false;
            if (failures.Count > 0) throw new AggregateException("Steam callback cleanup failed.", failures);
        }
        /// <summary>Binds this adapter's callbacks to the shared native lifetime.</summary>
        private sealed class CallbackLifetime : IDisposable
        {
            private SteamworksBackend _backend;
            /// <summary>Retains the owning adapter until withdrawal.</summary>
            internal CallbackLifetime(SteamworksBackend backend) { _backend = backend; }
            /// <summary>Detaches every SDK registration before the native owner shuts down.</summary>
            public void Dispose()
            {
                var backend = _backend; _backend = null; if (backend == null) return;
                try { backend.CloseCallbacks(); }
                finally { backend.NativeSessionWithdrawn?.Invoke(backend._lease?.Reason ?? "The shared native owner stopped."); }
            }
        }
    }
}
