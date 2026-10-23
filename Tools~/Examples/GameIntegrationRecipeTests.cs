// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections;
using System.IO;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.Steam;
using Geurts.GameForge.Steam.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
namespace Geurts.GameForge.Examples.Tests
{
    /// <summary>Exercises passive review and explicit save in a marked disposable project, without native Steam startup.</summary>
    public sealed class SteamIntegrationRecipeTests
    {
        /// <summary>Waits for Unity's actual idle authoring transition.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp] public IEnumerator AwaitIdle() { yield return null; while (EditorApplication.isCompiling || EditorApplication.isUpdating) yield return null; }
        /// <summary>Verifies frozen drafts, stale-state refusal and successful local defaults with real readback.</summary>
        [Test] public void LocalConfigurationRequiresUnchangedReviewedEvidence()
        {
            Assert.That(File.ReadAllText(Path.Combine(SteamPreparation.ProjectRoot, "integration_recipes_fixture.txt")).Trim(), Is.EqualTo("Geurts disposable integration recipes v1"));
            string path = SteamPreparation.SettingsPath; byte[] previous = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try
            {
                if (File.Exists(path)) File.Delete(path);
                var draft = new SteamConfiguration(); var review = GameSteamPreparation.Review(draft);
                Assert.That(review.CanCommit, Is.True, review.Finding); Assert.That(File.Exists(path), Is.False);
                draft.developmentAppId = 456;
                SteamPreparation.Store.Save(SteamBrick.PackageId, new SteamConfiguration { developmentAppId = 123 });
                var current = File.ReadAllBytes(path);
                Assert.That(GameSteamPreparation.SaveReviewed(review).Status, Is.EqualTo(FORGE_OPERATION_STATUS.BLOCKED));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(current));
                var next = GameSteamPreparation.Review(SteamPreparation.Load());
                Assert.That(GameSteamPreparation.SaveReviewed(next).Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED));
                Assert.That(SteamPreparation.Load().mode, Is.EqualTo(STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT));
                Assert.That(Object.FindObjectsByType<SteamCallbackHost>(), Is.Empty);
            }
            finally { if (previous == null) { if (File.Exists(path)) File.Delete(path); } else File.WriteAllBytes(path, previous); }
        }
    }
}
