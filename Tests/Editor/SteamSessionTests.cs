// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor.Tests
{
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
        private static SteamConfiguration Native() => new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST, developmentAppId = 480 };
        private sealed class Token : IDisposable { private readonly Action _dispose; internal Token(Action dispose) { _dispose = dispose; } public void Dispose() => _dispose(); }
        private sealed class Harness : IBrick
        {
            private readonly Func<BrickContext, SteamSession> _create;
            public string Id { get; }
            public string DisplayName => "Test owner"; public string Version => "0.1.2"; public string[] Dependencies => Array.Empty<string>();
            internal SteamSession Session;
            internal Harness(Func<BrickContext, SteamSession> create, string id = "com.geurts.gameforge.teststeam") { _create = create; Id = id; }
            public void Start(BrickContext context) => Session = _create(context);
            public void Stop() => Session?.Stop();
        }
        private sealed class FakeBackend : ISteamBackend
        {
            internal static SteamObservation Initial => new SteamObservation(new ForgePlatformIdentity("steam", "18446744073709551615", "Initial"), true, true);
            internal Action<SteamObservation> ObservationChanged;
            event Action<SteamObservation> ISteamBackend.ObservationChanged { add => ObservationChanged += value; remove => ObservationChanged -= value; }
            public event Action<bool> OverlayChanged;
            internal Exception StartFailure, PumpFailure, DisposeFailure;
            internal int Pumps, Disposes;
            public SteamObservation Start(uint expectedAppId) { if (StartFailure != null) throw StartFailure; return Initial; }
            public void Pump() { Pumps++; if (PumpFailure != null) throw PumpFailure; }
            public void Dispose() { Disposes++; if (DisposeFailure != null) throw DisposeFailure; }
            internal void Observe(SteamObservation observation) => ObservationChanged?.Invoke(observation);
            internal void Overlay(bool active) => OverlayChanged?.Invoke(active);
        }
    }
}
