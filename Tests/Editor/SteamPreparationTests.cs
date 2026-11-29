// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    /// <summary>Exercises local Steam preparation and managed wrapper evidence in an isolated Editor fixture.</summary>
    internal sealed class SteamPreparationTests
    {
        private byte[] _saved;
        /// <summary>Native SDK admission checks x64 PE structure without an exact binary checksum or length.</summary>
        [TestCase((ushort)0x8664, true), TestCase((ushort)0x014c, false)]
        public void NativeBinaryUsesArchitectureWithoutChecksum(ushort architecture, bool expected)
        {
            string path = Path.Combine(Path.GetTempPath(), "ggf_pe_" + Guid.NewGuid().ToString("N") + ".dll");
            try
            {
                using (var stream = new FileStream(path, FileMode.CreateNew))
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write((ushort)0x5a4d); stream.Position = 0x3c; writer.Write(64);
                    stream.Position = 64; writer.Write((uint)0x4550); writer.Write(architecture); writer.Write(new byte[37]);
                }
                Assert.That(SteamPrerequisiteInspector.NativeMatches(path), Is.EqualTo(expected));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
        /// <summary>Accepts explicit local IL2CPP configuration without activating or claiming a native Steam session.</summary>
        [Test] public void Il2CppLocalConfigurationUsesTheSharedReviewAndSavePath()
        {
            var review = SteamPreparation.Review(new SteamConfiguration { windowsBackend = "IL2CPP" });
            Assert.That(review.CanCommit, Is.True, review.Finding);
            var result = SteamPreparation.Save(review);
            Assert.That(result.Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED), result.Detail);
            Assert.That(SteamPreparation.Load().windowsBackend, Is.EqualTo("IL2CPP"));
            Assert.That(SteamPreparation.Load().mode, Is.EqualTo(STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT));
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(), Is.Empty);
        }
        /// <summary>Checks both real profile selections and rejects mismatched saved settings without changing either selection.</summary>
        [TestCase(ScriptingImplementation.Mono2x, "Mono"), TestCase(ScriptingImplementation.IL2CPP, "IL2CPP")]
        public void BuildPreparationRequiresTheActualBackendToMatchSavedConfiguration(ScriptingImplementation backend, string label)
        {
            var original = UnityEditor.PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone);
            try
            {
                UnityEditor.PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, backend);
                SteamPreparation.Store.Save(SteamBrick.PackageId, new SteamConfiguration { windowsBackend = label });
                Assert.That(SteamBuildValidation.CheckConfiguration().Any(finding => finding.Contains("backend") || finding.Contains("Build Profile uses")), Is.False);
                SteamPreparation.Store.Save(SteamBrick.PackageId, new SteamConfiguration { windowsBackend = label == "Mono" ? "IL2CPP" : "Mono" });
                Assert.That(SteamBuildValidation.CheckConfiguration().Any(finding => finding.Contains("Build Profile uses " + label)), Is.True);
                Assert.That(UnityEditor.PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone), Is.EqualTo(backend));
            }
            finally { UnityEditor.PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, original); }
        }
        /// <summary>Waits for the real Editor's idle transition before testing explicit authoring admission.</summary>
        [UnitySetUp] public IEnumerator AwaitIdle()
        {
            yield return null;
            double deadline = EditorApplication.timeSinceStartup + 20;
            while ((EditorApplication.isCompiling || EditorApplication.isUpdating) && EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert.That(EditorApplication.isCompiling || EditorApplication.isUpdating, Is.False, "The disposable Editor did not reach idle authoring state.");
        }
        /// <summary>Preserves the isolated fixture's saved defaults before each explicit mutation test.</summary>
        [SetUp] public void SetUp()
        {
            if (!File.Exists(Path.Combine(SteamPreparation.ProjectRoot, "stage2_fixture.txt"))) Assert.Ignore("Requires an explicitly disposable Stage 2 fixture.");
            _saved = File.Exists(SteamPreparation.SettingsPath) ? File.ReadAllBytes(SteamPreparation.SettingsPath) : null;
            if (_saved != null) File.Delete(SteamPreparation.SettingsPath);
        }
        /// <summary>Restores only the isolated fixture's original settings file.</summary>
        [TearDown] public void TearDown()
        {
            if (_saved != null) File.WriteAllBytes(SteamPreparation.SettingsPath, _saved);
            else if (File.Exists(SteamPreparation.SettingsPath)) File.Delete(SteamPreparation.SettingsPath);
        }
        /// <summary>Exercises shared review, atomic save and next-launch defaults without creating a native host.</summary>
        [Test] public void ExplicitLocalReviewAndSavePreservesDefaultNativeOff()
        {
            var review = SteamPreparation.Review(new SteamConfiguration()); Assert.That(review.Finding, Is.Empty);
            var result = SteamPreparation.Save(review); Assert.That(result.Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED), result.Detail);
            Assert.That(SteamPreparation.Load().mode, Is.EqualTo(STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT));
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(), Is.Empty);
        }
        /// <summary>Rejects a save if another author changes saved evidence after review.</summary>
        [Test] public void ChangedSavedStateRejectsStaleReviewWithoutOverwritingNewValues()
        {
            var review = SteamPreparation.Review(new SteamConfiguration()); Assert.That(review.CanCommit, Is.True, review.Finding);
            SteamPreparation.Store.Save(SteamBrick.PackageId, new SteamConfiguration { developmentAppId = 123 });
            byte[] before = File.ReadAllBytes(SteamPreparation.SettingsPath); var result = SteamPreparation.Save(review);
            Assert.That(result.Status, Is.EqualTo(FORGE_OPERATION_STATUS.BLOCKED)); Assert.That(File.ReadAllBytes(SteamPreparation.SettingsPath), Is.EqualTo(before));
        }
        /// <summary>Leaves malformed existing configuration untouched instead of replacing it with defaults.</summary>
        [Test] public void MalformedSavedSettingsCannotBeOverwrittenByAFreshDraft()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SteamPreparation.SettingsPath)); File.WriteAllText(SteamPreparation.SettingsPath, "malformed saved data");
            var review = SteamPreparation.Review(new SteamConfiguration()); Assert.That(review.CanCommit, Is.False);
            Assert.That(SteamPreparation.Save(review).Status, Is.EqualTo(FORGE_OPERATION_STATUS.BLOCKED)); Assert.That(File.ReadAllText(SteamPreparation.SettingsPath), Is.EqualTo("malformed saved data"));
        }
        /// <summary>Freezes the caller's reviewed draft so later edits cannot change the requested save.</summary>
        [Test] public void ReviewFreezesCallerDraftAndRejectsUnsupportedModes()
        {
            var draft = new SteamConfiguration(); var review = SteamPreparation.Review(draft); draft.mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST;
            Assert.That(JsonUtility.FromJson<SteamConfiguration>(review.Json).mode, Is.EqualTo(STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT));
            Assert.That(SteamPreparation.Review(draft).CanCommit, Is.False); draft.mode = STEAM_EXECUTION_MODE.CUSTOMER_LAUNCH_DEFERRED;
            Assert.That(SteamPreparation.Review(draft).CanCommit, Is.False);
        }
        /// <summary>Discovery remains descriptive and performs no save, host creation or native attempt.</summary>
        [Test] public void SupportedDescriptorsDoNotExecuteProjectWork()
        {
            var operations = new SteamAutomationProvider().Operations().ToArray(); var steps = new SteamSetupProvider().GetSteps().ToArray();
            Assert.That(operations.Select(value => value.Id), Is.EquivalentTo(new[] { "inspect_sources", "inspect_steam_preparation", "save_steam_configuration", "create_steam_distribution_draft" }));
            Assert.That(steps.Single().Dependencies, Is.Empty); Assert.That(File.Exists(SteamPreparation.SettingsPath), Is.False);
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(), Is.Empty);
        }
        /// <summary>The detached authoring surface exposes all workflows without opening a native window or saving data.</summary>
        [Test] public void PassiveWindowProvidesHelpAndConfigurationWithNoSaveSideEffect()
        {
            var window = ScriptableObject.CreateInstance<SteamWindow>();
            try
            {
                window.CreateGUI();
                foreach (string tab in new[] { "overview", "configuration", "services", "distribution", "validation", "help" }) Assert.That(window.rootVisualElement.Q<Button>("steam_tab_" + tab), Is.Not.Null);
                typeof(SteamWindow).GetField("_tab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(window, "Configuration"); window.CreateGUI();
                Assert.That(window.rootVisualElement.Q<Button>("steam_save_configuration"), Is.Not.Null); Assert.That(window.rootVisualElement.Query<IMGUIContainer>().ToList().Count, Is.EqualTo(1));
                Assert.That(File.Exists(SteamPreparation.SettingsPath), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>A malformed settings file keeps the Help route reachable without destructive replacement.</summary>
        [Test] public void PassiveWindowPreservesMalformedSavedSettings()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SteamPreparation.SettingsPath)); File.WriteAllText(SteamPreparation.SettingsPath, "malformed settings");
            var window = ScriptableObject.CreateInstance<SteamWindow>();
            try { window.CreateGUI(); Assert.That(window.rootVisualElement.Q<Button>("steam_tab_help"), Is.Not.Null); Assert.That(File.ReadAllText(SteamPreparation.SettingsPath), Is.EqualTo("malformed settings")); }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>Invalid drafts remain discoverable before Configuration is opened and clear when corrected.</summary>
        [Test] public void InactiveConfigurationTabReportsCurrentDraftAndClearsAfterCorrection()
        {
            var window = ScriptableObject.CreateInstance<SteamWindow>();
            try
            {
                window.CreateGUI(); var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var view = (SteamSettingsView)typeof(SteamWindow).GetField("_view", flags).GetValue(window);
                view.configuration.mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST;
                typeof(SteamWindow).GetMethod("Changed", flags).Invoke(window, null);
                Assert.That(window.rootVisualElement.Query<Label>().ToList().Any(label => label.text.Contains("Configuration: Error")), Is.True);
                view.configuration.mode = STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT;
                typeof(SteamWindow).GetMethod("Changed", flags).Invoke(window, null);
                Assert.That(window.rootVisualElement.Query<Label>().ToList().Any(label => label.text.Contains("Configuration: Error")), Is.False);
                Assert.That(File.Exists(SteamPreparation.SettingsPath), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        /// <summary>The real installed wrapper's local metadata can be checked without native activation.</summary>
        [Test] public void InstalledWrapperHasCompatibleCurrentPassiveEvidence()
        {
            Assert.That(SteamPreparation.Inspect(out string detail), Is.True, detail);
            Assert.That(detail, Does.Contain("native session, account and overlay are not checked"));
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(), Is.Empty);
        }
    }
    /// <summary>Exercises repeated local Steam startup across native Unity reload settings.</summary>
    internal sealed class SteamReloadTests
    {
        private static string ReloadKey => "Geurts.Steam.ReloadValidation." + TestContext.CurrentContext.Test.Name + ".";
        /// <summary>Verifies default local startup with ordinary domain and scene reloads.</summary>
        [UnityTest] public IEnumerator LocalModeSurvivesOrdinaryReloads() => VerifyLocal(EnterPlayModeOptions.None);
        /// <summary>Verifies local capability replacement across repeated Play without domain reload.</summary>
        [UnityTest] public IEnumerator LocalModeSurvivesDisabledDomainReload() => VerifyLocal(EnterPlayModeOptions.DisableDomainReload);
        /// <summary>Verifies local startup while the authored scenes survive Play entry.</summary>
        [UnityTest] public IEnumerator LocalModeSurvivesDisabledSceneReload() => VerifyLocal(EnterPlayModeOptions.DisableSceneReload);
        /// <summary>Verifies repeated local startup when both Unity reloads are disabled.</summary>
        [UnityTest] public IEnumerator LocalModeSurvivesBothReloadsDisabled() => VerifyLocal(EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload);
        /// <summary>Runs local-only startup under the selected reload options and restores the fixture afterward.</summary>
        /// <param name="options">The Unity reload options tested by the local startup fixture.</param>
        /// <returns>The coroutine coordinating Editor and Play Mode transitions.</returns>
        private IEnumerator VerifyLocal(EnterPlayModeOptions options)
        {
            if (!File.Exists(Path.Combine(SteamPreparation.ProjectRoot, "stage2_fixture.txt")) || !File.Exists(BuildForgeSetup.BootScenePath))
                Assert.Ignore("Requires the explicitly prepared disposable Stage 2 bootstrap fixture.");
            // Unity's test runner restores the iterator program counter after a domain reload, not its local variables.
            // Persist the loop and restoration evidence outside the managed domain before yielding.
            SessionState.SetBool(ReloadKey + "saved", File.Exists(SteamPreparation.SettingsPath));
            SessionState.SetString(ReloadKey + "settings", File.Exists(SteamPreparation.SettingsPath) ? Convert.ToBase64String(File.ReadAllBytes(SteamPreparation.SettingsPath)) : "");
            SessionState.SetString(ReloadKey + "start", EditorSceneManager.playModeStartScene ? AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) : "");
            SessionState.SetBool(ReloadKey + "enabled", EditorSettings.enterPlayModeOptionsEnabled); SessionState.SetInt(ReloadKey + "options", (int)EditorSettings.enterPlayModeOptions); SessionState.SetInt(ReloadKey + "pass", 0);
            try
            {
                SteamPreparation.Store.Save(SteamBrick.PackageId, new SteamConfiguration());
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildForgeSetup.BootScenePath);
                EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = options;
                while (SessionState.GetInt(ReloadKey + "pass", 0) < 2)
                {
                    yield return new EnterPlayMode(); yield return null; yield return null;
                    Assert.That(BrickHost.Current.TryGet<IForgePlatformStatus>(out var status), Is.True);
                    Assert.That(status.Snapshot.ProviderId, Is.EqualTo("steam")); Assert.That(status.Snapshot.Availability, Is.EqualTo(FORGE_PLATFORM_AVAILABILITY.UNCONFIGURED));
                    Assert.That(status.Snapshot.NativeSessionReady, Is.False); Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(), Is.Empty);
                    using (var process = System.Diagnostics.Process.GetCurrentProcess())
                        Assert.That(process.Modules.Cast<System.Diagnostics.ProcessModule>().Any(module => module.ModuleName.Equals("steam_api64.dll", StringComparison.OrdinalIgnoreCase)), Is.False);
                    yield return new ExitPlayMode();
                    SessionState.SetInt(ReloadKey + "pass", SessionState.GetInt(ReloadKey + "pass", 0) + 1);
                }
            }
            finally
            {
                string start = SessionState.GetString(ReloadKey + "start", ""); EditorSceneManager.playModeStartScene = start.Length > 0 ? AssetDatabase.LoadAssetAtPath<SceneAsset>(start) : null;
                EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt(ReloadKey + "options", 0); EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool(ReloadKey + "enabled", false);
                if (SessionState.GetBool(ReloadKey + "saved", false)) File.WriteAllBytes(SteamPreparation.SettingsPath, Convert.FromBase64String(SessionState.GetString(ReloadKey + "settings", "")));
                else if (File.Exists(SteamPreparation.SettingsPath)) File.Delete(SteamPreparation.SettingsPath);
                SessionState.EraseBool(ReloadKey + "saved"); SessionState.EraseString(ReloadKey + "settings"); SessionState.EraseString(ReloadKey + "start"); SessionState.EraseBool(ReloadKey + "enabled"); SessionState.EraseInt(ReloadKey + "options"); SessionState.EraseInt(ReloadKey + "pass");
            }
        }
    }
}
