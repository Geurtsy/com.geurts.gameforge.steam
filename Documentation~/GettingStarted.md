# Getting started with Steam 0.4.0

> Candidate 0.4.0: publication and installation are blocked pending current source acceptance. See [the current validation record](AIUsabilityValidation.json). Earlier release results retained in this guide do not certify the candidate.
Use Windows x64, Unity 6000.6.3f1 or newer and a matching Mono or IL2CPP Windows x64 scripting backend. Install God 0.40.0 or newer, its licensed Odin Inspector and Quantum Console prerequisites, and validated local Commandments 0.51.0 or newer. This package requires no other Forge peer. Adopt published immutable package sources manually; do not use a moving branch for consumer installation.

1. In Package Manager, add the official project dependency `https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#c21a8f0e31c56ae8707130967faf491f7dd7c0d8`. This is a project-level Git dependency, never a nested Git dependency in this brick's package.json.
2. Wait for successful compilation. The vendor import hook may add STEAMWORKS_NET and create a missing project-root steam_appid.txt containing 480. These are vendor development side effects; neither enables Forge's native mode nor identifies your game. Existing files are preserved.
3. Open Tools > Geurts Game Forge > Steam, or the Steam entry in God's installed brick menu. Inspect local preparation. Missing, different or conflicting imports receive actionable findings; the tool does not replace them.
4. Keep **Local development** for ordinary authoring, Play and local Windows builds. Zero App ID and no Steam client are valid. Edit an Odin draft, then Review and save configuration. Only this brick's settings file is saved, for the next Play/player launch. Unsaved drafts survive closure/domain reload for the Editor session.
5. Use God's separate bootstrap setup to create retained SCN_BigBang and SCN_DevPlayground, enabled first and second in the selected Build Profile. Inspect Windows preparation, build and inspect the output. Tools never switch profiles or edit scenes automatically.

Enter **Mono** or **IL2CPP** in the draft's **Windows Backend** field, then Review and save configuration. Select the same backend in the Windows x64 Build Profile. A mismatch blocks the build with both values shown; Forge never changes the profile or saved configuration implicitly. Existing Mono settings retain their meaning and defaults. The new backend does not activate native Steam.

Settings use `ProjectSettings/GeurtsGameForge/com.geurts.gameforge.steam.json` and God's generated build defaults. Malformed existing files are reported and preserved. Reload discards an unsaved draft only after explicit confirmation. Save rejects busy Unity state, disabled/unavailable ownership, incompatible documentation and evidence changed since review.

Native development testing is a separate explicit mode requiring a nonzero development App ID, matching external launch context, suitable client/account access and a fresh process. File presence never opts in. This package does not create AppID files. Local development never starts/restarts Steam; optional customer-player restart requires a deliberately selected real AppID and launch policy. See [Compatibility](Compatibility.md) before selecting native mode. Native behavior and overlay rendering are not certified by a successful local prerequisite check.

Import the optional Local Preparation sample through Package Manager for a cached-status component. The Native Development Test sample contains a deliberate human verification checklist; importing it cannot activate Steam. Optional Settings, UI, Scene Loading, Diagnostics and Audio remain independent peers. See [Lifecycle](Lifecycle.md) for opt-in input cooperation and cleanup, [Optional services](OptionalServices.md) for achievements/stats and explicit cloud data, and [Distribution](Distribution.md) for account-free preview drafts.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "dependencies": {
    "com.geurts.gameforge.god": "0.40.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.4.0"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
