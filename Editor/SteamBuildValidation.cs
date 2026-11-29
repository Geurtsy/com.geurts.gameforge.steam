// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Passive checks against the selected profile and actual output. Never switches targets or edits vendor files.</summary>
    public sealed class SteamBuildValidation : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private static string _customerConfiguration;
        private static string _customerBackend;
        public int callbackOrder => 2000;
        /// <summary>Reports configuration, backend and retained-scene preparation for the active profile.</summary>
        /// <returns>Actionable findings; an empty list does not establish native acceptance.</returns>
        public static List<string> CheckConfiguration()
        {
            var findings = new List<string>();
            try
            {
                var configuration = SteamPreparation.Load(); string invalid = configuration.Validate(); if (invalid.Length > 0) findings.Add(invalid);
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) findings.Add("Select a Windows x64 Build Profile explicitly. This tool never switches targets.");
                string backend = WindowsBackendName(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone));
                if (!SteamCompatibility.SupportsWindowsBackend(backend)) findings.Add("Select Mono or IL2CPP in the Windows x64 Build Profile.");
                else if (configuration.windowsBackend != backend) findings.Add("Steam configuration selects " + configuration.windowsBackend + " but the Windows x64 Build Profile uses " + backend + ". Review and save matching Steam configuration before building.");
                BuildProfile profile = BuildProfile.GetActiveBuildProfile();
                var scenes = (profile != null && profile.overrideGlobalScenes ? profile.scenes : EditorBuildSettings.globalScenes).Where(scene => scene.enabled).ToArray();
                if (scenes.Length < 2 || Path.GetFileNameWithoutExtension(scenes[0].path) != "SCN_BigBang" || Path.GetFileNameWithoutExtension(scenes[1].path) != "SCN_DevPlayground")
                    findings.Add("The selected profile must enable SCN_BigBang first and SCN_DevPlayground second. Use God's bootstrap setup explicitly.");
                InspectSavedBootstrap(findings);
                if (configuration.mode != STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT && !SteamPreparation.Inspect(out string detail)) findings.Add(detail);
            }
            catch (Exception error) { findings.Add("Steam build evidence is unavailable: " + error.Message); }
            return findings;
        }
        /// <summary>Checks the saved bootstrap scene in a preview and records missing or ambiguous runtime ownership.</summary>
        /// <param name="findings">Receives the actionable findings from the saved scene check.</param>
        private static void InspectSavedBootstrap(List<string> findings)
        {
            Scene preview = default;
            try
            {
                string path = BuildForgeSetup.BootScenePath;
                if (!File.Exists(path)) { findings.Add("Missing retained bootstrap scene. Use God's bootstrap setup."); return; }
                var loaded = SceneManager.GetSceneByPath(path);
                if (loaded.isLoaded && loaded.isDirty) { findings.Add("Save the authored bootstrap scene before building."); return; }
                preview = EditorSceneManager.OpenPreviewScene(path);
                var owners = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ForgeBootstrap>(true)).ToArray();
                if (owners.Length != 1 || !owners[0].isActiveAndEnabled) findings.Add("SCN_BigBang requires exactly one enabled authored ForgeBootstrap.");
            }
            catch (Exception error) { findings.Add("Saved bootstrap could not be inspected: " + error.Message); }
            finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
        }
        /// <summary>Maps the current Windows scripting backend to the persisted Steam preparation label.</summary>
        /// <param name="backend">The actual scripting backend selected for the Windows build.</param>
        /// <returns>The label used for comparison with the saved build profile.</returns>
        private static string WindowsBackendName(ScriptingImplementation backend) => backend == ScriptingImplementation.Mono2x ? "Mono" : backend.ToString();
        /// <summary>Rejects an unsupported actual build without editing its settings.</summary>
        /// <param name="report">Unity's actual build request.</param>
        public void OnPreprocessBuild(BuildReport report)
        {
            _customerConfiguration = null;
            _customerBackend = null;
            if (!SteamPreparation.Store.Read(SteamBrick.PackageId).enabled) return;
            var findings = CheckConfiguration();
            if (report.summary.platform != BuildTarget.StandaloneWindows64) findings.Add("Steam preparation supports Windows x64 only.");
            var configuration = SteamPreparation.Load();
            if (configuration.mode == STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH)
            {
                if ((report.summary.options & BuildOptions.Development) != 0) findings.Add("Customer builds must disable Development Build.");
                string root = Path.GetDirectoryName(report.summary.outputPath); SteamDistribution.RegularPath(root);
                if (File.Exists(Path.Combine(root, SteamDistribution.ReceiptName))) findings.Add("Use a fresh customer output directory; an earlier build receipt is preserved.");
                string defaultsPath = "Assets/_Generated/GeurtsGameForge/Resources/GeurtsBrickDefaults.json";
                var bundle = File.Exists(defaultsPath) ? UnityEngine.JsonUtility.FromJson<BrickSettingsBundle>(File.ReadAllText(defaultsPath)) : null;
                var module = bundle?.bricks?.SingleOrDefault(record => record.id == SteamBrick.PackageId);
                if (module == null || !module.enabled || UnityEngine.JsonUtility.ToJson(UnityEngine.JsonUtility.FromJson<SteamConfiguration>(module.json)) != UnityEngine.JsonUtility.ToJson(configuration)) findings.Add("Generated player defaults do not match the explicitly enabled customer configuration. Reconcile and build again.");
                _customerConfiguration = UnityEngine.JsonUtility.ToJson(configuration);
                _customerBackend = WindowsBackendName(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone));
            }
            if (findings.Count > 0) throw new BuildFailedException(string.Join("\n", findings));
        }
        /// <summary>Checks the produced x64 plugin and rejects accidentally staged development App ID files.</summary>
        /// <param name="report">Unity's actual build output.</param>
        public void OnPostprocessBuild(BuildReport report)
        {
            if (!SteamPreparation.Store.Read(SteamBrick.PackageId).enabled) return;
            string root = Path.GetDirectoryName(report.summary.outputPath);
            string data = Path.Combine(root, Path.GetFileNameWithoutExtension(report.summary.outputPath) + "_Data");
            var copies = Directory.Exists(data) ? Directory.GetFiles(data, "steam_api64.dll", SearchOption.AllDirectories) : Array.Empty<string>();
            bool wrapper = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Any(package => package.name == SteamCompatibility.PackageId);
            if (wrapper && (copies.Length != 1 || !SteamPrerequisiteInspector.NativeMatches(copies[0])) || !wrapper && copies.Length != 0 || File.Exists(Path.Combine(root, "steam_api64.dll")) || File.Exists(Path.Combine(root, "steam_api.dll")) || Directory.Exists(data) && Directory.GetFiles(data, "steam_api.dll", SearchOption.AllDirectories).Length > 0)
                throw new BuildFailedException("Actual Steam native output differs from the tested plugin profile. Inspect the staged output and vendor importer settings; Forge did not repair it.");
            if (File.Exists(Path.Combine(root, "steam_appid.txt"))) throw new BuildFailedException("A development steam_appid.txt is staged beside the player. Reconcile the output explicitly; Forge never treats it as a customer identity or distributes it automatically.");
            if (_customerConfiguration != null)
            {
                var configuration = UnityEngine.JsonUtility.FromJson<SteamConfiguration>(_customerConfiguration);
                if (copies.Length != 1 || !string.Equals(Path.GetFullPath(copies[0]), Path.GetFullPath(Path.Combine(data, "Plugins/x86_64/steam_api64.dll")), StringComparison.OrdinalIgnoreCase)) throw new BuildFailedException("Customer output requires the exact x64 Steam plugin in the tested Unity output location.");
                SteamDistribution.Inventory(root);
                var receipt = new SteamDistribution.Receipt { packageVersion = SteamBrick.PackageVersion, appId = configuration.customerAppId, mode = configuration.mode.ToString(), backend = _customerBackend, sdkCommit = SteamCompatibility.Commit, nativeAcceptanceVerified = false };
                using (var stream = new FileStream(Path.Combine(root, SteamDistribution.ReceiptName), FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false))) writer.Write(UnityEngine.JsonUtility.ToJson(receipt, true));
                _customerConfiguration = null;
                _customerBackend = null;
            }
        }
    }
}
