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
    internal sealed partial class SteamworksBackend : ISteamBackend, ISteamServicesBackend, ISteamLaunchBackend
    {
        private readonly List<IDisposable> _callbacks = new List<IDisposable>();
        private bool _owned, _disposed;
        private float _nextObservation;
        private uint _appId;
        public event Action<SteamObservation> ObservationChanged;
        public event Action<bool> OverlayChanged;
        /// <summary>Initializes in the selected development/customer context and retains owned callbacks after success.</summary>
        /// <param name="expectedAppId">Expected explicit development or real customer AppID.</param>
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
            _appId = expectedAppId;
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
        public bool RestartIfNecessary(uint appId)
        {
            if (_owned || _disposed || UnityEngine.Application.isEditor || appId == 0 || appId == 480) throw new InvalidOperationException("Customer restart requires an inactive standalone adapter and a real game AppID.");
            return SteamAPI.RestartAppIfNecessary(new AppId_t(appId));
        }
        private void RequireSession() { if (!_owned || _disposed) throw new InvalidOperationException("This adapter has no owned native session."); }
        public string CurrentUserId { get { RequireSession(); var id = SteamUser.GetSteamID(); return id.IsValid() ? id.m_SteamID.ToString(CultureInfo.InvariantCulture) : null; } }
        public bool Connected { get { RequireSession(); return SteamUser.BLoggedOn(); } }
        public bool GetAchievement(string name, out bool unlocked) { RequireSession(); return SteamUserStats.GetAchievement(name, out unlocked); }
        public bool Unlock(string name) { RequireSession(); return SteamUserStats.SetAchievement(name); }
        public bool GetInteger(string name, out int value) { RequireSession(); return SteamUserStats.GetStat(name, out value); }
        public bool GetNumber(string name, out float value) { RequireSession(); return SteamUserStats.GetStat(name, out value); }
        public bool SetInteger(string name, int value) { RequireSession(); return SteamUserStats.SetStat(name, value); }
        public bool SetNumber(string name, float value) { RequireSession(); return SteamUserStats.SetStat(name, value); }
        public bool CloudEnabled(out ulong availableBytes)
        {
            RequireSession(); availableBytes = 0;
            return SteamRemoteStorage.IsCloudEnabledForAccount() && SteamRemoteStorage.IsCloudEnabledForApp() && SteamRemoteStorage.GetQuota(out _, out availableBytes);
        }
        public SteamCloudFile InspectFile(string name)
        {
            RequireSession();
            return SteamRemoteStorage.FileExists(name) ? new SteamCloudFile(SteamRemoteStorage.GetFileSize(name), SteamRemoteStorage.GetFileTimestamp(name)) : new SteamCloudFile(-1, 0);
        }
        public IDisposable BeginStore(Action<SteamNativeCompletion> complete)
        {
            RequireSession();
            var callback = Own(Callback<UserStatsStored_t>.Create(value => { if (value.m_nGameID == _appId) complete(new SteamNativeCompletion(value.m_eResult == EResult.k_EResultOK, "Steam stats storage: " + value.m_eResult)); }));
            try { if (!SteamUserStats.StoreStats()) { callback.Dispose(); complete(new SteamNativeCompletion(false, "Steam refused StoreStats. Check published stats and rate limits; no server acknowledgement.")); } }
            catch { callback.Dispose(); throw; }
            return callback;
        }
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
        private IDisposable Own(IDisposable callback)
        {
            var owned = new Registration(this, callback); _callbacks.Add(owned); return owned;
        }
        private sealed class Registration : IDisposable
        {
            private readonly SteamworksBackend _owner;
            private IDisposable _callback;
            internal Registration(SteamworksBackend owner, IDisposable callback) { _owner = owner; _callback = callback; }
            public void Dispose() { var callback = _callback; if (callback == null) return; _callback = null; _owner._callbacks.Remove(this); callback.Dispose(); }
        }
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
            var callbacks = _callbacks.ToArray();
            for (int index = callbacks.Length - 1; index >= 0; index--) try { callbacks[index].Dispose(); } catch (Exception error) { failures.Add(error); }
            _callbacks.Clear();
            if (_owned) { _owned = false; try { SteamAPI.Shutdown(); } catch (Exception error) { failures.Add(error); } }
            if (failures.Count > 0) throw new AggregateException("Steam callback/native cleanup failed.", failures);
        }
    }
}
