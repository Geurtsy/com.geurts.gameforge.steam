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
        private static SteamConfiguration Configuration(bool restart) => new SteamConfiguration { mode = STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH, customerAppId = 123456, restartViaSteam = restart };
        private sealed class Token : IDisposable { public void Dispose() { } }
        private sealed class Harness : IBrick
        {
            private readonly Func<BrickContext, SteamSession> _create; internal SteamSession Session;
            internal Harness(Func<BrickContext, SteamSession> create) { _create = create; }
            public string Id => "com.geurts.gameforge.customertest"; public string DisplayName => "Customer policy test"; public string Version => "0.2.0"; public string[] Dependencies => Array.Empty<string>();
            public void Start(BrickContext context) => Session = _create(context); public void Stop() => Session.Stop();
        }
        private sealed class Backend : ISteamBackend, ISteamLaunchBackend
        {
            internal bool Relauch; internal int Starts, Restarts, Disposes; internal uint AppId; internal string Order;
            public event Action<SteamObservation> ObservationChanged { add { } remove { } }
            public event Action<bool> OverlayChanged { add { } remove { } }
            public bool RestartIfNecessary(uint appId) { Restarts++; Order = "restart"; return Relauch; }
            public SteamObservation Start(uint expectedAppId) { Starts++; AppId = expectedAppId; Order = Order == null ? "start" : Order + ",start"; return new SteamObservation(new ForgePlatformIdentity("steam", "test"), true, true); }
            public void Pump() { } public void Dispose() { Disposes++; }
        }
    }
}
