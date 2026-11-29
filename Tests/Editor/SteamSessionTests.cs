// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    /// <summary>Exercises Steam runtime lifetime, callback ownership and managed failure recovery using isolated ports.</summary>
    internal sealed class SteamSessionTests
    {
        private BrickRegistry _registry;
        private string _directory;
        private Harness _owner;
        private FakeBackend _backend;
        private int _factories, _hosts, _guards, _released;
        /// <summary>Creates an independent owned test lifecycle.</summary>
        [SetUp] public void SetUp()
        {
            _factories = _hosts = _guards = _released = 0;
            _directory = Path.Combine(Path.GetTempPath(), "ggf_steam_" + Guid.NewGuid().ToString("N"));
            _registry = new BrickRegistry(new BrickSettingsStore(_directory)); _backend = new FakeBackend();
            _owner = new Harness(context => new SteamSession(context, () => { _factories++; return _backend; }, () => { _hosts++; return null; }, () => { _guards++; return new Token(() => _released++); }));
            _registry.Register(_owner);
        }
        /// <summary>Disposes owned test resources.</summary>
        [TearDown] public void TearDown() { _registry.Dispose(); if (Directory.Exists(_directory)) Directory.Delete(_directory, true); }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void LocalModeNeverCreatesBackendHostOrNativeGuard()
        {
            _owner.Session.Start(new SteamConfiguration(), true); _owner.Session.Tick();
            Assert.That(_factories + _hosts + _guards, Is.Zero); Assert.That(_owner.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.UNCONFIGURED));
            Assert.That(_registry.TryGet<IForgePlatformStatus>(out var status), Is.True); Assert.That(status, Is.SameAs(_owner.Session));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void EditorAuthoringStaysPassiveEvenWithSavedNativeTestDefaults()
        { _owner.Session.Start(Native(), false); Assert.That(_factories + _hosts + _guards, Is.Zero); }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void UnsupportedConfigurationFailsWithoutNativeAcquisition()
        { _owner.Session.Start(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.CUSTOMER_LAUNCH_DEFERRED }, true); Assert.That(_factories, Is.Zero); Assert.That(_owner.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.FAILED)); }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void FailedInitializationDisposesPartialAdapterAndNeverPumps()
        {
            _backend.StartFailure = new InvalidOperationException("init detail"); _owner.Session.Start(Native(), true); _owner.Session.Tick();
            Assert.That(_backend.Disposes, Is.EqualTo(1)); Assert.That(_backend.Pumps, Is.Zero); Assert.That(_released, Is.EqualTo(1));
            Assert.That(_owner.Session.Snapshot.Reason, Does.Contain("init detail")); Assert.That(_owner.Session.TryGetIdentity(out _), Is.False);
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void DisconnectAndPersonaChangesRemainSeparateFromInitializedSession()
        {
            _owner.Session.Start(Native(), true); _backend.Observe(new SteamObservation(new ForgePlatformIdentity("steam", "18446744073709551615", "Changed"), false, false));
            Assert.That(_owner.Session.TryGetIdentity(out var identity), Is.True); Assert.That(identity.UserId, Is.EqualTo("18446744073709551615"));
            Assert.That(identity.DisplayName, Is.EqualTo("Changed")); Assert.That(_owner.Session.Snapshot.NativeSessionReady, Is.True);
            Assert.That(_owner.Session.Snapshot.ClientConnection, Is.EqualTo(FORGE_PLATFORM_FACT.UNAVAILABLE));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void PumpFailureStopsAndDisposesOnceAndClearsIdentity()
        {
            _backend.PumpFailure = new IOException("pump detail"); _owner.Session.Start(Native(), true); _owner.Session.Tick(); _owner.Session.Tick();
            Assert.That(_backend.Pumps, Is.EqualTo(1)); Assert.That(_backend.Disposes, Is.EqualTo(1)); Assert.That(_owner.Session.TryGetIdentity(out _), Is.False);
            _owner.Session.Stop(); _owner.Session.Stop(); Assert.That(_backend.Disposes, Is.EqualTo(1));
        }
        /// <summary>Preserves an explicit stop when a callback unwinds through its now-invalid native lease.</summary>
        [Test] public void ExplicitStopDuringPumpKeepsStoppedStatus()
        {
            _backend.DuringPump = () => { _owner.Session.Stop(); throw new InvalidOperationException("Stopped callback unwound"); };
            _owner.Session.Start(Native(), true); _owner.Session.Tick();
            Assert.That(_owner.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.STOPPED));
            Assert.That(_owner.Session.TryGetIdentity(out _), Is.False); Assert.That(_backend.Disposes, Is.EqualTo(1)); Assert.That(_released, Is.EqualTo(1));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void LateCallbacksAfterFailureCannotResurrectCachedReadiness()
        {
            _owner.Session.Start(Native(), true); var late = _backend.ObservationChanged; _backend.PumpFailure = new Exception("failed"); _owner.Session.Tick();
            late?.Invoke(FakeBackend.Initial); Assert.That(_owner.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.FAILED));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void CleanupFailureIsRetainedWhileOtherOwnedResourcesAreReleased()
        {
            _backend.DisposeFailure = new IOException("shutdown detail"); _owner.Session.Start(Native(), true);
            Assert.Throws<InvalidOperationException>(() => _owner.Session.Stop()); Assert.That(_released, Is.EqualTo(1));
            Assert.That(_owner.Session.Snapshot.Reason, Does.Contain("shutdown detail")); Assert.That(_owner.Session.TryGetIdentity(out _), Is.False);
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void OverlayNotificationsAreDeduplicatedAndResetOnStop()
        {
            var events = new List<FORGE_PLATFORM_FACT>(); _registry.Subscribe<ForgePlatformOverlayChanged>(value => events.Add(value.Active));
            _owner.Session.Start(Native(), true); _backend.Overlay(true); _backend.Overlay(true); _backend.Overlay(false); _owner.Session.Stop();
            Assert.That(events, Is.EqualTo(new[] { FORGE_PLATFORM_FACT.AVAILABLE, FORGE_PLATFORM_FACT.UNAVAILABLE, FORGE_PLATFORM_FACT.UNKNOWN }));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void RemovingOwnerRemovesNeutralCapabilitiesForOptionalConsumers()
        {
            _owner.Session.Start(new SteamConfiguration(), true); _registry.Unregister(_owner.Id);
            Assert.That(_registry.TryGet<IForgePlatformStatus>(out _), Is.False); Assert.That(_registry.TryGet<IForgePlatformIdentity>(out _), Is.False);
        }
        /// <summary>Failure invalidates active overlay input observations before any later callback can arrive.</summary>
        [Test] public void PumpFailureClearsActiveOverlayForInputConsumers()
        {
            var observed = new List<FORGE_PLATFORM_FACT>(); _registry.Subscribe<ForgePlatformOverlayChanged>(value => observed.Add(value.Active));
            _owner.Session.Start(Native(), true); _backend.Overlay(true); Assert.That(_owner.Session.Snapshot.OverlayActive, Is.EqualTo(FORGE_PLATFORM_FACT.AVAILABLE));
            _backend.PumpFailure = new IOException("lost pump"); _owner.Session.Tick();
            Assert.That(observed, Is.EqualTo(new[] { FORGE_PLATFORM_FACT.AVAILABLE, FORGE_PLATFORM_FACT.UNKNOWN }));
            Assert.That(_owner.Session.Snapshot.OverlayActive, Is.EqualTo(FORGE_PLATFORM_FACT.UNKNOWN));
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void DuplicateProviderCannotAcquireAnotherBackendOrReplaceExistingCapabilities()
        {
            _owner.Session.Start(new SteamConfiguration(), true);
            var second = new Harness(context => new SteamSession(context, () => { _factories++; return _backend; }), "com.geurts.gameforge.second"); _registry.Register(second);
            Assert.Throws<InvalidOperationException>(() => second.Session.Start(Native(), true)); Assert.That(_factories, Is.Zero);
            Assert.That(_registry.TryGet<IForgePlatformStatus>(out var status), Is.True); Assert.That(status, Is.SameAs(_owner.Session));
        }
        /// <summary>Creates the opt-in development test configuration used by the injected backend.</summary>
        /// <returns>The fixture configuration for a controlled Steam session.</returns>
        private static SteamConfiguration Native() => new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST, developmentAppId = 480 };
        /// <summary>Checks shared backends skip a second guard and clear platform identity after owner withdrawal.</summary>
        [Test]
        public void SharedNativeConsumerPreservesOwnerAndReportsWithdrawal()
        {
            using var nativeRegistry = new ForgeNativeSessionRegistry(); var source = new SharedSource();
            using var nativeOwner = nativeRegistry.Reserve("com.geurts.gameforge.multiplayer", "steam", "480", source); nativeOwner.Activate();
            nativeRegistry.TryAcquire("steam", "480", out var borrowed);
            var shared = new Harness(context => new SteamSession(context, () => new SharedBackend(borrowed), () => null,
                () => throw new InvalidOperationException("A borrower must not acquire another native guard.")), "com.geurts.gameforge.sharedtest");
            _registry.Register(shared); shared.Session.Start(Native(), true); shared.Session.Tick(); nativeOwner.Pump(Time.frameCount);
            Assert.That(shared.Session.Snapshot.NativeSessionReady, Is.True); Assert.That(source.Pumps, Is.EqualTo(1));
            shared.Session.Stop(); Assert.That(source.Disposes, Is.Zero); Assert.That(nativeOwner.Available, Is.True);
            nativeRegistry.TryAcquire("steam", "480", out var nextBorrowed);
            var next = new Harness(context => new SteamSession(context, () => new SharedBackend(nextBorrowed), () => null,
                () => throw new InvalidOperationException("Duplicate guard")), "com.geurts.gameforge.nextsharedtest");
            // Remove the prior provider's capability through its ordinary owner context before replacement.
            _registry.SetEnabled(shared.Id, false); _registry.Register(next); next.Session.Start(Native(), true);
            source.OnDispose = () => Assert.That(next.Session.Snapshot.NativeSessionReady, Is.False, "Cached readiness must clear before SDK shutdown.");
            nativeOwner.Dispose();
            Assert.That(next.Session.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.FAILED));
            Assert.That(next.Session.TryGetIdentity(out _), Is.False); Assert.That(source.Disposes, Is.EqualTo(1));
            next.Session.Tick();
        }
        /// <summary>Managed source used to test module cooperation without an SDK.</summary>
        private sealed class SharedSource : IForgeNativeSessionSource
        {
            internal int Pumps, Disposes;
            internal Action OnDispose;
            public ForgeNativeSessionContext Context { get; } = new ForgeNativeSessionContext("steam", "480", "77", true);
            /// <summary>Records one shared dispatch.</summary>
            public void Pump() { Pumps++; }
            /// <summary>Records final native-owner shutdown.</summary>
            public void Dispose() { Disposes++; OnDispose?.Invoke(); }
        }
        /// <summary>Exercises the real SteamSession's shared-backend boundary using a managed lease.</summary>
        private sealed class SharedBackend : ISteamBackend, ISteamSharedNativeBackend
        {
            private readonly ForgeNativeSessionLease _lease;
            public event Action<SteamObservation> ObservationChanged { add { } remove { } }
            public event Action<bool> OverlayChanged { add { } remove { } }
            public event Action<string> NativeSessionWithdrawn;
            /// <summary>Captures an already shared test context.</summary>
            internal SharedBackend(ForgeNativeSessionLease lease) { _lease = lease; _lease.Invalidated += Withdrawn; }
            /// <summary>Forwards cached invalidation before the native driver is released.</summary>
            private void Withdrawn() { NativeSessionWithdrawn?.Invoke(_lease.Reason); }
            /// <summary>Returns cached identity without native initialization.</summary>
            public SteamObservation Start(uint expectedAppId) => new SteamObservation(new ForgePlatformIdentity("steam", _lease.Context.AccountId), true, false);
            /// <summary>Uses the real managed callback arbitration.</summary>
            public void Pump() { _lease.Pump(Time.frameCount); }
            /// <summary>Releases only the consumer lease.</summary>
            public void Dispose() { _lease.Invalidated -= Withdrawn; _lease.Dispose(); }
        }
        /// <summary>Owns one cleanup callback for an injected session resource.</summary>
        private sealed class Token : IDisposable { private readonly Action _dispose;
        /// <summary>Retains the cleanup callback released by the fixture.</summary>
        /// <param name="dispose">The callback releasing the owned fixture resource.</param>
        internal Token(Action dispose) { _dispose = dispose; }
        /// <summary>Disposes the injected resource using its owning callback.</summary>
        public void Dispose() => _dispose(); }
        /// <summary>Supplies the isolated brick context for the session under test.</summary>
        private sealed class Harness : IBrick
        {
            private readonly Func<BrickContext, SteamSession> _create;
            public string Id { get; }
            public string DisplayName => "Test owner"; public string Version => "0.1.2"; public string[] Dependencies => Array.Empty<string>();
            internal SteamSession Session;
            /// <summary>Retains the session factory and the fixture service identity.</summary>
            /// <param name="create">The fixture callback creating the injected session.</param>
            /// <param name="id">The bounded identity proposed for the profile or output.</param>
            internal Harness(Func<BrickContext, SteamSession> create, string id = "com.geurts.gameforge.teststeam") { _create = create; Id = id; }
            /// <summary>Creates the injected session and registers it with the isolated context.</summary>
            /// <param name="context">The shared fixture brick context that owns the session.</param>
            public void Start(BrickContext context) => Session = _create(context);
            /// <summary>Stops any session still retained by the fixture.</summary>
            public void Stop() => Session?.Stop();
        }
        /// <summary>Simulates a Steam backend observation and controlled native failures without opening Steam.</summary>
        private sealed class FakeBackend : ISteamBackend
        {
            internal static SteamObservation Initial => new SteamObservation(new ForgePlatformIdentity("steam", "18446744073709551615", "Initial"), true, true);
            internal Action<SteamObservation> ObservationChanged;
            event Action<SteamObservation> ISteamBackend.ObservationChanged { add => ObservationChanged += value; remove => ObservationChanged -= value; }
            public event Action<bool> OverlayChanged;
            internal Exception StartFailure, PumpFailure, DisposeFailure;
            internal Action DuringPump;
            internal int Pumps, Disposes;
            /// <summary>Returns the initial simulated observation or surfaces the injected startup failure.</summary>
            /// <param name="expectedAppId">The application ID requested by the fixture session.</param>
            /// <returns>The fixture backend observation.</returns>
            public SteamObservation Start(uint expectedAppId) { if (StartFailure != null) throw StartFailure; return Initial; }
            /// <summary>Records the pump and invokes any configured callback or failure.</summary>
            public void Pump() { Pumps++; DuringPump?.Invoke(); if (PumpFailure != null) throw PumpFailure; }
            /// <summary>Records disposal and raises any configured cleanup failure.</summary>
            public void Dispose() { Disposes++; if (DisposeFailure != null) throw DisposeFailure; }
            /// <summary>Sends an injected connection or identity observation to the session.</summary>
            /// <param name="observation">The controlled Steam state observation raised by the fixture.</param>
            internal void Observe(SteamObservation observation) => ObservationChanged?.Invoke(observation);
            /// <summary>Sends an injected overlay activity observation to the session.</summary>
            /// <param name="active">The overlay activity to publish in the fixture.</param>
            internal void Overlay(bool active) => OverlayChanged?.Invoke(active);
        }
    }
}
