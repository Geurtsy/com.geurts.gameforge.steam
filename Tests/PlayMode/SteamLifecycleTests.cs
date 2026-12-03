// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Steam.Tests
{
    /// <summary>Exercises non-native Steam overlay input and callback host lifetime in Play Mode.</summary>
    internal sealed class SteamLifecycleTests
    {
        /// <summary>Exercises the optional published Diagnostics input binding against the actual opt-in Steam component.</summary>
        [Test] public void OptionalDiagnosticsConsoleBindingRetainsItsOwnInputLease()
        {
            var connectionType = Type.GetType("Geurts.GameForge.Diagnostics.DiagnosticsConsoleConnection, Geurts.GameForge.Diagnostics.Runtime", false);
            if (connectionType == null) Assert.Ignore("Optional Diagnostics peer is absent; the ordinary Steam lifecycle remains independent.");
            if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), "stage2_fixture.txt"))) Assert.Ignore("Requires the explicit disposable fixture.");
            var registry = BrickHost.Current; Assert.That(registry, Is.Not.Null);
            string settings = Path.Combine(registry.Settings.Root, SteamBrick.PackageId + ".json"); byte[] saved = File.Exists(settings) ? File.ReadAllBytes(settings) : null;
            bool enabled = registry.Settings.Read(SteamBrick.PackageId).enabled;
            var provider = new OverlayOwner(); var root = new GameObject("CTRL_OverlayDiagnostics_Test"); root.SetActive(false);
            var consoleRoot = new GameObject("CTRL_ConsoleInput_Test"); consoleRoot.SetActive(false);
            IDisposable connection = null;
            using (var asset = new InputActionAssetScope())
            {
                var gameplay = new InputActionMap("Gameplay"); gameplay.AddAction("Move", binding: "<Keyboard>/w"); asset.Value.AddActionMap(gameplay); gameplay.Enable();
                try
                {
                    registry.SetEnabled(SteamBrick.PackageId, false); registry.Register(provider);
                    var policy = root.AddComponent<SteamOverlayInput>(); policy.actions = asset.Value; policy.gameplayMaps = new[] { "Gameplay" }; root.SetActive(true);
                    var consoleType = Type.GetType("QFSW.QC.QuantumConsole, QFSW.QC", true); var console = consoleRoot.AddComponent(consoleType);
                    connection = (IDisposable)Activator.CreateInstance(connectionType, console, new[] { asset.Value });
                    provider.Active(true); connectionType.GetMethod("PauseInput").Invoke(connection, null);
                    provider.Active(false); Assert.That(gameplay.enabled, Is.False, "Closing the overlay cannot release the console's lease.");
                    connectionType.GetMethod("ResumeInput").Invoke(connection, null); Assert.That(gameplay.enabled, Is.True);
                    provider.Active(true); connection.Dispose(); connection = null; Assert.That(gameplay.enabled, Is.False);
                    root.SetActive(false); Assert.That(gameplay.enabled, Is.True);
                }
                finally
                {
                    connection?.Dispose(); UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(consoleRoot);
                    registry.Unregister(provider.Id); registry.SetEnabled(SteamBrick.PackageId, enabled);
                    if (saved != null) File.WriteAllBytes(settings, saved); else if (File.Exists(settings)) File.Delete(settings);
                }
            }
        }
        /// <summary>Exercises the actual opt-in component and provider removal alongside an overlapping input owner.</summary>
        [UnityTest] public IEnumerator AuthoredOverlayInputCooperatesWithAnotherOwnerAndProviderRemoval()
        {
            string directory = Path.GetDirectoryName(Application.dataPath);
            if (!File.Exists(Path.Combine(directory, "stage2_fixture.txt"))) Assert.Ignore("Requires the explicit disposable fixture.");
            var registry = BrickHost.Current; Assert.That(registry, Is.Not.Null);
            string settings = Path.Combine(registry.Settings.Root, SteamBrick.PackageId + ".json"); byte[] original = File.Exists(settings) ? File.ReadAllBytes(settings) : null;
            bool enabled = registry.Settings.Read(SteamBrick.PackageId).enabled;
            var provider = new OverlayOwner(); var root = new GameObject("CTRL_OverlayInput_Test");
            using (var asset = new InputActionAssetScope())
            {
                var gameplay = new InputActionMap("Gameplay"); gameplay.AddAction("Move", binding: "<Keyboard>/w"); asset.Value.AddActionMap(gameplay);
                var ui = new InputActionMap("UI"); ui.AddAction("Confirm", binding: "<Keyboard>/enter"); asset.Value.AddActionMap(ui); gameplay.Enable(); ui.Enable();
                ForgeInputSuspensionLease other = null;
                try
                {
                    registry.SetEnabled(SteamBrick.PackageId, false); registry.Register(provider);
                    root.SetActive(false); var policy = root.AddComponent<SteamOverlayInput>(); policy.actions = asset.Value; policy.gameplayMaps = new[] { "Gameplay" };
                    provider.Active(true); root.SetActive(true); yield return null; // Reconcile already-active cached state on arrival.
                    Assert.That(gameplay.enabled, Is.False); Assert.That(ui.enabled, Is.True);
                    other = ForgeInputSuspension.Acquire(new[] { gameplay }); registry.Unregister(provider.Id); yield return null;
                    Assert.That(gameplay.enabled, Is.False); other.Dispose(); other = null; Assert.That(gameplay.enabled, Is.True);
                    registry.Register(provider); yield return null; // The component already exists when an active provider returns.
                    Assert.That(gameplay.enabled, Is.False); root.SetActive(false); Assert.That(gameplay.enabled, Is.True); Assert.That(ui.enabled, Is.True);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root); other?.Dispose(); registry.Unregister(provider.Id); registry.SetEnabled(SteamBrick.PackageId, enabled);
                    if (original != null) File.WriteAllBytes(settings, original); else if (File.Exists(settings)) File.Delete(settings);
                }
            }
        }
        /// <summary>Verifies immediate overlay rebinding across God registry replacement without a native session or frame tick.</summary>
        [Test]
        public void OverlayInputFollowsRegistryReplacementWithoutPolling()
        {
            string directory = Path.GetDirectoryName(Application.dataPath);
            if (!File.Exists(Path.Combine(directory, "stage2_fixture.txt"))) Assert.Ignore("Requires the explicit disposable fixture.");
            BrickHost.Shutdown();
            using var asset = new InputActionAssetScope();
            var gameplay = new InputActionMap("Gameplay");
            gameplay.AddAction("Move", binding: "<Keyboard>/w");
            var dormant = new InputActionMap("Dormant");
            dormant.AddAction("Jump", binding: "<Keyboard>/space");
            var ui = new InputActionMap("UI");
            ui.AddAction("Confirm", binding: "<Keyboard>/enter");
            foreach (var map in new[] { gameplay, dormant, ui }) asset.Value.AddActionMap(map);
            gameplay.Enable();
            ui.Enable();

            var root = new GameObject("CTRL_OverlayRegistryFixture");
            root.SetActive(false);
            try
            {
                var policy = root.AddComponent<SteamOverlayInput>();
                policy.actions = asset.Value;
                policy.gameplayMaps = new[] { gameplay.name, dormant.name };
                root.SetActive(true);
                Assert.That(gameplay.enabled, Is.True);

                BrickHost.Initialize();
                var original = BrickHost.Current;
                original.Unregister(SteamBrick.PackageId);
                var provider = new OverlayOwner();
                original.Register(provider);
                provider.Active(true);
                Assert.That(gameplay.enabled, Is.False);
                Assert.That(ui.enabled, Is.True);

                using (ForgeInputSuspension.Acquire(new[] { gameplay }))
                {
                    BrickHost.Initialize();
                    Assert.That(BrickHost.Current, Is.Not.SameAs(original));
                    Assert.That(gameplay.enabled, Is.False, "Registry replacement must preserve a different owner's lease.");
                }
                Assert.That(gameplay.enabled, Is.True);
                Assert.That(dormant.enabled, Is.False);

                var replacement = BrickHost.Current;
                replacement.Unregister(SteamBrick.PackageId);
                replacement.Register(provider);
                Assert.That(gameplay.enabled, Is.False, "The replacement provider's cached overlay state applies immediately.");
                replacement.Unregister(provider.Id);
                Assert.That(gameplay.enabled, Is.True);
                Assert.That(dormant.enabled, Is.False);

                replacement.Register(provider);
                Assert.That(gameplay.enabled, Is.False);
                policy.enabled = false;
                Assert.That(gameplay.enabled, Is.True);
                provider.Active(true);
                Assert.That(gameplay.enabled, Is.True);
                Assert.That(ui.enabled, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                BrickHost.Initialize();
            }
        }

        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [UnityTest] public IEnumerator CallbackHostPumpsDuringSimulationPauseAndStopsAfterDisposal()
        {
            Scene bootstrap; bool created = false;
            try { bootstrap = ForgeBootstrap.RequireOwnershipScene(); }
            catch (InvalidOperationException)
            {
                bootstrap = SceneManager.CreateScene("SCN_SteamOwnershipProbe_" + Guid.NewGuid().ToString("N")); created = true;
                var root = new GameObject("CTRL_TestBootstrap"); root.SetActive(false); SceneManager.MoveGameObjectToScene(root, bootstrap);
                var component = root.AddComponent<ForgeBootstrap>();
                Assert.Throws<InvalidOperationException>(() => ForgeBootstrap.CreateRuntimeHost("CTRL_Test"));
                var data = typeof(ForgeBootstrap).GetField("_loadOnStart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); data.SetValue(component, false); root.SetActive(true);
            }
            var directory = Path.Combine(Application.temporaryCachePath, "steam_play_" + Guid.NewGuid().ToString("N"));
            var registry = new BrickRegistry(new BrickSettingsStore(directory)); var owner = new HostOwner(); registry.Register(owner);
            float previous = Time.timeScale;
            try
            {
                Time.timeScale = 0; yield return null; yield return null;
                Assert.That(owner.Pumps, Is.GreaterThan(0)); Assert.That(owner.Host.scene, Is.EqualTo(bootstrap));
                var content = SceneManager.CreateScene("SCN_SteamTestContent"); SceneManager.SetActiveScene(content); yield return null;
                Assert.That(owner.Host.scene, Is.EqualTo(bootstrap)); registry.Dispose(); int pumps = owner.Pumps; yield return null;
                Assert.That(owner.Pumps, Is.EqualTo(pumps)); Assert.That(owner.Host == null, Is.True); yield return SceneManager.UnloadSceneAsync(content);
            }
            finally { Time.timeScale = previous; registry.Dispose(); }
            if (created) yield return SceneManager.UnloadSceneAsync(bootstrap);
        }
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [Test] public void OverlayAndAnotherOwnerRestoreGameplayOnlyAfterBothLeasesRelease()
        {
            using (var asset = new InputActionAssetScope())
            {
                var gameplay = new InputActionMap("Gameplay"); gameplay.AddAction("Move", binding: "<Keyboard>/w"); asset.Value.AddActionMap(gameplay);
                var ui = new InputActionMap("UI"); ui.AddAction("Confirm", binding: "<Keyboard>/enter"); asset.Value.AddActionMap(ui); gameplay.Enable(); ui.Enable();
                var other = ForgeInputSuspension.Acquire(new[] { gameplay }); var overlay = ForgeInputSuspension.Acquire(new[] { gameplay });
                overlay.Dispose(); Assert.That(gameplay.enabled, Is.False); Assert.That(ui.enabled, Is.True); other.Dispose(); Assert.That(gameplay.enabled, Is.True);
            }
        }
        /// <summary>Owns the temporary Input Action asset used by the Play Mode fixture.</summary>
        private sealed class InputActionAssetScope : IDisposable { internal readonly InputActionAsset Value = ScriptableObject.CreateInstance<InputActionAsset>();
        /// <summary>Releases the temporary Input Action asset.</summary>
        public void Dispose() => UnityEngine.Object.DestroyImmediate(Value); }
        /// <summary>Provides injected overlay observations through an isolated platform status owner.</summary>
        private sealed class OverlayOwner : IBrick, IForgePlatformStatus
        {
            public string Id => "com.geurts.gameforge.overlaytest"; public string DisplayName => "Test"; public string Version => "0.1.2"; public string[] Dependencies => Array.Empty<string>();
            private BrickContext _context;
            public ForgePlatformSnapshot Snapshot { get; private set; } = new ForgePlatformSnapshot("steam", FORGE_PLATFORM_AVAILABILITY.READY, "Injected test observations");
            /// <summary>Registers the fixture platform status in the owning context.</summary>
            /// <param name="context">The shared fixture brick context that owns the session.</param>
            public void Start(BrickContext context) { _context = context; context.Provide<IForgePlatformStatus>(this); }
            /// <summary>Publishes the requested test overlay state through the registered context.</summary>
            /// <param name="active">The overlay activity to publish in the fixture.</param>
            public void Active(bool active) { Snapshot = new ForgePlatformSnapshot("steam", FORGE_PLATFORM_AVAILABILITY.READY, "Injected test observations", overlayActive: active ? FORGE_PLATFORM_FACT.AVAILABLE : FORGE_PLATFORM_FACT.UNAVAILABLE); _context.Publish(new ForgePlatformOverlayChanged("steam", Snapshot.OverlayActive)); }
            /// <summary>Stops the injected owner without calling native platform services.</summary>
            public void Stop() { }
        }
        /// <summary>Owns the callback host and its injected backend for Play Mode scheduling checks.</summary>
        private sealed class HostOwner : IBrick, ISteamBackend
        {
            public string Id => "com.geurts.gameforge.hosttest"; public string DisplayName => "Test"; public string Version => "0.1.2"; public string[] Dependencies => Array.Empty<string>();
            internal int Pumps; internal GameObject Host; private SteamSession _session;
            public event Action<SteamObservation> ObservationChanged { add { } remove { } }
            public event Action<bool> OverlayChanged { add { } remove { } }
            /// <summary>Creates the Steam session and its owned host in the retained bootstrap fixture.</summary>
            /// <param name="context">The shared fixture brick context that owns the session.</param>
            public void Start(BrickContext context) { _session = new SteamSession(context, () => this, () => Host = ForgeBootstrap.CreateRuntimeHost("CTRL_Steam_Test"), () => this); _session.Start(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST, developmentAppId = 480 }, true); }
            /// <summary>Supplies a simulated disconnected observation for native start.</summary>
            /// <param name="expectedAppId">The application ID requested by the fixture session.</param>
            /// <returns>The injected backend state for the callback test.</returns>
            public SteamObservation Start(uint expectedAppId) => new SteamObservation(null, false, false);
            /// <summary>Records that the owned host pumped its session.</summary>
            public void Pump() => Pumps++;
            /// <summary>Accepts disposal without releasing any native resources.</summary>
            public void Dispose() { }
            /// <summary>Stops the owned fixture session and its callback host.</summary>
            public void Stop() => _session?.Stop();
        }
    }
}
