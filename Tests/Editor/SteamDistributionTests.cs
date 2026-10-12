// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    /// <summary>Local draft and artifact policy tests. No partner account, AppID ownership or upload is exercised.</summary>
    internal sealed class SteamDistributionTests
    {
        private SteamDistributionProfile _profile;
        private string _draft;
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [SetUp] public void SetUp()
        {
            if (!File.Exists(Path.Combine(SteamPreparation.ProjectRoot, "stage2_fixture.txt"))) Assert.Ignore("Requires the explicitly disposable fixture.");
            _profile = ScriptableObject.CreateInstance<SteamDistributionProfile>(); _profile.draftId = "test_" + Guid.NewGuid().ToString("N");
            _draft = Path.Combine(SteamPreparation.ProjectRoot, "Builds/SteamPipeDrafts", _profile.draftId);
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [TearDown] public void TearDown()
        {
            if (_profile) UnityEngine.Object.DestroyImmediate(_profile);
            if (_draft != null && Directory.Exists(_draft))
            {
                string allowed = Path.GetFullPath(Path.Combine(SteamPreparation.ProjectRoot, "Builds/SteamPipeDrafts")) + Path.DirectorySeparatorChar;
                if (!Path.GetFullPath(_draft).StartsWith(allowed, StringComparison.OrdinalIgnoreCase)) throw new IOException("Fixture cleanup left its owned root.");
                SteamDistribution.RegularPath(_draft); Directory.Delete(_draft, true);
            }
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void AccountFreeDraftRetainsPlaceholdersPreviewAndNoCredentials()
        {
            var review = SteamDistribution.Review(_profile); Assert.That(review.Finding, Is.Empty, review.Finding); Assert.That(review.TemplateOnly, Is.True); Assert.That(Directory.Exists(_draft), Is.False);
            var outcome = SteamDistribution.Save(review); Assert.That(outcome.Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED), outcome.Detail);
            string vdf = File.ReadAllText(Path.Combine(_draft, "app_build.template.vdf"));
            Assert.That(vdf, Does.Contain("REPLACE_GAME_APP_ID").And.Contain("REPLACE_WINDOWS_DEPOT_ID").And.Contain("REPLACE_CONTENT_ROOT").And.Contain("\"Preview\" \"1\""));
            Assert.That(vdf, Does.Not.Contain("SetLive").And.Not.Contain("password").And.Not.Contain("+login"));
            Assert.That(outcome.Verification, Is.EqualTo(FORGE_VERIFICATION.UNKNOWN));
            Assert.That(SteamDistribution.Save(review).Status, Is.EqualTo(FORGE_OPERATION_STATUS.BLOCKED)); Assert.That(File.ReadAllText(Path.Combine(_draft, "app_build.template.vdf")), Is.EqualTo(vdf));
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [Test] public void InvalidAndSampleIdentitiesCannotCreateDrafts()
        {
            _profile.appId = 480; Assert.That(SteamDistribution.Review(_profile).Finding, Does.Contain("Sample"));
            _profile.appId = 0; _profile.draftId = "../escape"; Assert.That(SteamDistribution.Review(_profile).Finding, Does.Contain("draft ID")); Assert.That(Directory.Exists(_draft), Is.False);
        }
        /// <summary>Authored profiles must retain a resolvable script across Unity asset serialization and reload.</summary>
        [Test] public void AuthoredProfileRetainsItsScriptAndValuesAfterReimport()
        {
            string path = "Assets/DATA_SteamProfile_" + Guid.NewGuid().ToString("N") + ".asset";
            try
            {
                Assert.That(MonoScript.FromScriptableObject(_profile)?.GetClass(), Is.EqualTo(typeof(SteamDistributionProfile)), "The profile class must have its own matching source filename.");
                AssetDatabase.CreateAsset(_profile, path); AssetDatabase.SaveAssets();
                string originalDraft = _profile.draftId;
                Assert.That(File.ReadAllText(Path.Combine(SteamPreparation.ProjectRoot, path)), Does.Not.Contain("m_Script: {fileID: 0}"));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var loaded = AssetDatabase.LoadAssetAtPath<SteamDistributionProfile>(path);
                Assert.That(loaded, Is.Not.Null); Assert.That(loaded.draftId, Is.EqualTo(originalDraft)); Assert.That(loaded.appId, Is.Zero);
            }
            finally { if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path)) AssetDatabase.DeleteAsset(path); }
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [TestCase("Mono"), TestCase("IL2CPP")] public void PlayerReceiptBindsAppProfileAndCompleteActualInventory(string backend)
        {
            string root = Path.Combine(Path.GetTempPath(), "ggf_steam_receipt_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            try
            {
                File.WriteAllBytes(Path.Combine(root, "Player.exe"), new byte[] { 1, 2, 3 }); string inventory = SteamDistribution.Inventory(root);
                var receipt = new SteamDistribution.Receipt { packageVersion = SteamBrick.PackageVersion, appId = 123456, mode = STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH.ToString(), backend = backend, sdkCommit = SteamCompatibility.Commit, inventorySha256 = SteamDistribution.Hash(inventory) };
                File.WriteAllText(Path.Combine(root, SteamDistribution.ReceiptName), JsonUtility.ToJson(receipt));
                Assert.DoesNotThrow(() => SteamDistribution.VerifyCustomerReceipt(root, 123456, inventory));
                Assert.Throws<IOException>(() => SteamDistribution.VerifyCustomerReceipt(root, 123457, inventory));
                receipt.backend = "unsupported"; File.WriteAllText(Path.Combine(root, SteamDistribution.ReceiptName), JsonUtility.ToJson(receipt));
                Assert.Throws<IOException>(() => SteamDistribution.VerifyCustomerReceipt(root, 123456, inventory));
                receipt.backend = backend; receipt.packageVersion = "0.2.0"; File.WriteAllText(Path.Combine(root, SteamDistribution.ReceiptName), JsonUtility.ToJson(receipt));
                Assert.Throws<IOException>(() => SteamDistribution.VerifyCustomerReceipt(root, 123456, inventory));
                receipt.packageVersion = SteamBrick.PackageVersion; File.WriteAllText(Path.Combine(root, SteamDistribution.ReceiptName), JsonUtility.ToJson(receipt));
                File.WriteAllBytes(Path.Combine(root, "Player.exe"), new byte[] { 4 }); Assert.Throws<IOException>(() => SteamDistribution.VerifyCustomerReceipt(root, 123456, SteamDistribution.Inventory(root)));
            }
            finally { SteamDistribution.RegularPath(root); Directory.Delete(root, true); }
        }
        /// <summary>Verifies the named preparation policy with isolated local resources.</summary>
        [TestCase("steam_appid.txt"), TestCase("Game.Tests.dll"), TestCase("nunit.framework.dll"), TestCase(".env"), TestCase("loginusers.vdf")]
        public void CustomerInventoryRejectsDevelopmentAndAccountArtifacts(string name)
        {
            string root = Path.Combine(Path.GetTempPath(), "ggf_steam_artifact_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            try { File.WriteAllText(Path.Combine(root, name), "test input"); Assert.Throws<IOException>(() => SteamDistribution.Inventory(root)); }
            finally { SteamDistribution.RegularPath(root); Directory.Delete(root, true); }
        }
    }
}
