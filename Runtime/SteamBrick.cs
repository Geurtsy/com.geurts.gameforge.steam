// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Steam
{
    /// <summary>Optional platform owner discovered and stopped only by God's ordinary lifecycle.</summary>
    [Brick, Preserve]
    public sealed class SteamBrick : IBrick, IBrickSettingsValidation
    {
        /// <summary>Checks supported saved configuration while disabled or running, without starting services or repairing stored values.</summary>
        /// <param name="json">The complete object payload from this owner's settings envelope.</param>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<SteamConfiguration>(json);

        public const string PackageId = "com.geurts.gameforge.steam";
        /// <summary>The immutable package version used by discovery and generated build receipts.</summary>
        public const string PackageVersion = "0.4.0";
        public string Id => PackageId;
        public string DisplayName => "Geurts Game Forge Steam";
        public string Version => PackageVersion;
        public string[] Dependencies => new[] { BrickHost.GodId };
        private SteamSession _session;
        /// <summary>Registers optional services and passive status, or starts one explicitly configured native development/customer-player session.</summary>
        /// <param name="context">God-owned capability, settings and cleanup context.</param>
        public void Start(BrickContext context)
        {
            ForgeLog.RegisterTopics("Steam"); _session = new SteamSession(context);
            SteamConfiguration settings = null; string error = null;
            try { settings = context.Settings.Load<SteamConfiguration>(PackageId); } catch (Exception failure) { error = "Steam settings could not be read: " + failure.Message; }
            _session.Start(settings, Application.isPlaying, error);
            var observedSession = _session;
            context.Own(ForgeDiagnostics.Register(new ForgeInspection { Owner = PackageId, Id = "steam_status", Label = "Steam status", Audience = FORGE_AUDIENCE.DEVELOPER,
                Read = () => observedSession.Snapshot.Availability + ": " + observedSession.Snapshot.Reason }));
            context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = PackageId, Id = "steam_session", Description = "Cached Steam session observations; no native test is started.",
                Run = () => new ForgeCheckResult("steam_session", observedSession.Snapshot.Availability == FORGE_PLATFORM_AVAILABILITY.FAILED ? FORGE_CHECK_STATUS.FAIL : FORGE_CHECK_STATUS.SKIPPED,
                    observedSession.Snapshot.Reason, "Use the Steam window for local preparation. Native acceptance is a separate explicit test.") }));
        }
        /// <summary>Stops callback pumping and releases only this brick's native session and retained host.</summary>
        public void Stop() { var session = _session; _session = null; session?.Stop(); }
    }
}
