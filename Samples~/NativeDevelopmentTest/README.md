# Native development test checklist - incomplete acceptance

Importing this sample performs no work. Obtain explicit isolated interaction authorization and a suitable Steam client/account/App ID context. Save Steam development test with the correct nonzero development App ID, use retained SCN_BigBang and a Windows x64 Mono development player, and start a fresh process.

Record source commits, Unity/wrapper/native versions, backend and launch context without unnecessary account data. Verify actual initialization and App ID, provider-qualified identity, callback pumping while simulation is paused, connectivity observations, overlay activation/deactivation in a Steam-launched standalone, opted-in gameplay maps with overlapping input leases, and shutdown/host cleanup. Repeat failure and permitted reload scenarios. Reject duplicate owners and preserve foreign files. The vendor's sample ID 480 never represents your game.

No result is recorded here. Until these actual tests pass, native integration and overlay rendering remain unverified. This checklist does not authorize a store, depot or upload pipeline.
