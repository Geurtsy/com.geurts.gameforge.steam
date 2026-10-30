# Explicit achievements, stats and cloud data

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.

**Version:** 0.4.0

These optional services are implemented behind the pinned Steamworks.NET adapter. Every service switch is off by default. Managed tests and local builds do not establish real-account, achievement-server or cloud synchronization acceptance.

## Help and no-code use

Keep Local development while no Steamworks partner account or AppID exists. Author components with Add Component → Geurts Game Forge → Steam. Configure a deliberate native session and enable the relevant service later, after your game exists in Steamworks. The same validation and services serve authored actions and public APIs.

`SteamAchievementBinding` uses the exact published achievement API name. Connect a game UnityEvent to `UnlockAndCommit`. Its result event reports cache rejection, unavailable session, busy storage, server rejection, timeout or account change. Acknowledged fires only after the matching stats-storage callback succeeds and while the component remains enabled. It does not create achievements in Steamworks.

`SteamStatBinding` uses the exact stat API name and setter matching its published integer or float type. `SetInteger` and `SetNumber` set absolute cache values; connect `Commit` to a deliberate milestone. Nonfinite values are rejected. Commit stores Steam's shared stats/achievement cache, so it can include other deliberate changes made in that session. Avoid high-frequency automatic commits: Valve documents storage rate limits and recommends meaningful game milestones. [Valve stats API](https://partner.steamgames.com/doc/api/ISteamUserStats)

`SteamCloudBinding` transfers only the explicit UTF-8 text supplied by SetText or its authored Text field. UploadNew creates only a missing file. ReviewRemote reads a replacement review without applying game data. ReplaceReviewed re-reads and checks that account, scoped file, timestamp, length and checksum still agree. Download strictly decodes UTF-8 and emits Downloaded; wire that event only to a game-owned validation/restore action. It never reads Save and Load directories or God settings. Invalid text, disabled components and late completions do not apply game state.

## Public APIs and boundaries

Borrow `IForgeAchievements` or `IForgeCloudStorage` from God using `BrickContext.TryGet`; listen for owned capability arrival/removal. Calls require Unity's main thread and an already owned connected Steam session. In local mode or when a switch is off, calls return UNAVAILABLE without resolving or loading the native adapter. Reading a status snapshot never activates it.

The SDK 1.64 profile synchronizes stats before process launch; it no longer exposes RequestCurrentStats. Exact achievement/stat accessors can still fail when dashboard configuration is missing, unpublished or mismatched. Unlock and stat setters report LOCAL_CHANGE. Commit awaits an owned, AppID-filtered UserStatsStored callback; only its successful result means server acknowledgement. After timeout, dispatch exception or account uncertainty, further stats writes require a fresh session so a late uncorrelated callback cannot acknowledge another commit. No automatic retries or resets occur.

Remote Storage names combine the configured lower_snake_case namespace and file ID as `<namespace>__<file_id>.gfg`. The double-underscore delimiter cannot occur inside valid IDs, so different namespace/file combinations cannot alias. Each ID is limited to 48 characters; filesystem paths and traversal are rejected. Payloads are bounded by the configured limit (default 1 MiB, maximum 16 MiB), account/app cloud opt-in and actual reported quota. Input bytes and successful read bytes are copied. One cloud operation is active at a time. Async call results are owned and disposed on completion, timeout, failure or stop.

Cancellation is honoured before dispatch, including after a replacement review read. A dispatched operation is awaited; unregistering a callback cannot undo Steam I/O. A missing write result is UNKNOWN with MayHaveCommitted and blocks further cloud writes until a fresh session. Account changes discard read data or retain write uncertainty. Local saves stay intact in every cloud outcome.

Read and write results refer to Steam's local Remote Storage cache. File writes may synchronize later; they do not certify server upload or another device. Review checks narrow the local overwrite decision but are not atomic across devices or concurrent external writers. Steam/game conflict handling and another-device acceptance remain necessary. [Valve Remote Storage API](https://partner.steamgames.com/doc/api/ISteamRemoteStorage)

## Local save integration and recovery

Choose one model per file scope: Steam Auto-Cloud for deliberately mapped local game save files, or this explicit Remote Storage API for game-produced bounded payloads. Do not overlap both. Auto-Cloud setup lives in Steamworks and requires your real AppID, deliberate exact save-path mapping, account isolation and quotas. It is not silently configured by this package. [Valve Steam Cloud guide](https://partner.steamgames.com/doc/features/cloud)

Save and Load owns its local envelope, slots, backup, migration and reversible gameplay restoration. The optional Save and Load 0.5.0 candidate adds explicit slot transfer through God's `IForgeAccountCloudStorage`, without a mandatory Steam package dependency. Its `SaveCloudBinding` references an existing Save Load Binding. Enablement binds the observed account and uploads nothing. Review both copies, then explicitly keep the reviewed local or cloud copy. An import retains the previous local primary as backup and does not restore gameplay. Ordinary Load remains game-controlled. Check the authoritative catalogue before installation; an unreleased candidate is not an available release.

Account-bound reads and writes take a caller-approved `ForgePlatformIdentity`, including create-only writes with no previous revision. A provider/account change rejects that consent before dispatch; it cannot silently bind a missing cloud file to a different account. Never copy God module settings into cloud, scan persistentDataPath broadly, discard local saves after cloud failure or silently transfer progress between accounts.

Preserve local/remote copies on conflict. Re-read before deliberate replacement. A game-specific merge or selection policy must be authored or implemented explicitly. Test offline changes, opt-out, quota/file-count exhaustion, rejected writes, account switching, another device and unknown results with the real game before claiming cloud saves are release-ready.

## Rich presence and client utilities

Enable Rich Presence explicitly in Steam Configuration. Create a Presence Definition using Create → Geurts Game Forge → Steam, author the game's exact keys/values, and assign it to a Rich Presence Binding. Connect Publish to a deliberate game-owned state change and Release to its end. Editing an asset publishes nothing. The returned `IForgeRichPresence.Publish` lease owns only those unchanged fields; disposal preserves other writers and accounts. Uncertain cleanup requires a fresh session before more publication.

Use `steam_display` with a valid published localization token for modern friends-list display. The API checks 1–30 distinct fields, keys below 64 UTF-8 bytes, values below 256 bytes and valid text. No location, level, lobby or join semantics are invented. Presence acceptance describes the client cache, not another player's screen. [Valve presence API](https://partner.steamgames.com/doc/api/ISteamFriends#SetRichPresence), [enhanced rich presence](https://partner.steamgames.com/doc/features/enhancedrichpresence).

Enable Client Utilities explicitly, then add Client Utilities Binding. Its normal UnityEvent/Inspector controls read application/language/build/subscription information, a bounded friend list, and a selected DLC's installed observation. They can request a named overlay page or screenshot. Custom code uses the same `IForgePlatformClient`. These observations do not authenticate users or authorize commerce. Requests report dispatch, not rendered-overlay or saved-screenshot success. No messages, invitations, purchases, installs or screenshot uploads are implemented. See the [feature coverage matrix](FeatureCoverage.md) for the complete boundary.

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
