// Copy into Assets/Editor only in an explicitly marked disposable Unity fixture. Never opens windows or calls Steam.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

/// <summary>Actual package-version assembly selection and passive prerequisite proof, without native service activation.</summary>
public static class SteamBackendProbe
{
    [Serializable] private sealed class Result
    {
        public bool passed = false;
        public string unityVersion = null, wrapperVersion = null, sourceHash = null, sourceRoot = null, backendOutput = null, error = null;
        public string[] checks = null, backendDefines = null, backendSources = null;
    }
    private static double _deadline;
    public static void Run()
    {
        if (!File.Exists("ForgePrivateCompatibilityValidation.marker")) throw new InvalidOperationException("Explicit disposable fixture marker required.");
        _deadline = EditorApplication.timeSinceStartup + 60; EditorApplication.update += WhenIdle;
    }
    private static void WhenIdle()
    {
        if ((EditorApplication.isCompiling || EditorApplication.isUpdating) && EditorApplication.timeSinceStartup < _deadline) return;
        EditorApplication.update -= WhenIdle;
        var result = new Result { unityVersion = Application.unityVersion }; var checks = new List<string>();
        try
        {
            Require(!EditorApplication.isCompiling && !EditorApplication.isUpdating, "Editor reached actual idle");
            string[] args = Environment.GetCommandLineArgs(); int expectedAt = Array.IndexOf(args, "-steamExpectedVersion");
            Require(expectedAt >= 0 && expectedAt + 1 < args.Length, "Explicit expected version");
            var package = PackageInfo.GetAllRegisteredPackages().Single(item => item.name == "com.rlabrecque.steamworks.net");
            result.wrapperVersion = package.version; result.sourceHash = package.git?.hash; result.sourceRoot = package.resolvedPath;
            Require(package.version == args[expectedAt + 1], "Actual expected wrapper version selected");
            var graph = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            var backend = graph.Single(item => item.name == "Geurts.GameForge.Steam.Backend");
            result.backendOutput = backend.outputPath; result.backendDefines = backend.defines; result.backendSources = backend.sourceFiles;
            Require(backend.sourceFiles.Length == 2 && backend.assemblyReferences.Any(item => item.name == "com.rlabrecque.steamworks.net"), "Actual backend participates with both original source files and wrapper reference");
            bool maintained = package.version == "2025.164.2-geurts.1";
            Require(backend.defines.Contains(maintained ? "GEURTS_STEAMWORKS_GEURTS_UNITY66" : "GEURTS_STEAMWORKS_PINNED") && !backend.defines.Contains(maintained ? "GEURTS_STEAMWORKS_PINNED" : "GEURTS_STEAMWORKS_GEURTS_UNITY66"), "Exactly the intended assembly-local version symbol");
            string globals = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Standalone);
            Require(!globals.Split(';').Any(item => item == "GEURTS_STEAMWORKS_PINNED" || item == "GEURTS_STEAMWORKS_GEURTS_UNITY66" || item == "DISABLESTEAMWORKS"), "No forced global admission or feature-disable symbols");
            var loaded = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
            var backendAssembly = loaded.Single(item => item.GetName().Name == backend.name);
            Require(backendAssembly.GetType("Geurts.GameForge.Steam.Backend.SteamworksBackendFactory", false) != null && Path.GetFullPath(UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(backendAssembly)) == Path.GetFullPath(backend.outputPath), "Actual current backend factory loaded from matching graph output");
            foreach (var owner in new[] { new[] { "Geurts.GameForge.Steam.Editor", "Geurts.GameForge.Steam.Editor.SteamPrerequisiteInspector" }, new[] { "Geurts.GameForge.BigBang.Editor", "Geurts.GameForge.BigBang.Editor.SteamPrerequisite" } })
            {
                var type = loaded.Single(item => item.GetName().Name == owner[0]).GetType(owner[1], true);
                var method = type.GetMethod("Inspect", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                object[] values = { AssetDatabase.GetAllAssetPaths(), graph, null };
                Require((bool)method.Invoke(null, values), owner[0] + " real source/API/plugin/participation admission: " + values[2]);
            }
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
                Require(!process.Modules.Cast<System.Diagnostics.ProcessModule>().Any(item => item.ModuleName.Equals("steam_api64.dll", StringComparison.OrdinalIgnoreCase)), "No Steam native DLL loaded");
            result.passed = true;
        }
        catch (Exception error) { result.error = error.ToString(); }
        result.checks = checks.ToArray(); string[] command = Environment.GetCommandLineArgs(); int at = Array.IndexOf(command, "-steamBackendEvidence");
        string destination = at >= 0 && at + 1 < command.Length ? command[at + 1] : "SteamBackendProbe.json";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destination))); File.WriteAllText(destination, JsonUtility.ToJson(result, true));
        EditorApplication.Exit(result.passed ? 0 : 1);
        void Require(bool condition, string check) { if (!condition) throw new InvalidOperationException(check); checks.Add(check); }
    }
}
