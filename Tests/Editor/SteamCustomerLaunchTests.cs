// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    /// <summary>Injected customer launch policy, without relaunching this Editor or claiming Steam acceptance.</summary>
    internal sealed class SteamCustomerLaunchTests
    {
        private BrickRegistry _registry;
        private string _directory;
        private Harness _harness;
        private Backend _backend;
        private bool _editor;
        private int _quit;
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [SetUp] public void SetUp()
        {
            _quit = 0; _editor = false; _backend = new Backend(); _directory = Path.Combine(Path.GetTempPath(), "ggf_customer_" + Guid.NewGuid().ToString("N"));
            _registry = new BrickRegistry(new BrickSettingsStore(_directory)); _harness = new Harness(context => new SteamSession(context, () => _backend, () => null, () => new Token(), () => _editor, () => _quit++)); _registry.Register(_harness);
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [TearDown] public void TearDown() { _registry.Dispose(); if (Directory.Exists(_directory)) { SteamDistribution.RegularPath(_directory); Directory.Delete(_directory, true); } }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void RealIdentityIsRequiredAndLegacyDeferredSettingsStayInvalid()
        {
            Assert.That(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH }.Validate(), Does.Contain("real game AppID"));
            Assert.That(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH, customerAppId = 480 }.Validate(), Does.Contain("real game AppID"));
            Assert.That(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.CUSTOMER_LAUNCH_DEFERRED }.Validate(), Does.Contain("deferred"));
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void CustomerEditorPlayNeverRestartsOrInitializes()
        {
            _editor = true; _harness.Session.Start(Configuration(true), true);
            Assert.That(_backend.Restarts + _backend.Starts + _quit, Is.Zero); Assert.That(_harness.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.FAILED));
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void RestartTrueQuitsWithoutInitializationOrOwnedNativeShutdown()
        {
            _backend.Relauch = true; _harness.Session.Start(Configuration(true), true);
            Assert.That(_backend.Restarts, Is.EqualTo(1)); Assert.That(_backend.Starts, Is.Zero); Assert.That(_quit, Is.EqualTo(1)); Assert.That(_backend.Disposes, Is.EqualTo(1)); Assert.That(_harness.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.STOPPED));
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void RestartFalsePrecedesInitAndUsesTheCustomerIdentity()
        {
            _harness.Session.Start(Configuration(true), true);
            Assert.That(_backend.Order, Is.EqualTo("restart,start")); Assert.That(_backend.AppId, Is.EqualTo(123456)); Assert.That(_quit, Is.Zero);
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void CustomerRestartIsAnExplicitOptIn()
        {
            _harness.Session.Start(Configuration(false), true); Assert.That(_backend.Restarts, Is.Zero); Assert.That(_backend.Starts, Is.EqualTo(1));
            Assert.That(new SteamConfiguration { restartViaSteam = true }.Validate(), Does.Contain("customer player"));
        }
        /// <summary>Creates a fixture customer launch configuration with the requested relaunch policy.</summary>
        /// <param name="restart">Whether the fixture requests launch through the Steam client.</param>
        /// <returns>The controlled customer configuration.</returns>
        private static SteamConfiguration Configuration(bool restart) => new SteamConfiguration { mode = STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH, customerAppId = 123456, restartViaSteam = restart };
        /// <summary>Supplies an inert subscription token for the customer launch fixture.</summary>
        private sealed class Token : IDisposable {
        /// <summary>Releases the inert test token.</summary>
        public void Dispose() { } }
        /// <summary>Owns the injected Steam session for customer launch policy tests.</summary>
        private sealed class Harness : IBrick
        {
            private readonly Func<BrickContext, SteamSession> _create; internal SteamSession Session;
            /// <summary>Retains the callback creating the test-owned session.</summary>
            /// <param name="create">The fixture callback creating the injected session.</param>
            internal Harness(Func<BrickContext, SteamSession> create) { _create = create; }
            public string Id => "com.geurts.gameforge.customertest"; public string DisplayName => "Customer policy test"; public string Version => "0.2.0"; public string[] Dependencies => Array.Empty<string>();
            /// <summary>Creates the owned Steam session in the shared fixture context.</summary>
            /// <param name="context">The shared fixture brick context that owns the session.</param>
            public void Start(BrickContext context) => Session = _create(context);
            /// <summary>Stops the owned test session at fixture teardown.</summary>
            public void Stop() => Session.Stop();
        }
        /// <summary>Records the order of relaunch, initialization and disposal for customer launch decisions.</summary>
        private sealed class Backend : ISteamBackend, ISteamLaunchBackend
        {
            internal bool Relauch; internal int Starts, Restarts, Disposes; internal uint AppId; internal string Order;
            public event Action<SteamObservation> ObservationChanged { add { } remove { } }
            public event Action<bool> OverlayChanged { add { } remove { } }
            /// <summary>Records the relaunch request and returns the fixture policy result.</summary>
            /// <param name="appId">The expected Steam application identity for this check.</param>
            /// <returns>Whether the injected backend asks the executable to exit for relaunch.</returns>
            public bool RestartIfNecessary(uint appId) { Restarts++; Order = "restart"; return Relauch; }
            /// <summary>Records initialization and offers a simulated signed-in product identity.</summary>
            /// <param name="expectedAppId">The application ID requested by the fixture session.</param>
            /// <returns>The injected backend observation.</returns>
            public SteamObservation Start(uint expectedAppId) { Starts++; AppId = expectedAppId; Order = Order == null ? "start" : Order + ",start"; return new SteamObservation(new ForgePlatformIdentity("steam", "test"), true, true); }
            /// <summary>Accepts a pump without dispatching native Steam callbacks.</summary>
            public void Pump() { }
            /// <summary>Records disposal of the injected backend.</summary>
            public void Dispose() { Disposes++; }
        }
    }
}
