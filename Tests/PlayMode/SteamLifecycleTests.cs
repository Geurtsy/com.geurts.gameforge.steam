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
    internal sealed class SteamLifecycleTests
    {
        /// <summary>Verifies the named lifecycle contract using isolated owned resources.</summary>
        [UnityTest] public IEnumerator CallbackHostPumpsDuringSimulationPauseAndStopsAfterDisposal()
        {
            var bootstrap = SceneManager.CreateScene("SCN_BigBang"); var root = new GameObject("CTRL_TestBootstrap"); SceneManager.MoveGameObjectToScene(root, bootstrap);
            var component = root.AddComponent<ForgeBootstrap>(); component.enabled = false;
            // An inactive startup component is not an owner; validate rejection before enabling it.
            Assert.Throws<InvalidOperationException>(() => ForgeBootstrap.CreateRuntimeHost("CTRL_Test"));
            var data = typeof(ForgeBootstrap).GetField("_loadOnStart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); data.SetValue(component, false); component.enabled = true;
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
            yield return SceneManager.UnloadSceneAsync(bootstrap);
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
        private sealed class InputActionAssetScope : IDisposable { internal readonly InputActionAsset Value = ScriptableObject.CreateInstance<InputActionAsset>(); public void Dispose() => UnityEngine.Object.DestroyImmediate(Value); }
        private sealed class HostOwner : IBrick, ISteamBackend
        {
            public string Id => "com.geurts.gameforge.hosttest"; public string DisplayName => "Test"; public string Version => "0.1.0"; public string[] Dependencies => Array.Empty<string>();
            internal int Pumps; internal GameObject Host; private SteamSession _session;
            public event Action<SteamObservation> ObservationChanged { add { } remove { } }
            public event Action<bool> OverlayChanged { add { } remove { } }
            public void Start(BrickContext context) { _session = new SteamSession(context, () => this, () => Host = ForgeBootstrap.CreateRuntimeHost("CTRL_Steam_Test"), () => this); _session.Start(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST, developmentAppId = 480 }, true); }
            public SteamObservation Start(uint expectedAppId) => new SteamObservation(null, false, false);
            public void Pump() => Pumps++;
            public void Dispose() { }
            public void Stop() => _session?.Stop();
        }
    }
}
