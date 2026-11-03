// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Globalization;
using Geurts.GameForge.God;
using Steamworks;

namespace Geurts.GameForge.Steam.Backend
{
    /// <summary>Steam-module-owned SDK driver. God arbitrates leases but never initializes this driver.</summary>
    internal sealed class SteamNativeSource : IForgeNativeSessionSource
    {
        private IDisposable _guard;
        private bool _initialized, _disposed;
        private uint _observedApplication;
        private ulong _observedAccount;
        public ForgeNativeSessionContext Context { get; private set; }
        /// <summary>Initializes once after its shared ownership reservation has succeeded.</summary>
        internal void Start(uint appId)
        {
            Prepare();
            if (!Packsize.Test()) throw new InvalidOperationException("Steamworks.NET managed packing is incompatible with this process.");
            var result = SteamAPI.InitEx(out string error);
            if (result != ESteamAPIInitResult.k_ESteamAPIInitResult_OK) throw new InvalidOperationException("Steam initialization failed (" + result + "): " + error);
            _initialized = true; Observe();
            if (Context.ApplicationId != appId.ToString(CultureInfo.InvariantCulture)) throw new InvalidOperationException("Observed Steam AppID differs from the configured launch context.");
        }
        /// <summary>Acquires the native-attempt guard after reservation, before customer restart or initialization.</summary>
        internal void Prepare()
        {
            if (_disposed || _initialized) throw new InvalidOperationException("The native driver cannot begin another launch attempt.");
            _guard ??= SteamProcessGuard.Acquire();
        }
        /// <summary>Refreshes cached native facts for managed sharing.</summary>
        private void Observe()
        {
            var id = SteamUser.GetSteamID();
            if (!id.IsValid()) throw new InvalidOperationException("Steam returned no valid account identity.");
            uint application = SteamUtils.GetAppID().m_AppId; bool connected = SteamUser.BLoggedOn();
            if (Context != null && _observedApplication == application && _observedAccount == id.m_SteamID && Context.Connected == connected) return;
            _observedApplication = application; _observedAccount = id.m_SteamID;
            Context = new ForgeNativeSessionContext("steam", application.ToString(CultureInfo.InvariantCulture), id.m_SteamID.ToString(CultureInfo.InvariantCulture), connected);
        }
        /// <summary>Runs the single native callback pump and updates identity evidence.</summary>
        public void Pump()
        {
            if (!_initialized || _disposed) throw new ObjectDisposedException(nameof(SteamNativeSource));
            SteamAPI.RunCallbacks(); Observe();
        }
        /// <summary>Shuts down only a successful owned initialization and always releases its guard.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; Context = null;
            try { if (_initialized) SteamAPI.Shutdown(); }
            finally { _initialized = false; _guard?.Dispose(); _guard = null; }
        }
    }
}
