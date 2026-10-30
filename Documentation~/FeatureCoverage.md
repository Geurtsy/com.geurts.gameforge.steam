# Steam feature coverage

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.

**Version:** 0.4.0

Audit date: 30 October 2026. This is a candidate implementation inventory, not a claim of full Steamworks support or released availability. The authoritative catalogue remains the installation source. Native Steam account, rendered client and server/device acceptance remain unverified.

| Feature family | Implementation and normal workflow | Evidence boundary / remaining owner |
| --- | --- | --- |
| Lifecycle, identity, restart | One bootstrap-owned Windows x64 session; local mode stays passive; explicit customer restart policy. | Existing adapter plus controlled lifecycle tests. Real AppID, launch, account and shutdown acceptance outstanding. |
| Achievements and stats | Exact authored API names, typed setters, explicit commit and matching callback acknowledgement. | Dashboard definitions and real server acknowledgement unverified; no automatic reset. |
| Rich presence | New reusable definition and binding; explicit publish/release; neutral owned lease; UTF-8 limits; preserves foreign fields. | Published localization and friends' actual display unverified. Game owns text, state and join policy. |
| Cloud files | Bounded Remote Storage bytes, quota checks, explicit account consent, create-only or exact revision replacement. | Cache outcomes only; real quota, account, offline, other-device and server sync unverified. |
| Save and Load cloud slots | Optional peer uses the neutral account-bound contract. Enable, compare, keep local or keep cloud. Import keeps backup; normal Load restores later. | Candidate Save and Load 0.5.0; no automatic synchronization, newest-wins or game merge policy. Real-file controlled-provider checks do not prove native sync. |
| Friends and application metadata | New bounded immediate-friends snapshot and app/language/build/subscription observations. | Read-only client facts. No chat, invitations, avatars, server authentication or friends-presence polling. |
| DLC and Families | New explicit installed-DLC and family-shared subscription observations. | No purchase, installation, entitlement enforcement, family management or secure server authorization. |
| Overlay and screenshots | Named overlay requests, screenshot request, existing selected-map input suspension. | Actual graphics, physical input and saved-file acceptance unverified; no screenshot hooks or uploads. |
| Distribution | Existing reviewed preview-only SteamPipe drafts and artifact checks. | Partner account, depots, upload, private branch installation and release remain external operator work. |
| Multiplayer, lobbies, networking, relay, servers and voice | Not implemented by this Steam change. | Multiplayer owner retains the documented FishNet/FishySteamworks single-session direction. Requires explicit transport, authority and session policy. |
| Steam Input and Remote Play | No Steam Input action layer or Remote Play Together integration. | Needs game-authored action manifests/controller mapping and device acceptance; ordinary Unity Input support is not Steam Input support. |
| Leaderboards | No leaderboard query/upload API. | Needs authored board identity, sort/display rules, score authority and upload policy. Achievement/stat support does not supply leaderboards. |
| Workshop and UGC | No browsing, download, subscription or publishing API. | Needs game content format, validation, installation/conflict handling, consent and moderation policy. |
| Inventory, microtransactions, authentication, anti-cheat and bans | No implementation. | Requires product economy/security decisions, secure trusted services and partner configuration; client subscription flags are not authentication. |
| Timelines, notifications, HTML surface, DRM, error reporting, Cloud Play, Steam Audio and store/community programs | No implementation. | Separate SDKs, product-specific UX/content, trusted backend or partner/operator setup as applicable. No support inferred from a working Steam session. |

The current official wrapper release is **2025.165.0 / SDK 1.65**. This candidate deliberately retains the already selected **2025.164.1 / SDK 1.64**, commit `c21a8f0e31c56ae8707130967faf491f7dd7c0d8`; it does not claim the newest profile is tested. Updating the wrapper requires coordinated native binary/API verification and prerequisite-owner changes, then the same acceptance gates. [Official releases](https://github.com/rlabrecque/Steamworks.NET/releases).

The matrix compares this package's source to Valve's [feature catalogue](https://partner.steamgames.com/doc/features). Specific contract references: [rich presence](https://partner.steamgames.com/doc/features/enhancedrichpresence), [friends API](https://partner.steamgames.com/doc/api/ISteamFriends), [cloud](https://partner.steamgames.com/doc/features/cloud), [Remote Storage](https://partner.steamgames.com/doc/api/ISteamRemoteStorage), [application/DLC observations](https://partner.steamgames.com/doc/api/ISteamApps), and [screenshots](https://partner.steamgames.com/doc/api/ISteamScreenshots). Descriptions of implemented/missing features are a source audit, not claims made by Valve.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "packageVersion": "0.4.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.40.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
