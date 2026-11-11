# SteamPipe preparation and customer artifact gate

**Version:** 0.6.1

This release prepares preview-only drafts. It does not log in, run steamcmd, upload content, create Steamworks objects or set a branch live. Real Steam distribution remains unverified until a partner account, game AppID, depot and actual test installation exist.

## Help: prepare before onboarding

Create an asset through Assets ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Create ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Geurts Game Forge ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Steam ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Distribution Profile in a game-owned project folder. Use the default DATA_SteamDistribution name or the project's established DATA naming variant. Open Tools ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Geurts Game Forge ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Steam ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ Distribution and select that asset. AppID and Windows depot ID may stay zero, and Player Executable may stay empty.

Choose a fresh lower_snake_case Draft ID. Review current draft and artifacts is passive. Review and create preview draft rechecks the frozen profile/content and creates once under `Builds/SteamPipeDrafts/<draft_id>`. Unassigned values become explicit REPLACE_GAME_APP_ID, REPLACE_WINDOWS_DEPOT_ID and REPLACE_CONTENT_ROOT tokens. Those unresolved templates cannot identify a product. Existing destinations are refused; partially created files are retained with an actionable result for review.

The app draft sets Preview=1, omits SetLive and contains no credentials or upload runner. It references the depot draft, which maps the explicit content root recursively and excludes development/test/account files. REVIEW.txt records the local scope; an existing player also produces a SHA-256 content inventory. Review the filters against your actual game before manually using Valve's tools. SteamPipe preview mode reports a file manifest without publishing a build, and branch promotion is a separate deliberate action. [Valve uploading guide](https://partner.steamgames.com/doc/sdk/uploading)

## Customer builds after IDs exist

Select CUSTOMER_STEAM_LAUNCH explicitly, enter the real game AppID (zero and sample 480 are refused), and select a Windows x64 Mono or IL2CPP profile with the same windowsBackend value in Steam configuration. Restart via Steam is optional; when enabled, it runs before initialization only in the standalone customer player. A true restart result disposes inactive ownership and quits this process without initialization. Editor Play rejects customer mode without acquiring native resources. Native development tests remain a separate explicit mode.

Use God's retained bootstrap scenes and save their authored state. Customer builds reject Development Build and verify the generated player defaults against the enabled customer configuration. The build validates the exact pinned wrapper and actual x64 plugin layout/binary. Build into a fresh output directory; a previous build receipt is never overwritten.

The post-build gate rejects duplicate/wrong native binaries, development AppID files, test assemblies and known Steam account/config artifacts in the customer inventory. It writes forge_steam_build.json only after successful supported output validation, recording the AppID, mode, backend, SDK pin and complete content-inventory checksum. The receipt explicitly leaves nativeAcceptanceVerified=false.

When AppID, depot ID and player path are all supplied, a distribution draft requires this exact matching customer receipt and unchanged complete artifacts. It does not establish ownership of those IDs, successful launch through Steam or depot correctness. Modifying output invalidates the receipt; rebuild into a fresh directory. Keep draft and SteamPipe cache directories outside the player content root.

## Public automation and final acceptance

`SteamDistribution.Review(profile)` freezes a local review without writing. `SteamDistribution.Save(review)` rechecks that exact content and creates the draft. Supported automation exposes `create_steam_distribution_draft` with a typed SteamDistributionReview payload, sharing the same owner/foundation/busy/path gates as the window. A saved draft reports actual paths and UNKNOWN distribution verification.

After onboarding, configure your Windows depot, packages/entitlements, launch options, private branch, published achievements/stats and cloud settings in Steamworks. Review and manually execute Valve's uploader using an authorized builder account; keep credentials out of assets, scripts, command history, receipts and releases. Test installation from Steam on the private branch, then actual game launch, expected AppID/account, callback/shutdown, overlay input, optional services and a clean machine before deliberate release promotion.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "packageVersion": "0.6.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.45.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## Hash-free artifact validation (0.6.1)

SteamPipe reviews compare file membership, sizes and modification times. Customer receipts validate AppID, package version and supported build profile without a content-checksum or artifact-inventory gate. Native SDK admission validates selected package/Git identity, x64 PE architecture and plugin settings without a binary digest. Release tooling retains actual tests and zero-warning compiler qualification without source/evidence digest equality. File observations do not certify byte integrity or native Steam acceptance.
