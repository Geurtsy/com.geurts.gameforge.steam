# Steam lifecycle and recovery

God discovers SteamBrick through its ordinary attributed-brick lifecycle. Editor authoring registers passive cached status. Local development creates no adapter, callback host or native-attempt guard. Explicit native mode verifies unambiguous retained SCN_BigBang ownership and asks God's vendor-neutral native registry for the exact configured AppID. A matching Multiplayer-owned session is borrowed. Otherwise Steam reserves ownership before acquiring the process guard and initializing its module-owned driver. Actual initialized AppID must match saved intent. Neither brick requires the other.

After successful initialization, an owned CTRL_Steam_Runtime remains in SCN_BigBang. Update pumps callbacks independently of simulation time scale, with bounded connectivity/persona refresh. Identity is provider-qualified and lossless text. Native initialized, client connected, identity available, overlay supported and overlay active are independent observations. SDK overlay support is not rendering acceptance. Status/identity inspection and health checks read cached state and never retry native startup.

Both modules pump through the same lease with Time.frameCount; God dispatches the native source at most once per frame. Consumer release detaches its callbacks without shutting down another owner's session. Owner withdrawal or account/application change invalidates every lease and closes all registered lobbies/transports/callbacks before SDK shutdown. Shutdown requested inside a callback waits until the callback pump returns. The backend immediately notifies SteamSession to clear cached identity/overlay and cancel service work, without waiting for another tick. Failures retain cleanup details. The process guard still blocks unsafe same-process reinitialization. A module must register all native-dependent resources with its lease.

An attempt marker in the OS temporary directory survives managed reload so an unproven same-process native retry is refused. Scene/domain reload combinations never authorize automatic reacquisition. Start a fresh Editor/player process before another deliberate native test. Existing SteamManager or conflicting imports must be reconciled manually; Forge never shuts down foreign integrations. Do not delete an active process marker to force retry.

Optional input cooperation requires adding SteamOverlayInput and assigning an Input Action Asset plus exact gameplay map names. It consumes neutral overlay events and acquires God's shared suspension lease. Overlapping console, loading or other leases keep gameplay suspended until the last owner releases; originally disabled maps remain disabled. UI maps are untouched unless deliberately selected. God 0.49.0 registry events reconnect enabled overlay input components after registry startup or replacement. Registry shutdown, provider removal, inactive or unknown overlay state, and component disable release this component's lease. The native callback pump retains its frame cadence. No automatic simulation pause, mute or settings UI is imposed.

If configuration cannot load, preserve the file and correct it explicitly. If the wrapper differs, restore the tested source through project Package Manager and compile. Missing DLL/invalid architecture/init errors retain actual details without inventing an account cause. Check the configured App ID, launch context, Windows user and entitlement only in a permitted native test. Disable native mode and start a fresh process for ordinary local development.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.steam",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.inputsystem": "1.20.0",
    "com.unity.modules.jsonserialize": "1.0.0"
  },
  "packageVersion": "0.6.4"
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
