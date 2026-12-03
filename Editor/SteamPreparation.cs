// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Frozen review. Save requires the exact inspected configuration and unchanged local evidence.</summary>
    public sealed class SteamConfigurationReview
    {
        public string Json { get; }
        public string Fingerprint { get; }
        public string Finding { get; }
        public bool CanCommit => string.IsNullOrEmpty(Finding);
        /// <summary>Retains the serialized draft and its current admission evidence for a later explicit save.</summary>
        /// <param name="json">The serialized profile or configuration draft retained for review.</param>
        /// <param name="fingerprint">The local prerequisite and artifact state captured during review.</param>
        /// <param name="finding">The current finding that may block this reviewed operation.</param>
        internal SteamConfigurationReview(string json, string fingerprint, string finding) { Json = json; Fingerprint = fingerprint; Finding = finding; }
    }
    /// <summary>One shared passive inspection/review/save path for the window and supported automation.</summary>
    public static class SteamPreparation
    {
        public static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        public static BrickSettingsStore Store => new BrickSettingsStore(Path.Combine(ProjectRoot, "ProjectSettings/GeurtsGameForge"));
        public static string SettingsPath => Path.Combine(Store.Root, SteamBrick.PackageId + ".json");
        /// <summary>Checks only local package, compilation and plugin evidence; never initializes Steam.</summary>
        /// <param name="detail">Actionable local result, including unverified native scope.</param>
        /// <returns>Whether the tested local wrapper profile currently participates successfully.</returns>
        public static bool Inspect(out string detail)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorUtility.scriptCompilationFailed)
            { detail = "Current successful compilation is unavailable. Finish imports and resolve compilation errors, then inspect again."; return false; }
            return SteamPrerequisiteInspector.Inspect(AssetDatabase.GetAllAssetPaths(), CompilationPipeline.GetAssemblies(AssembliesType.Editor), out detail);
        }
        /// <summary>Reads saved configuration without changing a malformed file or activating native code.</summary>
        /// <returns>A new defaults object when no saved settings exist.</returns>
        public static SteamConfiguration Load() => Store.Load<SteamConfiguration>(SteamBrick.PackageId);
        /// <summary>Freezes explicit draft values and local evidence for an eventual save.</summary>
        /// <param name="draft">Caller-owned draft; it is serialized immediately.</param>
        /// <returns>A review with actionable admission findings.</returns>
        public static SteamConfigurationReview Review(SteamConfiguration draft)
        {
            string json = draft == null ? "" : JsonUtility.ToJson(draft);
            try
            {
                string finding = Gate() ?? draft?.Validate() ?? "Configuration is missing.";
                Load(); // Malformed existing data must never be replaced by a default draft.
                string fingerprint = Fingerprint(json, out bool ready, out string detail);
                if (finding.Length == 0 && draft.mode != STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT && !ready)
                    finding = detail;
                return new SteamConfigurationReview(json, fingerprint, finding);
            }
            catch (Exception error) { return new SteamConfigurationReview(json, "", error.Message); }
        }
        /// <summary>Rechecks the reviewed state and saves only this brick's defaults atomically for the next launch.</summary>
        /// <param name="review">An unchanged successful review from this owner.</param>
        /// <returns>A structured result with the actual settings destination.</returns>
        public static ForgeOperationResult Save(SteamConfigurationReview review)
        {
            string finding;
            try
            {
                if (review == null || !review.CanCommit) throw new InvalidOperationException(review?.Finding ?? "Review configuration before saving.");
                finding = Gate(); if (finding != null) throw new InvalidOperationException(finding);
                if (review.Fingerprint != Fingerprint(review.Json, out _, out _)) throw new InvalidOperationException("Local settings or preparation evidence changed. Review the current draft again before saving.");
                var current = Review(JsonUtility.FromJson<SteamConfiguration>(review.Json));
                if (!current.CanCommit || current.Fingerprint != review.Fingerprint) throw new InvalidOperationException(current.Finding.Length == 0 ? "Review is stale." : current.Finding);
                Store.SaveJson(SteamBrick.PackageId, review.Json);
                if (JsonUtility.ToJson(Load()) != review.Json) throw new IOException("Saved readback differs. Inspect the settings file before another save.");
                return Result(FORGE_OPERATION_STATUS.SUCCEEDED, "Saved Steam defaults. They apply next Play or player launch; native tests require their own launch context.", FORGE_VERIFICATION.VERIFIED);
            }
            catch (Exception error) { return Result(FORGE_OPERATION_STATUS.BLOCKED, error.Message, FORGE_VERIFICATION.UNKNOWN); }
        }
        /// <summary>Creates a Forge operation result attributed to the Steam configuration owner.</summary>
        /// <param name="status">The result status provided by the Steam preparation owner.</param>
        /// <param name="detail">The actionable reason included in the operation result.</param>
        /// <param name="verification">The verified capability scope for the reported operation.</param>
        /// <returns>The status, diagnostic details and verification reported to the caller.</returns>
        private static ForgeOperationResult Result(FORGE_OPERATION_STATUS status, string detail, FORGE_VERIFICATION verification) =>
            new ForgeOperationResult(SteamBrick.PackageId, "save_steam_configuration", status, detail, new[] { ForgeTarget.File(SettingsPath) }, verification);
        /// <summary>Reports current Editor and local prerequisite conditions that block Steam configuration writes.</summary>
        /// <returns>The blocking explanation or null when the action is available.</returns>
        internal static string Gate()
        {
            string busy = ForgeEditorOperations.UnavailableReason; if (busy != null) return busy;
            var module = ForgeSettingsAuthoring.ModuleIssue(SteamBrick.PackageId, new Version(0, 1, 0)); if (module != null) return module.ToString();
            var foundation = CommandmentsIntegration.InspectLocalFoundation();
            return foundation.Ready && Version.TryParse(foundation.Version, out var version) && version >= new Version(0, 51, 0) ? null : "Validated local Commandments 0.51.0 or newer are required before saving. " + foundation.Reason;
        }
        /// <summary>Captures configuration and local prerequisite inputs so a stale review cannot authorize writing.</summary>
        /// <param name="draft">The exact serialized draft reviewed by the Steam owner.</param>
        /// <param name="ready">Whether this same inspection found the active wrapper ready.</param>
        /// <param name="detail">The actionable prerequisite observation captured in the evidence.</param>
        /// <returns>The comparison value for the current review state.</returns>
        private static string Fingerprint(string draft, out bool ready, out string detail)
        {
            var evidence = new StringBuilder(draft).Append('\n').Append(Gate());
            foreach (string path in new[] { SettingsPath, Path.Combine(ProjectRoot, "Packages/manifest.json"), Path.Combine(ProjectRoot, "Packages/packages-lock.json"), Path.Combine(ProjectRoot, "ProjectSettings/ProjectSettings.asset") })
                evidence.Append('\n').Append(path).Append(':').Append(File.Exists(path) ? Convert.ToBase64String(File.ReadAllBytes(path)) : "missing");
            ready = Inspect(out detail); evidence.Append(ready).Append(detail);
            return evidence.ToString();
        }
        /// <summary>Collects separate local, passive and configuration findings without starting Steam.</summary>
        /// <returns>The grouped local preparation findings.</returns>
        internal static ForgeAuthoringObjectResult Findings()
        {
            var findings = new List<ForgeAuthoringFinding>();
            if (!Inspect(out string detail)) findings.Add(ForgeAuthoringFinding.Detailed("Preparation", "Steamworks.NET", detail, FORGE_AUTHORING_SEVERITY.WARNING, "steam_prerequisite", SteamBrick.PackageId, ForgeTarget.File("Packages/manifest.json"), "Install the exact tested project Git package and recompile."));
            try { string issue = Load().Validate(); if (issue.Length > 0) findings.Add(ForgeAuthoringFinding.Detailed("Configuration", "Saved defaults", issue, ruleId: "steam_configuration", ownerPackageId: SteamBrick.PackageId, target: ForgeTarget.File(SettingsPath), remedy: "Preserve saved data and correct an explicit draft.")); }
            catch (Exception error) { findings.Add(ForgeAuthoringFinding.Detailed("Configuration", "Saved defaults", error.Message, ruleId: "steam_configuration_read", ownerPackageId: SteamBrick.PackageId, target: ForgeTarget.File(SettingsPath))); }
            return new ForgeAuthoringObjectResult("Steam local preparation", FORGE_AUTHORING_STATE.CHECKED, findings, "Native session, identity, overlay rendering and customer delivery remain unverified.", ForgeTarget.File(SettingsPath), SteamBrick.PackageId);
        }
    }
    /// <summary>Optional setup recommendation; constructing/describing it performs no package or native work.</summary>
    public sealed class SteamSetupProvider : IForgeSetupProvider
    {
        public string OwnerPackageId => SteamBrick.PackageId;
        public int ContractVersion => 1;
        /// <summary>Returns the local prerequisite recommendation without a bootstrap dependency for passive preparation.</summary>
        /// <returns>A single owner-opening recommendation.</returns>
        public IEnumerable<ForgeSetupStep> GetSteps()
        {
            yield return new ForgeSetupStep("steam_preparation", OwnerPackageId, "Steam local preparation", 60, true, null,
                () => { bool ready = SteamPreparation.Inspect(out string detail); return new ForgeSetupAssessment(ready ? FORGE_SETUP_STATUS.READY : FORGE_SETUP_STATUS.NEEDS_ACTION, detail); }, SteamWindow.Open);
        }
    }
    /// <summary>Typed automation uses the exact same passive inspection and reviewed save as the window.</summary>
    public sealed class SteamAutomationProvider : ForgeAutomationProvider
    {
        public override string OwnerPackageId => SteamBrick.PackageId;
        /// <summary>Checks project-owned preparation; an explicitly supplied object scope is unsupported and remains unchecked.</summary>
        /// <param name="targets">Null for the project configuration, or explicit object scope.</param>
        /// <returns>Source findings with their actual evidence state.</returns>
        public override IEnumerable<ForgeAuthoringObjectResult> Inspect(IEnumerable<UnityEngine.Object> targets)
        {
            yield return targets == null ? SteamPreparation.Findings() : new ForgeAuthoringObjectResult("Steam object scope", FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Steam preparation owns a project settings file. Use inspect_steam_preparation for that explicit scope.");
        }
        /// <summary>Describes supported operations without inspecting or mutating content.</summary>
        /// <returns>Read-only preparation and typed reviewed configuration save.</returns>
        protected override IEnumerable<ForgeOperation> Actions()
        {
            ForgeOperationResult Check(ForgeOperationRequest request) { bool ready = SteamPreparation.Inspect(out string detail); return new ForgeOperationResult(OwnerPackageId, request.OperationId, ready ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, detail, checkedState: ready ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.UNKNOWN); }
            yield return new ForgeOperation("inspect_steam_preparation", "Inspect the tested local wrapper profile without native activation.", Check, Check, mutatesProject: false);
            yield return new ForgeOperation("save_steam_configuration", "Save an explicit SteamConfigurationReview for the next launch; stale evidence is rejected.",
                request => { var review = request.RequirePayload<SteamConfigurationReview>(); return ForgeOperationResult.For(request, review.CanCommit ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, review.Finding, FORGE_VERIFICATION.NOT_APPLICABLE); },
                request => SteamPreparation.Save(request.RequirePayload<SteamConfigurationReview>()));
            yield return new ForgeOperation("create_steam_distribution_draft", "Create an explicitly reviewed preview-only SteamPipe draft. Unresolved partner IDs remain placeholders; no upload or login occurs.",
                request => { var review = request.RequirePayload<SteamDistributionReview>(); return ForgeOperationResult.For(request, review.Finding.Length == 0 ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, review.Finding, FORGE_VERIFICATION.UNKNOWN); },
                request => SteamDistribution.Save(request.RequirePayload<SteamDistributionReview>()));
        }
    }
}
