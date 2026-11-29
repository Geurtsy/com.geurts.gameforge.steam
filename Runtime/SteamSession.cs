// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Owns one Steam lifecycle and cached neutral observations. Local mode acquires no native resources.</summary>
    internal sealed class SteamSession : IForgePlatformStatus, IForgePlatformIdentity
    {
        private readonly BrickContext _context;
        private readonly Func<ISteamBackend> _createBackend;
        private readonly Func<GameObject> _createHost;
        private readonly Func<IDisposable> _acquireGuard;
        private readonly Func<bool> _isEditor;
        private readonly Action _quit;
        private SteamServices _services;
        private ISteamBackend _backend;
        private IDisposable _guard;
        private GameObject _host;
        private ForgePlatformIdentity _identity;
        private bool _started, _stopped, _pumping, _acceptObservations;
        private FORGE_PLATFORM_FACT _overlay = FORGE_PLATFORM_FACT.UNKNOWN;
        public ForgePlatformSnapshot Snapshot { get; private set; } = new ForgePlatformSnapshot("steam", FORGE_PLATFORM_AVAILABILITY.UNCONFIGURED, "Native activation is off. Configure explicitly for a development test.");
        internal string CleanupFailure { get; private set; }
        /// <summary>Creates a session with injectable seams for native activation and lifecycle tests.</summary>
        /// <param name="context">The owning Forge brick context.</param>
        /// <param name="createBackend">Optional native backend factory.</param>
        /// <param name="createHost">Optional runtime callback host factory.</param>
        /// <param name="acquireGuard">Optional native attempt guard factory.</param>
        /// <param name="isEditor">Optional Editor environment check.</param>
        /// <param name="quit">Optional player exit action.</param>
        internal SteamSession(BrickContext context, Func<ISteamBackend> createBackend = null, Func<GameObject> createHost = null, Func<IDisposable> acquireGuard = null, Func<bool> isEditor = null, Action quit = null)
        {
            _context = context; _createBackend = createBackend ?? SteamBackendResolver.Create;
            _createHost = createHost ?? (() => { if (ForgeBootstrap.RequireOwnershipScene().name != "SCN_BigBang") throw new InvalidOperationException("Steam native tests require the retained SCN_BigBang ownership scene."); return ForgeBootstrap.CreateRuntimeHost("CTRL_Steam_Runtime"); });
            _acquireGuard = acquireGuard ?? SteamProcessGuard.Acquire;
            _isEditor = isEditor ?? (() => Application.isEditor); _quit = quit ?? (() => Application.Quit());
        }
        /// <summary>Publishes neutral services and starts native Steam only for an allowed runtime configuration.</summary>
        /// <param name="configuration">The reviewed Steam settings.</param>
        /// <param name="runtime">Whether the application is running gameplay.</param>
        /// <param name="configurationError">An optional issue already found while loading settings.</param>
        internal void Start(SteamConfiguration configuration, bool runtime, string configurationError = null)
        {
            if (_started) throw new InvalidOperationException("The session has already started."); _started = true;
            if (_context.TryGet<IForgePlatformStatus>(out _) || _context.TryGet<IForgePlatformIdentity>(out _) || _context.TryGet<IForgeAchievements>(out _) || _context.TryGet<IForgeCloudStorage>(out _))
                throw new InvalidOperationException("A platform provider already owns the neutral contracts. Stop the conflicting owner explicitly.");
            _context.Provide<IForgePlatformStatus>(this); _context.Provide<IForgePlatformIdentity>(this);
            _services = new SteamServices(configuration, () => _pumping && !_stopped ? _backend as ISteamServicesBackend : null);
            _context.Provide<IForgeAchievements>(_services); _context.Provide<IForgeCloudStorage>(_services); _context.Provide<IForgeAccountCloudStorage>(_services);
            string finding = configurationError ?? configuration?.Validate() ?? "Steam configuration is unavailable.";
            if (!string.IsNullOrEmpty(finding)) { State(FORGE_PLATFORM_AVAILABILITY.FAILED, finding); return; }
            if (!runtime || configuration.mode == STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT)
            { State(FORGE_PLATFORM_AVAILABILITY.UNCONFIGURED, runtime ? "Local development: native Steam is off. No client or App ID is required." : "Editor authoring is passive. Saved native-test configuration applies on the next Play or player launch."); return; }
            bool customer = configuration.mode == STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH;
            if (customer && _isEditor()) { State(FORGE_PLATFORM_AVAILABILITY.FAILED, "Customer Steam launch is player-only. Select local development or an explicit development test for Editor Play."); return; }
            State(FORGE_PLATFORM_AVAILABILITY.STARTING, "Attempting the explicitly configured development test once.");
            try
            {
                _host = _createHost();
                _backend = _createBackend() ?? throw new InvalidOperationException("Steam backend factory supplied no adapter. Restore the tested conditional backend; local development remains available.");
                if (!(_backend is ISteamSharedNativeBackend)) _guard = _acquireGuard();
                if (customer && configuration.restartViaSteam)
                {
                    if (!(_backend is ISteamLaunchBackend launch)) throw new InvalidOperationException("The selected backend does not implement the explicit customer restart policy.");
                    if (launch.RestartIfNecessary(configuration.customerAppId)) { Cleanup(); State(FORGE_PLATFORM_AVAILABILITY.STOPPED, "Steam requested customer relaunch. This process is quitting without native initialization."); _quit(); return; }
                }
                _acceptObservations = true;
                if (_backend is ISteamSharedNativeBackend shared) shared.NativeSessionWithdrawn += NativeWithdrawn;
                _backend.ObservationChanged += Observe; _backend.OverlayChanged += Overlay;
                var observation = _backend.Start(customer ? configuration.customerAppId : configuration.developmentAppId);
                _pumping = true; Observe(observation);
                if (_host) _host.AddComponent<SteamCallbackHost>().Bind(this);
            }
            catch (Exception error)
            {
                Cleanup(); State(FORGE_PLATFORM_AVAILABILITY.FAILED, error.Message + (CleanupFailure == null ? "" : " Cleanup: " + CleanupFailure));
                if (ForgeLog.CaptureAvailable) ForgeLog.Exception(error, null, "Steam");
            }
        }
        /// <summary>Pumps the active native session and its deadlines, withdrawing the session on failure.</summary>
        internal void Tick()
        {
            if (!_pumping || _stopped) return;
            try { _backend.Pump(); _services?.Tick(); }
            catch (Exception error) { if (_stopped) return; Cleanup(); State(FORGE_PLATFORM_AVAILABILITY.FAILED, "Steam callback pump failed: " + error.Message + ". A fresh process is required for another test." + (CleanupFailure == null ? "" : " Cleanup: " + CleanupFailure)); if (ForgeLog.CaptureAvailable) ForgeLog.Exception(error, null, "Steam"); }
        }
        /// <summary>Clears cached identity and cancels service work synchronously with native-owner withdrawal.</summary>
        private void NativeWithdrawn(string reason)
        {
            if (_stopped || !_acceptObservations) return;
            Cleanup(); State(FORGE_PLATFORM_AVAILABILITY.FAILED, reason + (CleanupFailure == null ? "" : " Cleanup: " + CleanupFailure));
        }
        /// <summary>Caches a live backend observation and publishes a status change when its facts differ.</summary>
        /// <param name="value">The native session observation.</param>
        private void Observe(SteamObservation value)
        {
            if (_stopped || !_acceptObservations || value == null) return;
            bool changed = !Equals(_identity, value.Identity) || Snapshot.Availability != FORGE_PLATFORM_AVAILABILITY.READY ||
                Snapshot.ClientConnection != Fact(value.Connected) || Snapshot.OverlayAvailability != Fact(value.OverlayAvailable);
            _identity = value.Identity;
            Snapshot = new ForgePlatformSnapshot("steam", FORGE_PLATFORM_AVAILABILITY.READY, value.Connected ? "Native session initialized. Overlay rendering and game release readiness require separate evidence." : "Native session initialized with disconnected client. Local gameplay remains usable.", true,
                Fact(value.Connected), Fact(_identity != null), Fact(value.OverlayAvailable), _overlay);
            if (changed) _context.Publish(new ForgePlatformStatusChanged(Snapshot));
        }
        /// <summary>Converts a known native boolean to a platform availability fact.</summary>
        /// <param name="value">The observed native value.</param>
        /// <returns>Available for true and unavailable for false.</returns>
        private static FORGE_PLATFORM_FACT Fact(bool value) => value ? FORGE_PLATFORM_FACT.AVAILABLE : FORGE_PLATFORM_FACT.UNAVAILABLE;
        /// <summary>Publishes an overlay transition while the native session owns the callback pump.</summary>
        /// <param name="active">Whether the overlay is active.</param>
        private void Overlay(bool active)
        {
            if (!_pumping || _stopped || _overlay == Fact(active)) return;
            _overlay = Fact(active);
            Snapshot = new ForgePlatformSnapshot("steam", Snapshot.Availability, Snapshot.Reason, Snapshot.NativeSessionReady, Snapshot.ClientConnection, Snapshot.IdentityAvailability, Snapshot.OverlayAvailability, _overlay);
            _context.Publish(new ForgePlatformOverlayChanged("steam", _overlay));
        }
        /// <summary>Publishes the session availability and clears its cached account identity.</summary>
        /// <param name="availability">The new session availability.</param>
        /// <param name="reason">The explanation provided to consumers.</param>
        private void State(FORGE_PLATFORM_AVAILABILITY availability, string reason)
        { _identity = null; Snapshot = new ForgePlatformSnapshot("steam", availability, reason); _context.Publish(new ForgePlatformStatusChanged(Snapshot)); }
        /// <summary>Reads cached identity without calling any native API.</summary>
        /// <param name="identity">Current observation, or null.</param>
        /// <returns>Whether the owning native session currently has an identity.</returns>
        public bool TryGetIdentity(out ForgePlatformIdentity identity) { identity = _identity; return identity != null && Snapshot.NativeSessionReady && !_stopped; }
        /// <summary>Stops the owned session once and reports any cleanup failures.</summary>
        internal void Stop()
        {
            if (_stopped) return; _stopped = true; Cleanup();
            State(FORGE_PLATFORM_AVAILABILITY.STOPPED, CleanupFailure ?? "Owned Steam session stopped; cached identity cleared.");
            if (CleanupFailure != null) throw new InvalidOperationException(CleanupFailure);
        }
        /// <summary>Withdraws dependent services before releasing native callbacks, the host and the process guard.</summary>
        private void Cleanup()
        {
            _pumping = false; _acceptObservations = false; _identity = null;
            if (_overlay != FORGE_PLATFORM_FACT.UNKNOWN) _context.Publish(new ForgePlatformOverlayChanged("steam", FORGE_PLATFORM_FACT.UNKNOWN));
            _overlay = FORGE_PLATFORM_FACT.UNKNOWN;
            var failures = new List<Exception>();
            try { _services?.Dispose(); } catch (Exception error) { failures.Add(error); }
            if (_backend != null)
            {
                var backend = _backend; _backend = null;
                try { if (backend is ISteamSharedNativeBackend shared) shared.NativeSessionWithdrawn -= NativeWithdrawn; } catch (Exception error) { failures.Add(error); }
                try { backend.ObservationChanged -= Observe; backend.OverlayChanged -= Overlay; } catch (Exception error) { failures.Add(error); }
                try { backend.Dispose(); } catch (Exception error) { failures.Add(error); }
            }
            if (_host) { var host = _host; _host = null; try { UnityEngine.Object.Destroy(host); } catch (Exception error) { failures.Add(error); } }
            if (_guard != null) { var guard = _guard; _guard = null; try { guard.Dispose(); } catch (Exception error) { failures.Add(error); } }
            if (failures.Count > 0) CleanupFailure = "Steam cleanup failed: " + string.Join("; ", failures.Select(error => error.Message));
        }
    }
    /// <summary>Owns an exclusive native development-attempt marker for a Windows x64 process.</summary>
    internal sealed class SteamProcessGuard : IDisposable
    {
        private FileStream _handle;
        /// <summary>Takes ownership of a native development-attempt handle.</summary>
        /// <param name="handle">The newly created process marker stream.</param>
        private SteamProcessGuard(FileStream handle) { _handle = handle; }
        /// <summary>Creates the current process attempt marker after checking for a conflicting integration.</summary>
        /// <returns>The guard that owns the marker handle.</returns>
        internal static IDisposable Acquire()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor && Application.platform != RuntimePlatform.WindowsPlayer || IntPtr.Size != 8)
                throw new PlatformNotSupportedException("Native tests support Windows x64 only.");
            if (UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies().Any(assembly => assembly.GetType("SteamManager", false) != null))
                throw new InvalidOperationException("An existing SteamManager integration is loaded. Deliberately reconcile native ownership; Forge will not take it over.");
            // The attempt marker survives managed domain reload. Unproven same-process native retry is refused.
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
            {
                string directory = Path.Combine(Path.GetTempPath(), "geurts_steam_attempts");
                if (Directory.Exists(directory) && (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new IOException("Steam guard storage must be a regular directory.");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, process.Id + "_" + process.StartTime.ToUniversalTime().Ticks + ".attempt");
                try { return new SteamProcessGuard(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)); }
                catch (IOException error) { throw new InvalidOperationException("A Steam native attempt already belongs to this process, or its guard is unavailable. Start a fresh Editor/player process for another explicit native test.", error); }
            }
        }
        /// <summary>Releases only this owned handle. The attempt marker intentionally prevents same-process retry.</summary>
        public void Dispose() { _handle?.Dispose(); _handle = null; }
    }
}
