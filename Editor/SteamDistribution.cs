// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Shows read-only distribution profile eligibility through the shared themed Inspector.</summary>
    [CustomEditor(typeof(SteamDistributionProfile)), CanEditMultipleObjects]
    internal sealed class SteamDistributionProfileEditor : ForgeThemedEditor
    {
        /// <summary>Collects an independent profile review for each selected distribution asset.</summary>
        /// <returns>The profile findings grouped by inspected asset.</returns>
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
        /// <summary>Retains the reviewed profile, output destination and current artifact evidence for explicit generation.</summary>
        /// <param name="json">The serialized profile or configuration draft retained for review.</param>
        /// <param name="output">The reviewed output directory for the distribution files.</param>
        /// <param name="fingerprint">The local prerequisite and artifact state captured during review.</param>
        /// <param name="finding">The current finding that may block this reviewed operation.</param>
        /// <param name="template">Whether the review produces an example instead of launch-ready output.</param>
        internal SteamDistributionReview(string json, string output, string fingerprint, string finding, bool template)
        { ProfileJson = json; OutputDirectory = output; Fingerprint = fingerprint; Finding = finding; TemplateOnly = template; }
    }
    /// <summary>Passive artifact inventory and reviewed SteamPipe drafts. Never authenticates, invokes steamcmd or sets a branch live.</summary>
    public static class SteamDistribution
    {
        /// <summary>Checks the bounded lower snake case identity used by distribution output.</summary>
        /// <param name="id">The bounded identity proposed for the profile or output.</param>
        /// <returns>True when the supplied identity is admissible.</returns>
        internal static bool ValidId(string id) => id != null && id.Length <= 48 && System.Text.RegularExpressions.Regex.IsMatch(id, "\\A[a-z][a-z0-9]*(?:_[a-z0-9]+)*\\z");
        /// <summary>Freezes the authored profile and current file membership, size and modification time without creating any files.</summary>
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
                    if (!template) VerifyCustomerReceipt(root, profile.appId);
                    else if (Directory.GetFiles(root, "steam_appid.txt", SearchOption.AllDirectories).Length > 0) throw new IOException("Development steam_appid.txt is present. Preserve it outside customer content before drafting.");
                }
                return new SteamDistributionReview(json, output, json + "\n" + content + "\n" + SteamPreparation.Gate(), "", template);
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
                Create(review.OutputDirectory, "REVIEW.txt", "SteamPipe preparation only. Preview=1; no SetLive, credentials or upload runner.\n" + (review.TemplateOnly ? "Unresolved partner IDs/content: replace placeholders after Steamworks onboarding.\n" : "Customer receipt matches this AppID and supported build profile. Steam launch, overlay, cloud, achievements, depot installation and clean-machine acceptance remain pending.\n") + "Review filters and depot ownership in Steamworks before manually using Valve's uploader.\nArtifact observations: file paths, sizes and modification times; no checksum validation.\n", created);
                if (!string.IsNullOrEmpty(profile.playerExecutable)) Create(review.OutputDirectory, "content_inventory.txt", Inventory(Path.GetDirectoryName(Path.GetFullPath(profile.playerExecutable))), created);
                return new ForgeOperationResult(SteamBrick.PackageId, "create_steam_distribution_draft", FORGE_OPERATION_STATUS.SUCCEEDED, "Created a reviewed preview-only SteamPipe " + (review.TemplateOnly ? "template with unresolved prerequisites." : "draft. Steam distribution acceptance remains unverified."), created.Select(ForgeTarget.File), FORGE_VERIFICATION.UNKNOWN);
            }
            catch (Exception error) { return new ForgeOperationResult(SteamBrick.PackageId, "create_steam_distribution_draft", FORGE_OPERATION_STATUS.BLOCKED, error.Message + (created.Count > 0 ? " Partial draft files remain for explicit review; nothing was uploaded." : ""), created.Select(ForgeTarget.File), FORGE_VERIFICATION.UNKNOWN); }
            finally { if (profile) UnityEngine.Object.DestroyImmediate(profile); }
        }
        /// <summary>Rejects quotes and control characters before inserting a value into VDF syntax.</summary>
        /// <param name="value">The supplied text or configuration value to validate.</param>
        /// <returns>The checked VDF value.</returns>
        private static string Vdf(string value) { if (value.IndexOfAny(new[] { '"', '\r', '\n', '\0' }) >= 0) throw new IOException("VDF paths cannot contain quotes or control characters."); return value; }
        /// <summary>Creates one reviewed output file and records it for scoped cleanup on failure.</summary>
        /// <param name="directory">The reviewed destination for the generated artifact.</param>
        /// <param name="fileName">The owned artifact filename beneath the reviewed output directory.</param>
        /// <param name="text">The exact text to write to the generated artifact.</param>
        /// <param name="created">The paths created this time and eligible for targeted cleanup.</param>
        private static void Create(string directory, string fileName, string text, List<string> created)
        {
            string path = Path.Combine(directory, fileName); RegularPath(path);
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) writer.Write(text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
            created.Add(path);
        }
        /// <summary>Checks the supplied artifact path and its parents for unsafe filesystem indirection.</summary>
        /// <param name="path">The local file or directory whose prerequisite evidence is checked.</param>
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
        /// <summary>Captures the current artifact inventory used to detect a stale distribution review.</summary>
        /// <param name="root">The exact local directory owning the reviewed build artifacts.</param>
        /// <returns>The ordered inventory fingerprint.</returns>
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
                    var info = new FileInfo(file); entries.Add(relative + ":" + info.Length + ":" + info.LastWriteTimeUtc.Ticks);
                    if (entries.Count > 100000) throw new IOException("Artifact inventory exceeds the supported file limit.");
                }
            }
            entries.Sort(StringComparer.Ordinal); return string.Join("\n", entries);
        }
        /// <summary>Records the configuration and executable evidence for a reviewed customer launch.</summary>
        [Serializable] internal sealed class Receipt { public int schemaVersion = 1; public string packageVersion; public uint appId; public string mode; public string backend; public string sdkCommit; public bool nativeAcceptanceVerified; }
        /// <summary>Requires the current customer build receipt to match the requested AppID and reviewed artifacts.</summary>
        /// <param name="root">The exact local directory owning the reviewed build artifacts.</param>
        /// <param name="appId">The expected Steam application identity for this check.</param>
        internal static void VerifyCustomerReceipt(string root, uint appId)
        {
            string path = Path.Combine(root, ReceiptName); RegularPath(path);
            if (!File.Exists(path)) throw new IOException("A real-ID draft requires a clean customer-mode build receipt from this owner; build explicitly before drafting.");
            if (new FileInfo(path).Length > 8192) throw new IOException("Customer build receipt is oversized.");
            var receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(path));
            if (receipt == null || receipt.schemaVersion != 1 || receipt.packageVersion != SteamBrick.PackageVersion || receipt.appId != appId || receipt.appId == 0 || receipt.appId == 480 || receipt.mode != STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH.ToString() || !SteamCompatibility.SupportsWindowsBackend(receipt.backend) || receipt.sdkCommit != SteamCompatibility.Commit || receipt.nativeAcceptanceVerified) throw new IOException("Customer receipt does not match this AppID, supported build profile and supported build profile. Rebuild into a fresh directory.");
        }
    }
}
