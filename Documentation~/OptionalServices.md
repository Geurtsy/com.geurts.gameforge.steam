# Explicit achievements, stats and cloud data

**Version:** 0.6.3

These optional services are implemented behind the pinned Steamworks.NET adapter. Both switches are off by default. Managed tests and local builds do not establish real-account, achievement-server or cloud synchronization acceptance.

## Help and no-code use

Keep Local development while no Steamworks partner account or AppID exists. Author components with Add Component ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Geurts Game Forge ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Steam. Configure a deliberate native session and enable the relevant service later, after your game exists in Steamworks. The same validation and services serve authored actions and public APIs.

`SteamAchievementBinding` uses the exact published achievement API name. Connect a game UnityEvent to `UnlockAndCommit`. Its result event reports cache rejection, unavailable session, busy storage, server rejection, timeout or account change. Acknowledged fires only after the matching stats-storage callback succeeds and while the component remains enabled. It does not create achievements in Steamworks.

`SteamStatBinding` uses the exact stat API name and setter matching its published integer or float type. `SetInteger` and `SetNumber` set absolute cache values; connect `Commit` to a deliberate milestone. Nonfinite values are rejected. Commit stores Steam's shared stats/achievement cache, so it can include other deliberate changes made in that session. Avoid high-frequency automatic commits: Valve documents storage rate limits and recommends meaningful game milestones. [Valve stats API](https://partner.steamgames.com/doc/api/ISteamUserStats)

`SteamCloudBinding` transfers only the explicit UTF-8 text supplied by SetText or its authored Text field. UploadNew creates only a missing file. ReviewRemote reads a replacement review without applying game data. ReplaceReviewed re-reads and checks that account, scoped file, timestamp, length and checksum still agree. Download strictly decodes UTF-8 and emits Downloaded; wire that event only to a game-owned validation/restore action. It never reads Save and Load directories or God settings. Invalid text, disabled components and late completions do not apply game state.

## Public APIs and boundaries

Borrow `IForgeAchievements` or `IForgeCloudStorage` from God using `BrickContext.TryGet`; listen for owned capability arrival/removal. Calls require Unity's main thread and an already owned connected Steam session. In local mode or when a switch is off, calls return UNAVAILABLE without resolving or loading the native adapter. Reading a status snapshot never activates it.

The SDK 1.64 profile synchronizes stats before process launch; it no longer exposes RequestCurrentStats. Exact achievement/stat accessors can still fail when dashboard configuration is missing, unpublished or mismatched. Unlock and stat setters report LOCAL_CHANGE. Commit awaits an owned, AppID-filtered UserStatsStored callback; only its successful result means server acknowledgement. After timeout, dispatch exception or account uncertainty, further stats writes require a fresh session so a late uncorrelated callback cannot acknowledge another commit. No automatic retries or resets occur.

Remote Storage names combine the configured lower_snake_case namespace and file ID as `<namespace>__<file_id>.gfg`. The double-underscore delimiter cannot occur inside valid IDs, so different namespace/file combinations cannot alias. Each ID is limited to 48 characters; filesystem paths and traversal are rejected. Payloads are bounded by the configured limit (default 1 MiB, maximum 16 MiB), account/app cloud opt-in and actual reported quota. Input bytes and successful read bytes are copied. One cloud operation is active at a time. Async call results are owned and disposed on completion, timeout, failure or stop. While callbacks are pending, the owner checks their individual deadlines against one frame time. A timed-out mutation may have committed. Review the current session state before retrying.

Cancellation is honoured before dispatch, including after a replacement review read. A dispatched operation is awaited; unregistering a callback cannot undo Steam I/O. A missing write result is UNKNOWN with MayHaveCommitted and blocks further cloud writes until a fresh session. Account changes discard read data or retain write uncertainty. Local saves stay intact in every cloud outcome.

Read and write results refer to Steam's local Remote Storage cache. File writes may synchronize later; they do not certify server upload or another device. Review checks narrow the local overwrite decision but are not atomic across devices or concurrent external writers. Steam/game conflict handling and another-device acceptance remain necessary. [Valve Remote Storage API](https://partner.steamgames.com/doc/api/ISteamRemoteStorage)

## Account-pinned slot integration

`IForgeAccountCloudStorage` is provided alongside the existing `IForgeCloudStorage`. Use `ReadForAccountAsync(expectedUserId, fileId, cancellation)` and `WriteForAccountAsync(expectedUserId, fileId, bytes, expected, cancellation)` for account-selected save transfers. The actual native account must equal the explicit selected ID before dispatch, including create-only writes with no remote revision. Empty IDs are invalid; changed accounts return ACCOUNT_CHANGED without dispatch. Subsequent reads, replacements and callbacks retain the ordinary account/content/quota/cancellation/uncertainty checks. Save and Load consumes this neutral God contract, never Steamworks or Steam concrete types.

## Local save integration and recovery

Choose one model per file scope: Steam Auto-Cloud for deliberately mapped local game save files, or this explicit Remote Storage API for game-produced bounded payloads. Do not overlap both. Auto-Cloud setup lives in Steamworks and requires your real AppID, deliberate exact save-path mapping, account isolation and quotas. It is not silently configured by this package. [Valve Steam Cloud guide](https://partner.steamgames.com/doc/features/cloud)

Save and Load owns its local envelope, slots, backup, migration and reversible gameplay restoration. Its optional cloud feature owns complete-slot validation, explicit account/copy review and atomic local import through IForgeAccountCloudStorage. Use that package's CloudSaving guide and the current Catalogue for its supported release. This Steam binding remains a general text transfer and never scans Save and Load files or automatically synchronizes slots. A Saved Value text participant can supply game-owned text through authored events, but games must validate their own payload before restoration. Never copy God module settings into cloud, scan persistentDataPath broadly, discard local saves after cloud failure or silently transfer progress between Steam accounts.

Preserve local/remote copies on conflict. Re-read before deliberate replacement. A game-specific merge or selection policy must be authored or implemented explicitly. Test offline changes, opt-out, quota/file-count exhaustion, rejected writes, account switching, another device and unknown results with the real game before claiming cloud saves are release-ready.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "packageVersion": "0.6.3",
  "dependencies": {
    "com.geurts.gameforge.god": "0.45.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
