// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Passive local admission for the original official or exact centrally admitted maintained wrapper; never invokes vendor or native methods.</summary>
    internal static class SteamPrerequisiteInspector
    {
        internal const string Id = "com.rlabrecque.steamworks.net", Version = "2025.164.1";
        internal const string Commit = "c21a8f0e31c56ae8707130967faf491f7dd7c0d8";
        internal const string Repository = "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net";
        internal const string Source = Repository + "#" + Commit;

        /// <summary>Checks current local wrapper provenance, plugin metadata and managed participation without activating Steam.</summary>
        /// <param name="paths">The project asset paths observed by the current Editor scan.</param>
        /// <param name="graph">The current Editor compiler participation evidence.</param>
        /// <param name="detail">Receives the local prerequisite result and its explanation.</param>
        /// <returns>True when the local prerequisite evidence is complete for the selected wrapper.</returns>
        internal static bool Inspect(string[] paths, UnityEditor.Compilation.Assembly[] graph, out string detail)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { detail = "Steam prerequisite evidence is pending while Unity imports or compiles. Check again when Unity is idle."; return false; }
            try
            {
                var package = PackageInfo.GetAllRegisteredPackages().SingleOrDefault(item => item.name == Id);
                if (package == null) { detail = "Missing Steamworks.NET. Add the tested immutable source through Package Manager. No Steam client or App ID is required."; return false; }
                bool official = package.version == Version && package.source == UnityEditor.PackageManager.PackageSource.Git && package.git?.hash == Commit &&
                    (package.packageId ?? "").StartsWith(Id + "@" + Repository + "#", StringComparison.Ordinal);
                System.Reflection.Assembly assembly = null;
                if (!official)
                {
                    const string unsupported = "Unsupported Steamworks.NET source/version or maintained-profile admission. Preserve the installation; use the original official pin or Compatibility's exact reviewed Windows x64 prepared source. Forge will not replace it.";
                    if (package.version != "2025.164.2-geurts.1" || package.source != UnityEditor.PackageManager.PackageSource.Git || string.IsNullOrEmpty(package.git?.hash))
                    { detail = unsupported; return false; }

                    // The maintained profile needs both assemblies. Use one local observation for both identities.
                    var selected = SelectLoadedAssemblies(UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies(), true);
                    if (!MaintainedSourceAdmitted(package.resolvedPath, selected.Compatibility, out detail))
                    { detail = unsupported; return false; }
                    assembly = selected.Wrapper;
                }
                string nativePath = "Packages/" + Id + "/Plugins/steam_api64.dll";
                var copies = paths.Where(path => string.Equals(Path.GetFileName(path), "steam_api64.dll", StringComparison.OrdinalIgnoreCase)).ToArray();
                string root = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                if (copies.Length != 1 || copies[0] != nativePath || File.Exists(Path.Combine(root, "steam_api64.dll")) || File.Exists(Path.Combine(root, "steam_api.dll")) ||
                    paths.Any(path => path.StartsWith("Assets/", StringComparison.Ordinal) && (Path.GetFileName(path) == "SteamManager.cs" || Path.GetFileName(path) == "Steam.cs")))
                { detail = "Conflicting or legacy Steam import detected. Review duplicate SDK/SteamManager files manually; Forge never deletes or takes over them."; return false; }
                var importer = AssetImporter.GetAtPath(nativePath) as PluginImporter;
                if (importer == null || !importer.isNativePlugin || importer.isPreloaded || !importer.GetCompatibleWithEditor() ||
                    importer.GetEditorData("OS") != "Windows" || importer.GetEditorData("CPU") != "x86_64" || !importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64) ||
                    importer.GetPlatformData(BuildTarget.StandaloneWindows64, "CPU") != "x86_64")
                { detail = "Steam native-plugin settings are incompatible or preloaded. Restore the pinned wrapper's Windows x64 importer settings and recompile; do not load it during preparation."; return false; }
                string binary = Path.Combine(package.resolvedPath, "Plugins/steam_api64.dll");
                if (!NativeMatches(binary)) { detail = "Steam x64 binary is unreadable, or has the wrong architecture. Restore the selected official Git package."; return false; }
                if (official) assembly = SelectLoadedAssemblies(UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies(), false).Wrapper;
                var participant = graph.SingleOrDefault(item => item.name == Id);
                if (assembly == null || participant == null || participant.sourceFiles.Length == 0 || !participant.sourceFiles.All(File.Exists) ||
                    !SourcesInPackage(participant.sourceFiles, package.resolvedPath) ||
                    !string.Equals(Path.GetFullPath(participant.outputPath), Path.GetFullPath(assembly.GetLoadedAssemblyPath()), StringComparison.OrdinalIgnoreCase))
                { detail = "Unknown Steam managed participation. Finish imports and successful current compilation, then check prerequisites again."; return false; }
                if (!HasApi(assembly)) { detail = "Incompatible Steamworks.NET managed API. Restore the tested source and compile successfully."; return false; }
                detail = "Available locally: Steamworks.NET " + package.version + ", SDK 1.64, " + (official ? "official Git pin" : "Compatibility-admitted maintained Git source") + ", current managed APIs and Windows x64 native-plugin metadata. Compilation is checked separately; native session, account and overlay are not checked.";
                if (File.Exists(Path.Combine(root, "steam_appid.txt"))) detail += " A development steam_appid.txt exists; it does not enable Steam or identify your game.";
                return true;
            }
            catch (Exception error) { detail = "Unknown Steam prerequisite evidence: " + error.Message + ". Restore readable package/import metadata and recheck."; return false; }
        }

        /// <summary>Selects unique managed participants from one current loaded assembly inventory.</summary>
        /// <param name="loaded">The loaded Editor assemblies to check.</param>
        /// <param name="includeCompatibility">Whether to select the maintained-source Compatibility owner as well.</param>
        /// <returns>The unique wrapper and optional Compatibility participants, with null for missing or ambiguous identities.</returns>
        internal static (System.Reflection.Assembly Wrapper, System.Reflection.Assembly Compatibility) SelectLoadedAssemblies(
            IEnumerable<System.Reflection.Assembly> loaded, bool includeCompatibility)
        {
            System.Reflection.Assembly wrapper = null, compatibility = null;
            int wrapperCount = 0, compatibilityCount = 0;
            foreach (var assembly in loaded)
            {
                string name = assembly.GetName().Name;
                if (name == Id) { wrapper = assembly; wrapperCount++; }
                else if (includeCompatibility && name == "Geurts.GameForge.Compatibility.Editor") { compatibility = assembly; compatibilityCount++; }
            }
            return (wrapperCount == 1 ? wrapper : null, compatibilityCount == 1 ? compatibility : null);
        }

        /// <summary>Checks normalized compiler inputs against one normalized package directory boundary.</summary>
        /// <param name="sourceFiles">The existing source files listed by the native compiler participant.</param>
        /// <param name="packageRoot">The package manager's resolved wrapper directory.</param>
        /// <returns>True when every source is inside the same resolved package directory.</returns>
        internal static bool SourcesInPackage(string[] sourceFiles, string packageRoot)
        {
            string prefix = Path.GetFullPath(packageRoot) + Path.DirectorySeparatorChar;
            foreach (string path in sourceFiles)
                if (!Path.GetFullPath(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        /// <summary>Delegates maintained-source and native target admission to its independent owner without executing vendor code.</summary>
        /// <param name="sourceRoot">The resolved maintained wrapper directory.</param>
        /// <param name="compatibility">The unique loaded Compatibility Editor participant.</param>
        /// <param name="detail">Receives the owner admission result or its limitation.</param>
        /// <returns>True if the Compatibility owner admits the exact maintained source and target.</returns>
        private static bool MaintainedSourceAdmitted(string sourceRoot, System.Reflection.Assembly compatibility, out string detail)
        {
            const string profile = "steamworks_net_2025_164_1_unity66_windows_x64";
            var owner = compatibility?.GetType("Geurts.GameForge.Compatibility.Editor.CompatibilityPreflight", false);
            var targetMethod = owner?.GetMethod("InspectNativeRequirements", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            var validateMethod = owner?.GetMethod("Validate", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(string) }, null);
            if (targetMethod == null || validateMethod == null)
            { detail = "The maintained wrapper requires the current independent Compatibility profile. Prepare and validate it explicitly; the original official pin remains separately supported."; return false; }
            object target = targetMethod.Invoke(null, new object[] { profile });
            if (!(target?.GetType().GetProperty("Satisfied")?.GetValue(target) is bool supported) || !supported)
            { detail = "The maintained wrapper requires Compatibility's verified Windows x64 target and 64-bit Windows Editor."; return false; }
            object result = validateMethod.Invoke(null, new object[] { profile, sourceRoot });
            if (!(result?.GetType().GetProperty("Admitted")?.GetValue(result) is bool admitted) || !admitted ||
                !(result.GetType().GetProperty("AlreadyCompatible")?.GetValue(result) is bool prepared) || !prepared)
            { detail = "Compatibility did not admit this exact prepared wrapper source. Preserve it and use the central explicit Validate/Prepare flow."; return false; }
            detail = "Compatibility admitted the exact maintained wrapper source and Windows x64 target."; return true;
        }

        /// <summary>Checks the required Steamworks managed type and member signatures without invoking vendor methods.</summary>
        /// <param name="assembly">The loaded managed Steamworks.NET assembly.</param>
        /// <returns>True when the required API shape and version agree.</returns>
        internal static bool HasApi(System.Reflection.Assembly assembly)
        {
            var api = assembly.GetType("Steamworks.SteamAPI", false);
            var init = api?.GetMethod("InitEx", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string).MakeByRefType() }, null);
            return init?.ReturnType.FullName == "Steamworks.ESteamAPIInitResult" &&
                api.GetMethod("RunCallbacks", Type.EmptyTypes)?.ReturnType == typeof(void) && api.GetMethod("Shutdown", Type.EmptyTypes)?.ReturnType == typeof(void) &&
                assembly.GetType("Steamworks.SteamUser", false)?.GetMethod("GetSteamID", Type.EmptyTypes)?.ReturnType.FullName == "Steamworks.CSteamID" &&
                assembly.GetType("Steamworks.SteamFriends", false)?.GetMethod("GetPersonaName", Type.EmptyTypes)?.ReturnType == typeof(string) &&
                assembly.GetType("Steamworks.GameOverlayActivated_t", false)?.GetField("m_bActive")?.FieldType == typeof(byte) &&
                (string)assembly.GetType("Steamworks.Version", false)?.GetField("SteamworksNETVersion")?.GetRawConstantValue() == Version;
        }

        /// <summary>Reads the binary header to verify native Windows x64 architecture.</summary>
        /// <param name="path">The local file or directory whose prerequisite evidence is checked.</param>
        /// <returns>True for the expected architecture in a readable PE binary.</returns>
        internal static bool NativeMatches(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            {
                if (stream.Length < 64 || reader.ReadUInt16() != 0x5a4d) return false;
                stream.Position = 0x3c; int offset = reader.ReadInt32();
                if (offset < 64 || offset > stream.Length - 6) return false;
                stream.Position = offset;
                if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != 0x8664) return false;
                return true;
            }
        }
    }
}
