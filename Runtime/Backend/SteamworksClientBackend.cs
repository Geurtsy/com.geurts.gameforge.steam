// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using Geurts.GameForge.God;
using Steamworks;

namespace Geurts.GameForge.Steam.Backend
{
    internal sealed partial class SteamworksBackend : ISteamClientBackend
    {
        public bool OverlayAvailable { get { RequireSession(); return SteamUtils.IsOverlayEnabled(); } }
        /// <summary>Reads one current-user presence value through the pinned wrapper.</summary>
        public string GetPresence(string key) { RequireSession(); return SteamFriends.GetFriendRichPresence(SteamUser.GetSteamID(), key); }
        /// <summary>Sets one validated rich-presence value; empty removes only that key.</summary>
        public bool SetPresence(string key, string value) { RequireSession(); return SteamFriends.SetRichPresence(key, value); }
        /// <summary>Reads client metadata without implying server-side entitlement validation.</summary>
        public ForgePlatformApplication ReadApplication()
        { RequireSession(); return new ForgePlatformApplication(SteamUtils.GetAppID().m_AppId.ToString(CultureInfo.InvariantCulture), SteamApps.GetCurrentGameLanguage(), SteamApps.GetAppBuildId(), SteamApps.BIsSubscribed(), SteamApps.BIsSubscribedFromFamilySharing()); }
        /// <summary>Reads bounded immediate friends; never sends a message, requests an avatar or fetches chat.</summary>
        public IReadOnlyList<ForgePlatformFriend> ReadFriends(int maximumCount)
        {
            RequireSession(); int count = Math.Min(maximumCount, SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate));
            var friends = new List<ForgePlatformFriend>(Math.Max(0, count));
            for (int index = 0; index < count; index++)
            {
                var friend = SteamFriends.GetFriendByIndex(index, EFriendFlags.k_EFriendFlagImmediate);
                if (friend.IsValid()) friends.Add(new ForgePlatformFriend(new ForgePlatformIdentity("steam", friend.m_SteamID.ToString(CultureInfo.InvariantCulture), SteamFriends.GetFriendPersonaName(friend)), SteamFriends.GetFriendPersonaState(friend).ToString()));
            }
            return friends.AsReadOnly();
        }
        /// <summary>Reads explicit DLC subscription and installation state without commerce operations.</summary>
        public bool ContentInstalled(uint applicationId) { RequireSession(); return SteamApps.BIsDlcInstalled(new AppId_t(applicationId)); }
        /// <summary>Dispatches a validated overlay page through Valve's exact dialog names.</summary>
        public void OpenOverlay(FORGE_OVERLAY_PAGE page)
        {
            RequireSession();
            switch (page)
            {
                case FORGE_OVERLAY_PAGE.FRIENDS: SteamFriends.ActivateGameOverlay("friends"); break;
                case FORGE_OVERLAY_PAGE.COMMUNITY: SteamFriends.ActivateGameOverlay("community"); break;
                case FORGE_OVERLAY_PAGE.PLAYERS: SteamFriends.ActivateGameOverlay("players"); break;
                case FORGE_OVERLAY_PAGE.SETTINGS: SteamFriends.ActivateGameOverlay("settings"); break;
                case FORGE_OVERLAY_PAGE.ACHIEVEMENTS: SteamFriends.ActivateGameOverlay("achievements"); break;
                case FORGE_OVERLAY_PAGE.STATS: SteamFriends.ActivateGameOverlay("stats"); break;
                default: throw new ArgumentOutOfRangeException(nameof(page));
            }
        }
        /// <summary>Requests the existing Steam screenshot path, without installing a screenshot hook.</summary>
        public void RequestScreenshot() { RequireSession(); SteamScreenshots.TriggerScreenshot(); }
    }
}
