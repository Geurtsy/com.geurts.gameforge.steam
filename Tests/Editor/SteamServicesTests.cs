// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Steam.Editor.Tests
{
    /// <summary>Injected adapter tests prove managed ownership and policy, not a real Steam account or server.</summary>
    internal sealed class SteamServicesTests
    {
        private FakeServices _backend;
        private SteamServices _service;
        private double _time;
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [SetUp] public void SetUp()
        {
            _time = 0; _backend = new FakeServices();
            _service = new SteamServices(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST, developmentAppId = 480, enableAchievements = true, enableRemoteStorage = true, maxCloudBytes = 32, operationTimeoutSeconds = 5 }, () => _backend, () => _time);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [TearDown] public void TearDown() => _service.Dispose();
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [Test] public void LocalModeAndDisabledServicesNeverResolveAnAdapter()
        {
            using (var local = new SteamServices(new SteamConfiguration { enableAchievements = true, enableRemoteStorage = true }, () => throw new Exception("must not resolve")))
            {
                Assert.That(local.Unlock("ACH_TEST").Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
                Assert.That(local.ReadAsync("save").Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
                Assert.That(local.WriteAsync("save", new byte[1]).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
            }
            using (var disabled = new SteamServices(new SteamConfiguration { mode = STEAM_EXECUTION_MODE.STEAM_DEVELOPMENT_TEST }, () => throw new Exception("off"))) Assert.That(disabled.CommitAsync().Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator CachedAchievementAndTypedStatsNeedExplicitAcknowledgement()
        {
            Assert.That(_service.Unlock("ACH_TEST").Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
            Assert.That(_service.SetInteger("SCORE", 4).Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
            Assert.That(_service.GetInteger("SCORE").Value, Is.EqualTo(4));
            Assert.That(_service.SetNumber("DISTANCE", 1.5f).Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
            Assert.That(_service.GetNumber("DISTANCE").Value, Is.EqualTo(1.5f));
            var commit = _service.CommitAsync(); Assert.That(commit.IsCompleted, Is.False);
            Assert.That(_service.Unlock("OTHER").Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY));
            _backend.Store(new SteamNativeCompletion(true, "ack")); yield return null; Assert.That(commit.Result.Succeeded, Is.True); Assert.That(_backend.Disposals, Is.EqualTo(1));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator FailedStoreDoesNotCertifyAchievements()
        {
            var commit = _service.CommitAsync(); _backend.Store(new SteamNativeCompletion(false, "InvalidParam")); yield return null;
            Assert.That(commit.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.FAILED)); Assert.That(commit.Result.Message, Does.Contain("InvalidParam"));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator StatsTimeoutBlocksRetryAndIgnoresLateAcknowledgement()
        {
            var commit = _service.CommitAsync(); var late = _backend.Store; _time = 6; _service.Tick(); yield return null;
            Assert.That(commit.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN)); Assert.That(commit.Result.MayHaveCommitted, Is.True);
            Assert.That(_service.CommitAsync().Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY));
            late(new SteamNativeCompletion(true, "late")); Assert.That(commit.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN));
        }
        /// <summary>Expires overlapping stats and cloud callbacks only when each operation reaches its own deadline.</summary>
        /// <returns>The managed callback and timeout checks to run in the isolated test runner.</returns>
        [UnityTest] public IEnumerator PendingOperationsExpireAtTheirOwnDeadlines()
        {
            var stats = _service.CommitAsync();
            _time = 2;
            var cloud = _service.WriteAsync("slot", Bytes("one"));

            _time = 4.99;
            _service.Tick();
            Assert.That(stats.IsCompleted || cloud.IsCompleted, Is.False);
            Assert.That(_backend.Disposals, Is.Zero);

            _time = 5;
            _service.Tick();
            yield return null;
            Assert.That(stats.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN));
            Assert.That(cloud.IsCompleted, Is.False);
            Assert.That(_backend.Disposals, Is.EqualTo(1));

            _time = 7;
            _service.Tick();
            yield return null;
            Assert.That(cloud.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN));
            Assert.That(stats.Result.MayHaveCommitted && cloud.Result.MayHaveCommitted, Is.True);
            Assert.That(_backend.Disposals, Is.EqualTo(2));
        }

        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator StatsAccountChangeDoesNotAcknowledgeAnotherAccount()
        {
            var commit = _service.CommitAsync(); _backend.Account = "other"; _backend.Store(new SteamNativeCompletion(true, "ack")); yield return null;
            Assert.That(commit.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED)); Assert.That(commit.Result.MayHaveCommitted, Is.True);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [Test] public void InvalidApiAndNonfiniteValuesPreserveTheCache()
        {
            Assert.That(_service.Unlock("../bad").Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            Assert.That(_service.SetNumber("STAT", float.NaN).Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            Assert.That(_service.SetNumber("STAT", float.PositiveInfinity).Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST)); Assert.That(_backend.Changes, Is.Zero);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator NewCloudFileIsScopedCopiedAndAcknowledgesOnlyTheCache()
        {
            byte[] input = Bytes("one"); var write = _service.WriteAsync("slot_one", input); input[0] = (byte)'x';
            Assert.That(_backend.WriteName, Is.EqualTo("game_save__slot_one.gfg")); Assert.That(Encoding.UTF8.GetString(_backend.WriteBytes), Is.EqualTo("one"));
            _backend.Write(new SteamNativeCompletion(true, "cache")); yield return null; Assert.That(write.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE)); Assert.That(write.Result.Succeeded, Is.False);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator NewOnlyPreservesExistingDataAndReplacementRequiresContentReview()
        {
            _backend.FileBytes = Bytes("one"); var create = _service.WriteAsync("slot", Bytes("two")); _backend.CompleteRead(); yield return null;
            Assert.That(create.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.CONFLICT)); Assert.That(_backend.Writes, Is.Zero);
            var read = _service.ReadAsync("slot"); _backend.CompleteRead(); yield return null; var review = read.Result.Revision;
            _backend.FileBytes = Bytes("bad"); var replace = _service.WriteAsync("slot", Bytes("new"), review); _backend.CompleteRead(); yield return null;
            Assert.That(replace.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.CONFLICT), "Same length and timestamp still require the actual checksum."); Assert.That(_backend.Writes, Is.Zero);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator ReviewedReplacementChecksAccountAndExactFile()
        {
            _backend.FileBytes = Bytes("one"); var read = _service.ReadAsync("slot"); _backend.CompleteRead(); yield return null;
            var review = read.Result.Revision; var replace = _service.WriteAsync("slot", Bytes("two"), review); _backend.CompleteRead(); yield return null;
            _backend.Write(new SteamNativeCompletion(true, "cache")); yield return null; Assert.That(replace.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
            _backend.Account = "other"; Assert.That(_service.WriteAsync("slot", Bytes("two"), review).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED));
            _backend.Account = "account"; Assert.That(_service.WriteAsync("another", Bytes("two"), review).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator ReadAccountAndMetadataChangesDiscardReturnedData()
        {
            _backend.FileBytes = Bytes("one"); var read = _service.ReadAsync("slot"); _backend.Account = "other"; _backend.CompleteRead(); yield return null;
            Assert.That(read.Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED)); Assert.That(read.Result.Bytes, Is.Null);
            _backend.Account = "account"; read = _service.ReadAsync("slot"); _backend.Timestamp++; _backend.CompleteRead(); yield return null;
            Assert.That(read.Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.CONFLICT));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [Test] public void CloudScopeOptInLimitsQuotaAndOfflineStateRefuseDispatch()
        {
            Assert.That(_service.WriteAsync("../slot", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            Assert.That(_service.WriteAsync("bad__slot", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            Assert.That(_service.WriteAsync("bad_", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            Assert.That(_service.WriteAsync("slot", new byte[33]).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            _backend.Quota = 2; Assert.That(_service.WriteAsync("slot", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.QUOTA_EXCEEDED));
            _backend.Enabled = false; Assert.That(_service.ReadAsync("slot").Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
            _backend.Enabled = true; _backend.Online = false; Assert.That(_service.WriteAsync("slot", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE)); Assert.That(_backend.Writes, Is.Zero);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [Test] public void OversizedRemoteFilesArePreservedWithoutReading()
        {
            _backend.FileBytes = new byte[33]; Assert.That(_service.ReadAsync("slot").Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST)); Assert.That(_backend.Reads, Is.Zero);
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator CloudBusyTimeoutAndLateCallbackDoNotClaimUndoOrSuccess()
        {
            var write = _service.WriteAsync("slot", Bytes("one")); var late = _backend.Write;
            Assert.That(_service.ReadAsync("slot").Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY));
            _time = 6; _service.Tick(); yield return null; Assert.That(write.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN)); Assert.That(write.Result.MayHaveCommitted, Is.True);
            Assert.That(_service.WriteAsync("slot", Bytes("two")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY));
            late(new SteamNativeCompletion(true, "late")); Assert.That(write.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN));
        }
        /// <summary>A missing native I/O outcome cannot be treated as a confirmed refused write.</summary>
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator NativeIoFailureRetainsUncertaintyAndBlocksCloudRetry()
        {
            var write = _service.WriteAsync("slot", Bytes("one"));
            _backend.Write(new SteamNativeCompletion(false, "I/O result unavailable", uncertain: true)); yield return null;
            Assert.That(write.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNKNOWN)); Assert.That(write.Result.MayHaveCommitted, Is.True);
            Assert.That(_service.WriteAsync("slot", Bytes("two")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.BUSY));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator CancellationBeforeDispatchAndAfterDispatchHaveDifferentEvidence()
        {
            using (var cancel = new CancellationTokenSource())
            {
                cancel.Cancel(); Assert.That(_service.WriteAsync("slot", Bytes("one"), cancellation: cancel.Token).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.CANCELLED)); Assert.That(_backend.Writes, Is.Zero);
            }
            using (var cancel = new CancellationTokenSource())
            {
                var write = _service.WriteAsync("slot", Bytes("one"), cancellation: cancel.Token); cancel.Cancel(); Assert.That(write.IsCompleted, Is.False);
                _backend.Write(new SteamNativeCompletion(true, "cache")); yield return null; Assert.That(write.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE));
            }
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [UnityTest] public IEnumerator ShutdownCompletesOwnedReadsAndWritesWithoutNativeUndoClaims()
        {
            var write = _service.WriteAsync("slot", Bytes("one")); var commit = _service.CommitAsync(); _service.Dispose(); yield return null;
            Assert.That(write.Result.MayHaveCommitted && commit.Result.MayHaveCommitted, Is.True); Assert.That(_backend.Disposals, Is.EqualTo(2));
            Assert.That(_service.ReadAsync("slot").Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.UNAVAILABLE));
        }
        /// <summary>Exercises the named managed policy with an isolated adapter; no real Steam access occurs.</summary>
        [Test] public void BindingValidationAndUtf8InputsArePassive()
        {
            var owner = new GameObject("CTRL_Steam_Bindings_Test");
            try
            {
                var achievement = owner.AddComponent<SteamAchievementBinding>(); var stat = owner.AddComponent<SteamStatBinding>(); var cloud = owner.AddComponent<SteamCloudBinding>();
                Assert.That(achievement.ConfigurationIssue(), Is.Null); achievement.apiName = "bad/name"; Assert.That(achievement.ConfigurationIssue(), Is.Not.Null);
                Assert.That(stat.ConfigurationIssue(), Is.Null); cloud.fileId = "../slot"; Assert.That(cloud.ConfigurationIssue(), Is.Not.Null); cloud.fileId = "slot"; cloud.SetText("Perth ☀"); Assert.That(cloud.text, Is.EqualTo("Perth ☀"));
                Assert.That(_backend.Changes + _backend.Reads + _backend.Writes, Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }
        /// <summary>Account-pinned APIs reject a changed real account before any new-file read/write, then acknowledge only the selected cache.</summary>
        [UnityTest] public IEnumerator AccountPinnedCreateRequiresSelectedRealAccount()
        {
            IForgeAccountCloudStorage selected = _service; _backend.Account = "other";
            Assert.That(selected.WriteForAccountAsync("account", "slot", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED));
            Assert.That(selected.ReadForAccountAsync("account", "slot").Result.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED));
            Assert.That(selected.WriteForAccountAsync("", "slot", Bytes("one")).Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.INVALID_REQUEST));
            Assert.That(_backend.Reads, Is.Zero); Assert.That(_backend.Writes, Is.Zero);
            var write = selected.WriteForAccountAsync("other", "slot", Bytes("one"));
            _backend.Write(new SteamNativeCompletion(true, "cache")); yield return null;
            Assert.That(write.Result.Status, Is.EqualTo(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE)); Assert.That(write.Result.Succeeded, Is.False);
        }
        /// <summary>Encodes a fixture's cloud file contents.</summary>
        /// <param name="value">The test value to encode.</param>
        /// <returns>The UTF-8 bytes.</returns>
        private static byte[] Bytes(string value) => Encoding.UTF8.GetBytes(value);
        /// <summary>Counts callback registration disposal once per fake subscription.</summary>
        private sealed class Token : IDisposable
        {
            private Action _dispose;

            /// <summary>Creates a registration that records its first disposal.</summary>
            /// <param name="dispose">The action that records disposal.</param>
            internal Token(Action dispose) { _dispose = dispose; }

            /// <summary>Invokes the disposal action once.</summary>
            public void Dispose()
            {
                var dispose = _dispose;
                _dispose = null;
                dispose?.Invoke();
            }
        }
        /// <summary>Provides deterministic account, stats and cloud behavior without a native client.</summary>
        private sealed class FakeServices : ISteamServicesBackend
        {
            internal string Account = "account"; internal bool Online = true, Enabled = true;
            internal ulong Quota = 100; internal byte[] FileBytes; internal long Timestamp = 1;
            internal int Changes, Reads, Writes, Disposals, Integer; internal float Number;
            internal Action<SteamNativeCompletion> Store, Read, Write;
            internal string WriteName; internal byte[] WriteBytes;
            public string CurrentUserId => Account; public bool Connected => Online;
            /// <summary>Reports an existing locked achievement.</summary>
            /// <param name="name">The requested achievement name.</param>
            /// <param name="unlocked">The cached unlock state.</param>
            /// <returns>True for the fake provider.</returns>
            public bool GetAchievement(string name, out bool unlocked) { unlocked = false; return true; }
            /// <summary>Records a staged unlock.</summary>
            /// <param name="name">The requested achievement name.</param>
            /// <returns>True when the fake provider accepts it.</returns>
            public bool Unlock(string name) { Changes++; return true; }
            /// <summary>Returns the current fake integer stat.</summary>
            /// <param name="name">The requested stat name.</param>
            /// <param name="value">The stored integer.</param>
            /// <returns>True for the fake provider.</returns>
            public bool GetInteger(string name, out int value) { value = Integer; return true; }
            /// <summary>Returns the current fake numeric stat.</summary>
            /// <param name="name">The requested stat name.</param>
            /// <param name="value">The stored number.</param>
            /// <returns>True for the fake provider.</returns>
            public bool GetNumber(string name, out float value) { value = Number; return true; }
            /// <summary>Stages a fake integer stat and records the mutation.</summary>
            /// <param name="name">The requested stat name.</param>
            /// <param name="value">The value to stage.</param>
            /// <returns>True when the fake provider accepts it.</returns>
            public bool SetInteger(string name, int value) { Integer = value; Changes++; return true; }
            /// <summary>Stages a fake numeric stat and records the mutation.</summary>
            /// <param name="name">The requested stat name.</param>
            /// <param name="value">The value to stage.</param>
            /// <returns>True when the fake provider accepts it.</returns>
            public bool SetNumber(string name, float value) { Number = value; Changes++; return true; }
            /// <summary>Records a pending store callback for the test to drive.</summary>
            /// <param name="complete">The callback awaiting the test's simulated acknowledgement.</param>
            /// <returns>The observable registration token.</returns>
            public IDisposable BeginStore(Action<SteamNativeCompletion> complete) { Store = complete; return new Token(() => Disposals++); }
            /// <summary>Returns the configured fake cloud availability and quota.</summary>
            /// <param name="availableBytes">The configured quota.</param>
            /// <returns>Whether fake cloud access is enabled.</returns>
            public bool CloudEnabled(out ulong availableBytes) { availableBytes = Quota; return Enabled; }
            /// <summary>Reports the size and timestamp of the fake cache file.</summary>
            /// <param name="name">The requested cache name.</param>
            /// <returns>The stored metadata, or a missing-file size.</returns>
            public SteamCloudFile InspectFile(string name) => new SteamCloudFile(FileBytes?.Length ?? -1, Timestamp);
            /// <summary>Records a pending cloud read callback.</summary>
            /// <param name="name">The requested cache name.</param>
            /// <param name="length">The expected byte length.</param>
            /// <param name="complete">The callback the test can invoke.</param>
            /// <returns>The observable registration token.</returns>
            public IDisposable BeginRead(string name, int length, Action<SteamNativeCompletion> complete) { Read = complete; Reads++; return new Token(() => Disposals++); }
            /// <summary>Captures the scoped name and bytes for a pending write.</summary>
            /// <param name="name">The target cache name.</param>
            /// <param name="bytes">The dispatched data.</param>
            /// <param name="complete">The callback the test can invoke.</param>
            /// <returns>The observable registration token.</returns>
            public IDisposable BeginWrite(string name, byte[] bytes, Action<SteamNativeCompletion> complete) { Write = complete; WriteName = name; WriteBytes = bytes; Writes++; return new Token(() => Disposals++); }
            /// <summary>Delivers a copy of the current fake file to the pending read.</summary>
            internal void CompleteRead() => Read(new SteamNativeCompletion(true, "read", (byte[])FileBytes.Clone()));
        }
    }
}
