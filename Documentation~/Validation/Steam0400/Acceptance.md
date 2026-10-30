# Candidate acceptance — Steam services and optional cloud saves

God 0.40.0, Steam 0.4.0 and Save and Load 0.5.0 are remote candidates, not released packages. Publication is blocked. Preserve the current catalogue pins and consumer installations.

Implemented source includes account-bound cloud consent, explicit rich presence/client utilities and local-first reviewed slot upload/import. Controlled tests cover no-transfer opt-in, stale local/remote copies, account changes, cancellation, corruption, commit-time local races, backup/no-gameplay-restore and uncertain writes. That initial test set compiled in the observed candidates but did not yield completed run results. Final source also adds an unexecuted regression rejecting cloud participant schema downgrades. No current test pass is claimed.

The complete attempt logs and exact dependency pins are in Attempts.json. The first run reached existing graphical confirmation tests that failed in headless mode. The two narrower runs recorded compiler build success with no C# warning/error diagnostic, then stalled before producing result XML. Each owned process was stopped; no run is left executing. Final punctuation repairs and cloud schema-downgrade protection require an exact-source compilation/test rerun.

Required remaining checks:

- Restore a supported, publication-authorized Odin/Quantum Console dependency baseline. The available test copy was an unchanged private QC compatibility profile and is not release evidence.
- Complete exact-source Unity Editor/recipe tests, plus relevant lifecycle PlayMode and supported stripped Windows x64 Mono/IL2CPP player acceptance, with complete zero-warning/error logs.
- Complete the changed authoring surfaces' required rendered/physical acceptance through a permitted environment. Headless structural checks cannot establish their visual quality; no desktop takeover was authorized.
- Keep real Steam AppID/account, published localization, friends' displayed presence, overlay/screenshot, cloud quota/offline/conflict/account/other-device/server acceptance explicitly unverified until their actual context exists. Do not promote a local cache result to server success.
- After required gates pass, merge each owner through its supported workflow, publish higher immutable releases, synchronize exact catalogue pins/usage evidence, and leave consumer updates to their explicit adoption flow.

The wrapper remains the verified-profile pin 2025.164.1 (SDK 1.64); official 2025.165.0 is newer and is not claimed compatible by this candidate. Multiplayer/FishNet/FishySteamworks policy from documentation 0.65.0 is preserved.
