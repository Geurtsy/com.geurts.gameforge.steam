// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using NUnit.Framework;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    /// <summary>Controlled adapter coverage of local defaults, exact presence ownership and bounded client requests.</summary>
    internal sealed class SteamClientServicesTests
    {
        /// <summary>Local mode never resolves a native adapter even when optional flags are authored on.</summary>
        [Test] public void LocalModeNeverResolvesNativeClient()
        {
            using (var service = new SteamClientServices(new SteamConfiguration { enableRichPresence = true, enableClientUtilities = true }, () => throw new Exception("Native resolution forbidden")))
            {
                Assert.That(service.Publish(new[] { new ForgePresenceField("status", "Testing") }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
                Assert.That(service.GetApplication().Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
                Assert.That(service.RequestScreenshot().Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
            }
        }
        /// <summary>Only unchanged fields from the owned publication are cleared; a different writer retains its data.</summary>
        [Test] public void PresenceOwnsOnlyItsUnchangedFields()
        {
            var backend = new Client();
            using (var service = Enabled(backend))
            {
                var publication = service.Publish(new[] { new ForgePresenceField("steam_display", "#Playing"), new ForgePresenceField("mode", "solo") });
                Assert.That(publication.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
                Assert.That(service.Publish(new[] { new ForgePresenceField("status", "busy") }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY));
                backend.Fields["mode"] = "another_writer";
                publication.Dispose(); publication.Dispose();
                Assert.That(backend.Fields["steam_display"], Is.Empty); Assert.That(backend.Fields["mode"], Is.EqualTo("another_writer"));
                Assert.That(service.Publish(new[] { new ForgePresenceField("mode", "new") }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.CONFLICT));
            }
        }
        /// <summary>Account changes prevent clearing another account and keep uncertain cleanup from silently accepting new writes.</summary>
        [Test] public void ChangedAccountPreservesPresenceAndBlocksFurtherPublication()
        {
            var backend = new Client(); var service = Enabled(backend);
            var publication = service.Publish(new[] { new ForgePresenceField("status", "owned") }); backend.Account = "other";
            Assert.Throws<InvalidOperationException>(() => publication.Dispose());
            Assert.That(backend.Fields["status"], Is.EqualTo("owned"));
            Assert.That(service.Publish(new[] { new ForgePresenceField("new", "data") }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY)); service.Dispose();
        }
        /// <summary>UTF-8 bounds and duplicate keys reject requests before touching the client cache.</summary>
        [Test] public void InvalidPresenceAndClientRequestsNeverDispatch()
        {
            var backend = new Client();
            using (var service = Enabled(backend))
            {
                Assert.That(service.Publish(new[] { new ForgePresenceField(new string('é', 32), "value") }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
                Assert.That(service.Publish(new[] { new ForgePresenceField("key", new string('é', 128)) }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
                Assert.That(service.Publish(new[] { new ForgePresenceField("key", "one"), new ForgePresenceField("key", "two") }).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
                Assert.That(service.GetFriends(501).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
                Assert.That(service.IsContentInstalled("-1").Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
                Assert.That(service.OpenOverlay((FORGE_OVERLAY_PAGE)999).Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
                Assert.That(backend.Writes + backend.Requests, Is.Zero);
            }
        }
        /// <summary>Client requests retain cache-only outcomes and report overlay absence without dispatch.</summary>
        [Test] public void ClientRequestsAreExplicitAndLocallyAcknowledged()
        {
            var backend = new Client();
            using (var service = Enabled(backend))
            {
                Assert.That(service.GetApplication().Result.Succeeded, Is.True);
                Assert.That(service.GetFriends(2).Result.Succeeded, Is.True);
                Assert.That(service.IsContentInstalled("480").Value, Is.True);
                Assert.That(service.OpenOverlay(FORGE_OVERLAY_PAGE.FRIENDS).Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
                Assert.That(service.RequestScreenshot().Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
                backend.Overlay = false;
                Assert.That(service.RequestScreenshot().Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE)); Assert.That(backend.Requests, Is.EqualTo(2));
            }
        }
        /// <summary>Builds one explicitly enabled development service without a native Steam session.</summary>
        private static SteamClientServices Enabled(Client backend) => new SteamClientServices(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST, developmentAppId = 480, enableRichPresence = true, enableClientUtilities = true }, () => backend);
        /// <summary>In-memory client cache is policy evidence only; it cannot establish real Steam readiness.</summary>
        private sealed class Client : ISteamClientBackend
        {
            internal readonly Dictionary<string, string> Fields = new Dictionary<string, string>();
            internal string Account = "account"; internal bool Overlay = true; internal int Writes, Requests;
            public string CurrentUserId => Account;
            public bool Connected => true;
            public bool OverlayAvailable => Overlay;
            /// <summary>Reads the controlled field.</summary>
            public string GetPresence(string key) => Fields.TryGetValue(key, out string value) ? value : "";
            /// <summary>Counts actual controlled writes.</summary>
            public bool SetPresence(string key, string value) { Writes++; Fields[key] = value; return true; }
            /// <summary>Returns application observations without server authentication.</summary>
            public ForgePlatformApplication ReadApplication() => new ForgePlatformApplication("480", "english", 1, true, false);
            /// <summary>Returns an empty bounded friend snapshot.</summary>
            public IReadOnlyList<ForgePlatformFriend> ReadFriends(int maximumCount) => Array.Empty<ForgePlatformFriend>();
            /// <summary>Observes one explicit controlled DLC identifier.</summary>
            public bool ContentInstalled(uint applicationId) => applicationId == 480;
            /// <summary>Counts the overlay request.</summary>
            public void OpenOverlay(FORGE_OVERLAY_PAGE page) { Requests++; }
            /// <summary>Counts the screenshot request.</summary>
            public void RequestScreenshot() { Requests++; }
        }
    }
}
