// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    internal sealed class SteamPreparationTests
    {
        private byte[] _saved;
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
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(FindObjectsSortMode.None), Is.Empty);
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
            Assert.That(operations.Select(value => value.Id), Is.EquivalentTo(new[] { "inspect_sources", "inspect_steam_preparation", "save_steam_configuration" }));
            Assert.That(steps.Single().Dependencies, Is.Empty); Assert.That(File.Exists(SteamPreparation.SettingsPath), Is.False);
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(FindObjectsSortMode.None), Is.Empty);
        }
        /// <summary>The real installed wrapper's local metadata can be checked without native activation.</summary>
        [Test] public void InstalledWrapperHasCompatibleCurrentPassiveEvidence()
        {
            Assert.That(SteamPreparation.Inspect(out string detail), Is.True, detail);
            Assert.That(detail, Does.Contain("native session, account and overlay are not checked"));
            Assert.That(UnityEngine.Object.FindObjectsByType<SteamCallbackHost>(FindObjectsSortMode.None), Is.Empty);
        }
    }
}
