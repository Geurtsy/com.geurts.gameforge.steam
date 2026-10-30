// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Explicit launch policy. The legacy deferred value stays invalid; selecting customer mode requires a real game AppID.</summary>
    public enum STEAM_EXECUTION_MODE { LOCAL_DEVELOPMENT, STEAM_DEVELOPMENT_TEST, CUSTOMER_LAUNCH_DEFERRED, CUSTOMER_STEAM_LAUNCH }
    /// <summary>Per-brick launch policy and explicit optional-service configuration consumed at the next Play or player launch.</summary>
    [Serializable]
    public sealed class SteamConfiguration : Geurts.GameForge.God.IValidatedBrickSettings
    {
        [HideInInspector, Tooltip("Version of the saved Steam configuration contract.")]
        public int schemaVersion = 1;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Local development never initializes native Steam. Native tests require deliberate saved configuration and an appropriate launch context.")]
        public STEAM_EXECUTION_MODE mode = STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Optional development App ID. Zero is valid for local use. 480 identifies the vendor sample only, never your game."), ValidateInput(nameof(ValidAppId), "Select a nonzero development App ID for an explicit native test.")]
        public uint developmentAppId;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Windows x64 scripting backend: Mono or IL2CPP. Select the same backend in the active Windows Build Profile. Native Steam acceptance remains separate.")]
        public string windowsBackend = "Mono";
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Your real game AppID. Zero remains unconfigured; sample AppID 480 is rejected for customers.")]
        public uint customerAppId;
        [ForgeSection("Launch configuration"), BoxGroup("Launch configuration/Values", false), Tooltip("Explicit customer-player-only RestartAppIfNecessary before initialization. Never called in Editor Play. A true result quits this process.")]
        public bool restartViaSteam;
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Expose explicit achievement/stat cache actions. Requires published Steamworks API names and a connected account; off by default.")]
        public bool enableAchievements;
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Use explicit Remote Storage transfers. Do not also configure Auto-Cloud over the same files. Local saves and God settings are never uploaded automatically.")]
        public bool enableRemoteStorage;
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Enable explicit authored rich-presence publications. Nothing is published automatically; game states and localization tokens remain game-owned.")]
        public bool enableRichPresence;
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Enable bounded friends/app/DLC observations and explicit overlay/screenshot controls. No chat, purchase, content installation or upload is performed.")]
        public bool enableClientUtilities;
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Stable lower_snake_case game namespace, at most 48 characters. Changing it does not migrate another namespace or account.")]
        public string cloudNamespace = "game_save";
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Maximum complete cloud payload per operation, 1 byte to 16 MiB. Actual Steam quota may be smaller.")]
        public int maxCloudBytes = 1048576;
        [ForgeSection("Optional services"), BoxGroup("Optional services/Values", false), Tooltip("Main-thread callback deadline, 5–120 seconds. An uncertain write blocks further writes until a fresh session.")]
        public int operationTimeoutSeconds = 30;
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
            if (mode == STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH && (customerAppId == 0 || customerAppId == 480)) return "Customer launch requires your real game AppID; zero and sample AppID 480 are not a customer identity.";
            if (restartViaSteam && mode != STEAM_EXECUTION_MODE.CUSTOMER_STEAM_LAUNCH) return "Restart via Steam is available only in an explicitly selected customer player launch.";
            if (!SteamServices.ValidFileId(cloudNamespace) || maxCloudBytes < 1 || maxCloudBytes > 16777216 || operationTimeoutSeconds < 5 || operationTimeoutSeconds > 120) return "Use a lower_snake_case cloud namespace up to 48 characters, a byte limit of 1–16777216, and a callback timeout of 5–120 seconds.";
            if (!SteamCompatibility.SupportsWindowsBackend(windowsBackend)) return "Select Mono or IL2CPP for Windows x64 preparation. Other backends remain unsupported.";
            if (!ValidAppId(developmentAppId)) return "An explicit Steam development test requires a nonzero development App ID and matching external launch context.";
            return "";
        }
    }
    /// <summary>Exact external compatibility profile. Wrapper acquisition belongs to the project package manager.</summary>
    public static class SteamCompatibility
    {
        /// <summary>Checks the exact backend labels supported by Windows x64 preparation without claiming native Steam acceptance.</summary>
        /// <param name="backend">The saved or generated backend label: Mono or IL2CPP.</param>
        /// <returns>Whether the label identifies a supported preparation backend.</returns>
        public static bool SupportsWindowsBackend(string backend) => backend == "Mono" || backend == "IL2CPP";
        public const string PackageId = "com.rlabrecque.steamworks.net", Version = "2025.164.1", SdkVersion = "1.64";
        public const string Commit = "c21a8f0e31c56ae8707130967faf491f7dd7c0d8";
        public const string Source = "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#" + Commit;
        public const string NativeSha256 = "eb17909a76668cf9ae0b92a618a34a50f6c73d3a6787cb4dd8ce36a8b10bfb75";
    }
}
