// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Authored account-free SteamPipe preparation. IDs stay zero until assigned in Steamworks.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Steam/Distribution Profile", fileName = "DATA_SteamDistribution")]
    public sealed class SteamDistributionProfile : ScriptableObject
    {
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("Your assigned real game AppID. Zero produces an unresolved template, never an upload-ready script.")]
        public uint appId;
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("Your assigned Windows depot ID. Zero remains unresolved; this tool does not create a depot.")]
        public uint windowsDepotId;
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("Absolute path of the clean Windows x64 Mono player executable. Leave empty to prepare an unresolved template before a build exists.")]
        public string playerExecutable = "";
        [ForgeSection("SteamPipe"), BoxGroup("SteamPipe/Values", false), Tooltip("One create-only draft folder under this project's Builds/SteamPipeDrafts. Use a fresh lower_snake_case ID for each review.")]
        public string draftId = "first_review";
        /// <summary>Checks authored values without starting Steam, building or uploading.</summary>
        /// <returns>Blocking authored-field findings, or null; missing partner IDs remain template placeholders.</returns>
        public string ConfigurationIssue() => appId == 480 || windowsDepotId == 480 ? "Sample AppID/depot 480 cannot identify your product." : !SteamDistribution.ValidId(draftId) ? "Use a fresh lower_snake_case draft ID up to 48 characters." : null;
    }
    [CustomEditor(typeof(SteamDistributionProfile)), CanEditMultipleObjects]
    internal sealed class SteamDistributionProfileEditor : ForgeThemedEditor
    {
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (var targetObject in targets)
            {
                var profile = (SteamDistributionProfile)targetObject; string issue = profile.ConfigurationIssue();
                yield return ForgeAuthoringObjectResult.Checked(profile, issue == null ? Array.Empty<ForgeAuthoringFinding>() : new[] { ForgeAuthoringFinding.Detailed("SteamPipe", "Distribution draft", issue, ruleId: "steam_distribution_profile", ownerPackageId: SteamBrick.PackageId).ForObject(profile) });
            }
        }
    }
    /// <summary>Frozen local content review for a create-only draft. It is never upload or release approval.</summary>
    public sealed class SteamDistributionReview
    {
        public string ProfileJson { get; }
        public string OutputDirectory { get; }
        public string Fingerprint { get; }
        public string Finding { get; }
        public bool TemplateOnly { get; }
        internal SteamDistributionReview(string json, string output, string fingerprint, string finding, bool template)
        { ProfileJson = json; OutputDirectory = output; Fingerprint = fingerprint; Finding = finding; TemplateOnly = template; }
    }
    /// <summary>Passive artifact inventory and reviewed SteamPipe drafts. Never authenticates, invokes steamcmd or sets a branch live.</summary>
    public static class SteamDistribution
    {
        internal static bool ValidId(string id) => id != null && id.Length <= 48 && System.Text.RegularExpressions.Regex.IsMatch(id, "\\A[a-z][a-z0-9]*(?:_[a-z0-9]+)*\\z");
        /// <summary>Freezes the authored profile and exact current content without creating any files.</summary>
        /// <param name="profile">An explicit owned distribution asset or transient draft.</param>
        /// <returns>Review with placeholders when partner IDs or player content are not yet available.</returns>
        public static SteamDistributionReview Review(SteamDistributionProfile profile)
        {
            string json = profile ? JsonUtility.ToJson(profile) : "";
            string output = profile && ValidId(profile.draftId) ? Path.Combine(SteamPreparation.ProjectRoot, "Builds/SteamPipeDrafts", profile.draftId) : "";
            bool template = !profile || profile.appId == 0 || profile.windowsDepotId == 0 || string.IsNullOrEmpty(profile.playerExecutable);
            try
            {
                string finding = SteamPreparation.Gate() ?? profile?.ConfigurationIssue() ?? (profile ? "" : "Select a distribution profile.");
                if (finding.Length > 0) return new SteamDistributionReview(json, output, "", finding, template);
                RegularPath(output); if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Draft destination already exists. Choose a fresh draft ID; existing files are preserved.");
                string content = "unresolved";
                if (!string.IsNullOrEmpty(profile.playerExecutable))
                {
                    string executable = Path.GetFullPath(profile.playerExecutable); RegularPath(executable);
                    string root = Path.GetDirectoryName(executable);
                    if (!executable.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || root.StartsWith(output + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose a Windows executable and keep SteamPipe drafts outside the player content directory.");
                    if (!File.Exists(executable) || !Directory.Exists(Path.Combine(root, Path.GetFileNameWithoutExtension(executable) + "_Data"))) throw new IOException("Select an existing standalone player and its matching _Data directory.");
                    content = Inventory(root);
                    if (!template) VerifyCustomerReceipt(root, profile.appId, content);
                    else if (Directory.GetFiles(root, "steam_appid.txt", SearchOption.AllDirectories).Length > 0) throw new IOException("Development steam_appid.txt is present. Preserve it outside customer content before drafting.");
                }
                return new SteamDistributionReview(json, output, Hash(json + "\n" + content + "\n" + SteamPreparation.Gate()), "", template);
            }
            catch (Exception error) { return new SteamDistributionReview(json, output, "", error.Message, template); }
        }
        /// <summary>Creates a reviewed preview-only VDF draft and inventory. Rechecks content and refuses overwrites.</summary>
        /// <param name="review">The successful exact current review.</param>
        /// <returns>Saved draft paths with native/distribution evidence still unverified.</returns>
        public static ForgeOperationResult Save(SteamDistributionReview review)
        {
            SteamDistributionProfile profile = null;
            var created = new List<string>();
            try
            {
                if (review == null || review.Finding.Length > 0) throw new InvalidOperationException(review?.Finding ?? "Review a distribution profile first.");
                profile = ScriptableObject.CreateInstance<SteamDistributionProfile>(); JsonUtility.FromJsonOverwrite(review.ProfileJson, profile);
                var current = Review(profile);
                if (current.Finding.Length > 0 || current.Fingerprint != review.Fingerprint || current.OutputDirectory != review.OutputDirectory) throw new InvalidOperationException(current.Finding.Length > 0 ? current.Finding : "Profile or player content changed. Review again before creating the draft.");
                Directory.CreateDirectory(review.OutputDirectory);
                string app = profile.appId == 0 ? "REPLACE_GAME_APP_ID" : profile.appId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string depot = profile.windowsDepotId == 0 ? "REPLACE_WINDOWS_DEPOT_ID" : profile.windowsDepotId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string content = string.IsNullOrEmpty(profile.playerExecutable) ? "REPLACE_CONTENT_ROOT" : Path.GetDirectoryName(Path.GetFullPath(profile.playerExecutable)).Replace('\\', '/');
                string appVdf = "\"AppBuild\"\n{\n  \"AppID\" \"" + app + "\"\n  \"Desc\" \"Forge reviewed preview draft\"\n  \"Preview\" \"1\"\n  \"ContentRoot\" \"" + Vdf(content) + "\"\n  \"BuildOutput\" \"../steam_cache/" + profile.draftId + "\"\n  \"Depots\"\n  {\n    \"" + depot + "\" \"depot_build.vdf\"\n  }\n}\n";
                string depotVdf = "\"DepotBuild\"\n{\n  \"DepotID\" \"" + depot + "\"\n  \"FileMapping\"\n  {\n    \"LocalPath\" \"*\"\n    \"DepotPath\" \".\"\n    \"recursive\" \"1\"\n  }\n  \"FileExclusion\" \"steam_appid.txt\"\n  \"FileExclusion\" \"*.Tests.dll\"\n  \"FileExclusion\" \"nunit.framework.dll\"\n  \"FileExclusion\" \".env\"\n}\n";
                Create(review.OutputDirectory, "app_build.template.vdf", appVdf, created); Create(review.OutputDirectory, "depot_build.vdf", depotVdf, created);
                Create(review.OutputDirectory, "REVIEW.txt", "SteamPipe preparation only. Preview=1; no SetLive, credentials or upload runner.\n" + (review.TemplateOnly ? "Unresolved partner IDs/content: replace placeholders after Steamworks onboarding.\n" : "Customer artifact receipt matches this local inventory. Steam launch, overlay, cloud, achievements, depot installation and clean-machine acceptance remain pending.\n") + "Review filters and depot ownership in Steamworks before manually using Valve's uploader.\nFingerprint: " + review.Fingerprint + "\n", created);
                if (!string.IsNullOrEmpty(profile.playerExecutable)) Create(review.OutputDirectory, "content_inventory.txt", Inventory(Path.GetDirectoryName(Path.GetFullPath(profile.playerExecutable))), created);
                return new ForgeOperationResult(SteamBrick.PackageId, "create_steam_distribution_draft", FORGE_OPERATION_STATUS.SUCCEEDED, "Created a reviewed preview-only SteamPipe " + (review.TemplateOnly ? "template with unresolved prerequisites." : "draft. Steam distribution acceptance remains unverified."), created.Select(ForgeTarget.File), FORGE_VERIFICATION.UNKNOWN);
            }
            catch (Exception error) { return new ForgeOperationResult(SteamBrick.PackageId, "create_steam_distribution_draft", FORGE_OPERATION_STATUS.BLOCKED, error.Message + (created.Count > 0 ? " Partial draft files remain for explicit review; nothing was uploaded." : ""), created.Select(ForgeTarget.File), FORGE_VERIFICATION.UNKNOWN); }
            finally { if (profile) UnityEngine.Object.DestroyImmediate(profile); }
        }
        private static string Vdf(string value) { if (value.IndexOfAny(new[] { '"', '\r', '\n', '\0' }) >= 0) throw new IOException("VDF paths cannot contain quotes or control characters."); return value; }
        private static void Create(string directory, string fileName, string text, List<string> created)
        {
            string path = Path.Combine(directory, fileName); RegularPath(path);
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) writer.Write(text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
            created.Add(path);
        }
        internal static void RegularPath(string path)
        {
            string current = Path.GetFullPath(path);
            if (current.Length >= 260) throw new IOException("Move the draft/build to a shorter path before preparation (under 260 characters).");
            while (!string.IsNullOrEmpty(current))
            {
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("Steam preparation refuses redirected paths: " + current);
                current = Path.GetDirectoryName(current);
            }
        }
        internal const string ReceiptName = "forge_steam_build.json";
        internal static string Inventory(string root)
        {
            RegularPath(root);
            var entries = new List<string>(); var directories = new Stack<string>(); directories.Push(root);
            while (directories.Count > 0)
            {
                string directory = directories.Pop(); RegularPath(directory);
                foreach (string child in Directory.GetDirectories(directory)) { RegularPath(child); directories.Push(child); }
                foreach (string file in Directory.GetFiles(directory))
                {
                    RegularPath(file); string relative = file.Substring(root.Length + 1).Replace('\\', '/');
                    if (relative == ReceiptName) continue;
                    string name = Path.GetFileName(file);
                    if (name.Equals("steam_appid.txt", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".Tests.dll", StringComparison.OrdinalIgnoreCase) || new[] { "nunit.framework.dll", "UnityEngine.TestRunner.dll", "UnityEditor.TestRunner.dll", ".env", "config.vdf", "loginusers.vdf" }.Contains(name, StringComparer.OrdinalIgnoreCase) || name.StartsWith("ssfn", StringComparison.OrdinalIgnoreCase)) throw new IOException("Excluded development/account/test artifact: " + relative);
                    using (var stream = File.OpenRead(file)) using (var sha = SHA256.Create()) entries.Add(relative + ":" + stream.Length + ":" + BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant());
                    if (entries.Count > 100000) throw new IOException("Artifact inventory exceeds the supported file limit.");
                }
            }
            entries.Sort(StringComparer.Ordinal); return string.Join("\n", entries);
        }
        internal static string Hash(string text) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        [Serializable] internal sealed class Receipt { public int schemaVersion = 1; public string packageVersion; public uint appId; public string mode; public string backend; public string sdkCommit; public string inventorySha256; public bool nativeAcceptanceVerified; }
        internal static void VerifyCustomerReceipt(string root, uint appId, string inventory)
        {
            string path = Path.Combine(root, ReceiptName); RegularPath(path);
            if (!File.Exists(path)) throw new IOException("A real-ID draft requires a clean customer-mode build receipt from this owner; build explicitly before drafting.");
            if (new FileInfo(path).Length > 8192) throw new IOException("Customer build receipt is oversized.");
            var receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(path));
            if (receipt == null || receipt.schemaVersion != 1 || receipt.packageVersion != "0.2.0" || receipt.appId != appId || receipt.appId == 0 || receipt.appId == 480 || receipt.mode != STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH.ToString() || receipt.backend != "Mono" || receipt.sdkCommit != SteamCompatibility.Commit || receipt.inventorySha256 != Hash(inventory) || receipt.nativeAcceptanceVerified) throw new IOException("Customer receipt does not match this AppID, supported build profile and exact current artifacts. Rebuild into a fresh directory.");
        }
    }
}
