// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Saved developer launch mode. Customer distribution remains deliberately unavailable.</summary>
    public enum STEAM_EXECUTION_MODE { LOCAL_DEVELOPMENT, STEAM_DEVELOPMENT_TEST, CUSTOMER_LAUNCH_DEFERRED }
    /// <summary>Per-brick developer configuration consumed at the next Play or player launch.</summary>
    [Serializable]
    public sealed class SteamConfiguration : Geurts.GameForge.God.IValidatedBrickSettings
    {
        [HideInInspector, Tooltip("Version of the saved Steam configuration contract.")]
        public int schemaVersion = 1;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Local development never initializes native Steam. Native tests require deliberate saved configuration and an appropriate launch context.")]
        public STEAM_EXECUTION_MODE mode = STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Optional development App ID. Zero is valid for local use. 480 identifies the vendor sample only, never your game."), ValidateInput(nameof(ValidAppId), "Select a nonzero development App ID for an explicit native test.")]
        public uint developmentAppId;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("The initial tested Windows x64 scripting backend. Other backends require separate validation.")]
        public string windowsBackend = "Mono";
        private bool ValidAppId(uint value) => mode != STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST || value != 0;
        /// <summary>Checks the saved schema and local configuration without loading or initializing native Steam.</summary>
        /// <returns>The owner's unsupported configuration reason, or an empty string for supported local values.</returns>
        public string ValidateSettings() => Validate();
        /// <summary>Returns an actionable configuration finding without saving or activating Steam.</summary>
        /// <returns>An empty string for valid supported configuration.</returns>
        public string Validate()
        {
            if (schemaVersion != 1) return "Unsupported Steam settings schema. Preserve the saved file and use a compatible package; no automatic migration is performed.";
            if (!Enum.IsDefined(typeof(STEAM_EXECUTION_MODE), mode)) return "Select a supported execution mode.";
            if (mode == STEAM_EXECUTION_MODE.CUSTOMER_LAUNCH_DEFERRED) return "Customer launch and distribution are deferred. Select Local development or an explicit development test.";
            if (windowsBackend != "Mono") return "This release validates Windows x64 Mono only. Select Mono, or separately validate another backend before advertising it.";
            if (!ValidAppId(developmentAppId)) return "An explicit Steam development test requires a nonzero development App ID and matching external launch context.";
            return "";
        }
    }
    /// <summary>Exact external compatibility profile. Wrapper acquisition belongs to the project package manager.</summary>
    public static class SteamCompatibility
    {
        public const string PackageId = "com.rlabrecque.steamworks.net", Version = "2025.164.1", SdkVersion = "1.64";
        public const string Commit = "c21a8f0e31c56ae8707130967faf491f7dd7c0d8";
        public const string Source = "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#" + Commit;
        public const string NativeSha256 = "eb17909a76668cf9ae0b92a618a34a50f6c73d3a6787cb4dd8ce36a8b10bfb75";
    }
}
