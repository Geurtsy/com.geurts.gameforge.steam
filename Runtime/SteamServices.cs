// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Managed native-operation observation; a cache acknowledgement does not prove server synchronization.</summary>
    public sealed class SteamNativeCompletion
    {
        public bool Success { get; }
        public string Detail { get; }
        public byte[] Bytes { get; }
        public bool Uncertain { get; }
        /// <summary>Captures the actual SDK callback outcome without exposing SDK types.</summary>
        /// <param name="success">Whether the native callback succeeded.</param>
        /// <param name="detail">Native result explanation.</param>
        /// <param name="bytes">Complete read buffer, or null for writes.</param>
        /// <param name="uncertain">The native call result could not establish the dispatched write's effect.</param>
        public SteamNativeCompletion(bool success, string detail, byte[] bytes = null, bool uncertain = false)
        { Success = success; Detail = detail ?? ""; Bytes = bytes; Uncertain = uncertain; }
    }
    /// <summary>Exact current Remote Storage cache metadata; missing files have length -1.</summary>
    public readonly struct SteamCloudFile
    {
        public int Length { get; }
        public long Timestamp { get; }
        /// <summary>Captures actual metadata without reading or changing a file.</summary>
        /// <param name="length">Nonnegative length, or -1 for missing.</param>
        /// <param name="timestamp">Provider timestamp for an existing file.</param>
        public SteamCloudFile(int length, long timestamp) { Length = length; Timestamp = timestamp; }
    }
    /// <summary>Optional adapter extension. Every returned registration belongs to the requesting session.</summary>
    public interface ISteamServicesBackend
    {
        string CurrentUserId { get; }
        bool Connected { get; }
        /// <summary>Reads an exact published achievement from the current Steam cache.</summary>
        /// <param name="name">Exact case-sensitive dashboard API name.</param>
        /// <param name="unlocked">Observed flag meaningful only on true.</param>
        /// <returns>Whether Steam supplied the named cache entry.</returns>
        bool GetAchievement(string name, out bool unlocked);
        /// <summary>Sets a named achievement in the Steam cache without assuming server storage.</summary>
        /// <param name="name">Exact published API name.</param>
        /// <returns>Actual cache-setter acceptance.</returns>
        bool Unlock(string name);
        /// <summary>Reads a published integer stat.</summary>
        /// <param name="name">Exact published integer API name.</param>
        /// <param name="value">Observed absolute value.</param>
        /// <returns>Whether the typed cache accessor succeeded.</returns>
        bool GetInteger(string name, out int value);
        /// <summary>Reads a published numeric stat.</summary>
        /// <param name="name">Exact published floating-point API name.</param>
        /// <param name="value">Observed numeric value.</param>
        /// <returns>Whether the typed cache accessor succeeded.</returns>
        bool GetNumber(string name, out float value);
        /// <summary>Sets an absolute integer stat in Steam's cache.</summary>
        /// <param name="name">Exact published integer API name.</param>
        /// <param name="value">Game-owned absolute integer.</param>
        /// <returns>Actual typed cache-setter acceptance.</returns>
        bool SetInteger(string name, int value);
        /// <summary>Sets a finite absolute numeric stat in Steam's cache.</summary>
        /// <param name="name">Exact published floating-point API name.</param>
        /// <param name="value">Game-owned finite absolute value.</param>
        /// <returns>Actual typed cache-setter acceptance.</returns>
        bool SetNumber(string name, float value);
        /// <summary>Submits cached stats and owns the filtered UserStatsStored callback.</summary>
        /// <param name="complete">Actual matching callback result, invoked on the main thread.</param>
        /// <returns>A disposable callback registration, including on refused dispatch.</returns>
        IDisposable BeginStore(Action<SteamNativeCompletion> complete);
        /// <summary>Checks current account/app cloud opt-in and actual byte quota.</summary>
        /// <param name="availableBytes">Actual remaining quota, meaningful only on true.</param>
        /// <returns>Whether both opt-ins and quota inspection succeeded.</returns>
        bool CloudEnabled(out ulong availableBytes);
        /// <summary>Inspects current scoped cache metadata without changing content.</summary>
        /// <param name="name">Validated namespace-qualified provider filename.</param>
        /// <returns>Actual length/timestamp, or length -1 when missing.</returns>
        SteamCloudFile InspectFile(string name);
        /// <summary>Starts a bounded complete asynchronous read.</summary>
        /// <param name="name">Validated scoped cache name.</param>
        /// <param name="length">Validated expected byte length.</param>
        /// <param name="complete">Actual read call result.</param>
        /// <returns>The owned call-result registration.</returns>
        IDisposable BeginRead(string name, int length, Action<SteamNativeCompletion> complete);
        /// <summary>Starts an asynchronous cache write; disposing the registration does not undo native I/O.</summary>
        /// <param name="name">Validated scoped cache name.</param>
        /// <param name="bytes">Complete bounded payload owned by the caller.</param>
        /// <param name="complete">Actual write call result.</param>
        /// <returns>The owned call-result registration.</returns>
        IDisposable BeginWrite(string name, byte[] bytes, Action<SteamNativeCompletion> complete);
    }

    /// <summary>Account-bound optional services. Local mode never resolves the adapter or loads a native DLL.</summary>
    internal sealed class SteamServices : IForgeAchievements, IForgeAccountCloudStorage, IDisposable
    {
        private readonly Func<ISteamServicesBackend> _backend;
        private readonly SteamConfiguration _configuration;
        private readonly Func<double> _clock;
        private readonly int _thread = Thread.CurrentThread.ManagedThreadId;
        private readonly List<Pending> _pending = new List<Pending>();
        private bool _disposed, _statsBusy, _cloudBusy, _statsUncertain, _cloudUncertain;
        internal SteamServices(SteamConfiguration configuration, Func<ISteamServicesBackend> backend, Func<double> clock = null)
        { _configuration = configuration == null ? new SteamConfiguration() : JsonUtility.FromJson<SteamConfiguration>(JsonUtility.ToJson(configuration)); _backend = backend; _clock = clock ?? (() => Time.realtimeSinceStartupAsDouble); }
        private static ForgePlatformResult Result(FORGE_PLATFORM_OPERATION status, string message, bool uncertain = false) => new ForgePlatformResult(status, message, uncertain);
        private void MainThread() { if (Thread.CurrentThread.ManagedThreadId != _thread) throw new InvalidOperationException("Steam services require their owning Unity main thread."); }
        internal static bool ValidApiName(string name) => name != null && Regex.IsMatch(name, "\\A[A-Za-z0-9_]{1,128}\\z");
        internal static bool ValidFileId(string name) => name != null && name.Length <= 48 && Regex.IsMatch(name, "\\A[a-z][a-z0-9]*(?:_[a-z0-9]+)*\\z");
        private ForgePlatformResult Ready(bool cloud, out ISteamServicesBackend backend, out string account)
        {
            MainThread(); backend = null; account = null;
            if (_disposed || _configuration.mode == STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT || !(cloud ? _configuration.enableRemoteStorage : _configuration.enableAchievements))
                return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "This optional Steam service is off. Local gameplay remains available.");
            backend = _backend();
            if (backend == null || !backend.Connected || string.IsNullOrEmpty(account = backend.CurrentUserId))
                return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "A connected owned Steam session and observed account are required.");
            return null;
        }
        private ForgePlatformResult Name(string name) => ValidApiName(name) ? null : Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Use the exact published Steam API name (1–128 letters, digits or underscores).");
        /// <inheritdoc/>
        public ForgePlatformValue<bool> GetAchievement(string apiName)
        {
            var issue = Ready(false, out var backend, out _) ?? Name(apiName);
            if (issue != null) return new ForgePlatformValue<bool>(issue, false);
            bool ok = backend.GetAchievement(apiName, out bool value);
            return new ForgePlatformValue<bool>(Result(ok ? FORGE_PLATFORM_OPERATION.SUCCEEDED : FORGE_PLATFORM_OPERATION.UNAVAILABLE, ok ? "Observed Steam achievement cache." : "Achievement unavailable. Publish the exact API name in Steamworks and check this account's stats."), value);
        }
        /// <inheritdoc/>
        public ForgePlatformValue<int> GetInteger(string apiName)
        {
            var issue = Ready(false, out var backend, out _) ?? Name(apiName);
            if (issue != null) return new ForgePlatformValue<int>(issue, 0);
            bool ok = backend.GetInteger(apiName, out int value);
            return new ForgePlatformValue<int>(Result(ok ? FORGE_PLATFORM_OPERATION.SUCCEEDED : FORGE_PLATFORM_OPERATION.UNAVAILABLE, ok ? "Observed integer stat cache." : "Published integer stat unavailable."), value);
        }
        /// <inheritdoc/>
        public ForgePlatformValue<float> GetNumber(string apiName)
        {
            var issue = Ready(false, out var backend, out _) ?? Name(apiName);
            if (issue != null) return new ForgePlatformValue<float>(issue, 0);
            bool ok = backend.GetNumber(apiName, out float value) && !float.IsNaN(value) && !float.IsInfinity(value);
            return new ForgePlatformValue<float>(Result(ok ? FORGE_PLATFORM_OPERATION.SUCCEEDED : FORGE_PLATFORM_OPERATION.UNAVAILABLE, ok ? "Observed numeric stat cache." : "Published finite numeric stat unavailable."), ok ? value : 0);
        }
        /// <inheritdoc/>
        public ForgePlatformResult Unlock(string apiName) => Change(apiName, backend => backend.Unlock(apiName));
        /// <inheritdoc/>
        public ForgePlatformResult SetInteger(string apiName, int value) => Change(apiName, backend => backend.SetInteger(apiName, value));
        /// <inheritdoc/>
        public ForgePlatformResult SetNumber(string apiName, float value)
        {
            MainThread();
            return float.IsNaN(value) || float.IsInfinity(value) ? Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Stat value must be finite.") : Change(apiName, backend => backend.SetNumber(apiName, value));
        }
        private ForgePlatformResult Change(string name, Func<ISteamServicesBackend, bool> change)
        {
            var issue = Ready(false, out var backend, out _) ?? Name(name);
            if (issue != null) return issue;
            if (_statsBusy || _statsUncertain) return Result(FORGE_PLATFORM_OPERATION.BUSY, "Await the pending stats acknowledgement; uncertain storage requires a fresh Steam session.");
            return change(backend) ? Result(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE, "Steam cache accepted the change. Commit explicitly to await server acknowledgement.") : Result(FORGE_PLATFORM_OPERATION.FAILED, "Steam refused the cache change. Check the published API name, stat type and constraints.");
        }
        /// <inheritdoc/>
        public async Task<ForgePlatformResult> CommitAsync(CancellationToken cancellation = default)
        {
            var issue = Ready(false, out var backend, out string account);
            if (issue != null) return issue;
            if (cancellation.IsCancellationRequested) return Result(FORGE_PLATFORM_OPERATION.CANCELLED, "Cancelled before stats dispatch.");
            if (_statsBusy || _statsUncertain) return Result(FORGE_PLATFORM_OPERATION.BUSY, "Stats storage is pending or uncertain. A fresh session is required after uncertainty.");
            _statsBusy = true;
            try
            {
                var completion = await Await(callback => backend.BeginStore(callback), true, false);
                if (completion == null) return Result(FORGE_PLATFORM_OPERATION.UNKNOWN, "No reliable stats acknowledgement. Steam may persist its cache later; start a fresh session before another commit.", true);
                if (backend.CurrentUserId != account) { _statsUncertain = true; return Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed during stats storage; do not infer which account persisted changes.", true); }
                return Result(completion.Success ? FORGE_PLATFORM_OPERATION.SUCCEEDED : FORGE_PLATFORM_OPERATION.FAILED, completion.Success ? "Steam acknowledged server storage of its stats and achievement cache." : completion.Detail);
            }
            catch (Exception error) { _statsUncertain = true; return Result(FORGE_PLATFORM_OPERATION.UNKNOWN, "Stats dispatch failed with uncertain effect: " + error.Message, true); }
            finally { _statsBusy = false; }
        }
        private ForgePlatformResult Cloud(string fileId, out ISteamServicesBackend backend, out string account, out string name, out ulong quota)
        {
            name = null; quota = 0;
            var issue = Ready(true, out backend, out account);
            if (issue != null) return issue;
            if (!ValidFileId(fileId) || !ValidFileId(_configuration.cloudNamespace)) return Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Use lower_snake_case file and namespace IDs of at most 48 characters.");
            if (!backend.CloudEnabled(out quota)) return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "Steam Cloud is disabled for this account/app or its quota is unavailable. No local data was changed.");
            // A delimiter excluded from valid IDs prevents namespace/file combinations from aliasing.
            name = _configuration.cloudNamespace + "__" + fileId + ".gfg";
            return null;
        }
        /// <summary>Observes the actual current cloud account without enabling a service or starting Steam.</summary>
        public ForgePlatformValue<ForgePlatformIdentity> GetCloudAccount()
        {
            var issue = Cloud("account_probe", out _, out string account, out _, out _);
            return new ForgePlatformValue<ForgePlatformIdentity>(issue ?? Result(FORGE_PLATFORM_OPERATION.SUCCEEDED, "Current account and cloud opt-in observed; no transfer requested."),
                issue == null ? new ForgePlatformIdentity("steam", account) : null);
        }
        /// <summary>Reads for exactly the account the caller approved; cached persona names are not used as identity.</summary>
        public Task<ForgeCloudRead> ReadForAccountAsync(string fileId, ForgePlatformIdentity account, CancellationToken cancellation = default)
        {
            var issue = ApprovedAccount(account);
            return issue == null ? ReadForAccount(fileId, account, cancellation) : Task.FromResult(new ForgeCloudRead(issue));
        }
        /// <summary>Binds create-only and replacement writes to approved identity before entering the guarded operation.</summary>
        public Task<ForgePlatformResult> WriteForAccountAsync(string fileId, byte[] bytes, ForgePlatformIdentity account, ForgeCloudRevision expected = null, CancellationToken cancellation = default)
        {
            var issue = ApprovedAccount(account);
            return issue == null ? WriteForAccount(fileId, bytes, expected, account, cancellation) : Task.FromResult(issue);
        }
        /// <summary>Rechecks native account immediately on the same main thread used for dispatch.</summary>
        private ForgePlatformResult ApprovedAccount(ForgePlatformIdentity approved)
        {
            var current = GetCloudAccount();
            if (!current.Result.Succeeded) return current.Result;
            return approved == null || approved.ProviderId != "steam" || approved.UserId != current.Value.UserId
                ? Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Cloud account differs from explicit opt-in. Disable, review the new account and enable again; no transfer occurred.") : null;
        }
        /// <inheritdoc/>
        public Task<ForgeCloudRead> ReadAsync(string fileId, CancellationToken cancellation = default) => ReadForAccount(fileId, null, cancellation);
        /// <summary>Freezes the approved account at the same native observation that starts the read.</summary>
        private async Task<ForgeCloudRead> ReadForAccount(string fileId, ForgePlatformIdentity approved, CancellationToken cancellation)
        {
            var issue = Cloud(fileId, out var backend, out string account, out string name, out _);
            if (issue != null) return new ForgeCloudRead(issue);
            if (approved != null && (approved.ProviderId != "steam" || approved.UserId != account)) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed before cloud read dispatch."));
            if (cancellation.IsCancellationRequested) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.CANCELLED, "Cancelled before cloud dispatch."));
            if (_cloudBusy) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.BUSY, "An owned cloud operation is pending."));
            _cloudBusy = true;
            try { return await Read(backend, account, name); }
            catch (Exception error) { return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.FAILED, "Cloud read failed: " + error.Message)); }
            finally { _cloudBusy = false; }
        }
        private async Task<ForgeCloudRead> Read(ISteamServicesBackend backend, string account, string name)
        {
            var before = backend.InspectFile(name);
            if (before.Length < 0) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.NOT_FOUND, "No scoped Steam cache file exists."));
            if (before.Length > _configuration.maxCloudBytes) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Remote file exceeds the authored byte limit; it was preserved."));
            SteamNativeCompletion completion = before.Length == 0 ? new SteamNativeCompletion(true, "Empty cache file.", Array.Empty<byte>()) : await Await(callback => backend.BeginRead(name, before.Length, callback), false, true);
            if (completion == null) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.UNKNOWN, "Cloud read ended without a reliable callback."));
            if (backend.CurrentUserId != account) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed during cloud read; returned data was discarded."));
            if (!completion.Success || completion.Bytes == null || completion.Bytes.Length != before.Length) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.FAILED, completion.Detail));
            var after = backend.InspectFile(name);
            if (before.Length != after.Length || before.Timestamp != after.Timestamp) return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.CONFLICT, "Steam cache changed during the read. Review again before applying data."));
            return new ForgeCloudRead(Result(FORGE_PLATFORM_OPERATION.SUCCEEDED, "Read the current account's Steam cache. Server sync and gameplay application are separate."), completion.Bytes,
                new ForgeCloudRevision("steam", account, name, after.Timestamp, after.Length, Hash(completion.Bytes)));
        }
        /// <inheritdoc/>
        public Task<ForgePlatformResult> WriteAsync(string fileId, byte[] bytes, ForgeCloudRevision expected = null, CancellationToken cancellation = default)
            => WriteForAccount(fileId, bytes, expected, null, cancellation);
        /// <summary>Retains the approved account throughout review, quota recheck, dispatch and callback completion.</summary>
        private async Task<ForgePlatformResult> WriteForAccount(string fileId, byte[] bytes, ForgeCloudRevision expected, ForgePlatformIdentity approved, CancellationToken cancellation)
        {
            var issue = Cloud(fileId, out var backend, out string account, out string name, out ulong quota);
            if (issue != null) return issue;
            if (approved != null && (approved.ProviderId != "steam" || approved.UserId != account)) return Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed before cloud write review.");
            if (bytes == null || bytes.Length > _configuration.maxCloudBytes) return Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Supply a complete payload within the authored byte limit.");
            if (cancellation.IsCancellationRequested) return Result(FORGE_PLATFORM_OPERATION.CANCELLED, "Cancelled before cloud dispatch.");
            if (_cloudBusy || _cloudUncertain) return Result(FORGE_PLATFORM_OPERATION.BUSY, "Cloud I/O is pending or a prior write is uncertain. Reconcile in a fresh Steam session.");
            if (expected != null && (expected.ProviderId != "steam" || expected.UserId != account || expected.FileName != name)) return Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Replacement review belongs to a different account, provider or file.");
            var ownedBytes = (byte[])bytes.Clone(); _cloudBusy = true; bool dispatched = false;
            try
            {
                var existing = await Read(backend, account, name);
                if (existing.Result.Status != FORGE_PLATFORM_OPERATION.NOT_FOUND && !existing.Result.Succeeded) return existing.Result;
                if (expected == null && existing.Result.Succeeded || expected != null && (!existing.Result.Succeeded || !Matches(expected, existing.Revision))) return Result(FORGE_PLATFORM_OPERATION.CONFLICT, "The current cache differs from the explicit replacement review. Read and choose again; no overwrite occurred.");
                if (_disposed || backend.CurrentUserId != account) return Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Session or account changed before cloud write.");
                if (cancellation.IsCancellationRequested) return Result(FORGE_PLATFORM_OPERATION.CANCELLED, "Cancelled before cloud write dispatch.");
                if (!backend.Connected || !backend.CloudEnabled(out quota)) return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "Cloud connection or account/app opt-in changed before dispatch.");
                long oldLength = existing.Revision?.Length ?? 0;
                if ((ulong)Math.Max(0, ownedBytes.Length - oldLength) > quota) return Result(FORGE_PLATFORM_OPERATION.QUOTA_EXCEEDED, "Steam reports insufficient cloud quota; no write was dispatched.");
                dispatched = true;
                var completion = await Await(callback => backend.BeginWrite(name, ownedBytes, callback), true, true);
                if (completion == null) return Result(FORGE_PLATFORM_OPERATION.UNKNOWN, "Cloud write was dispatched without a reliable result. Preserve local saves and reconcile the Steam cache in a fresh session.", true);
                if (completion.Uncertain) { _cloudUncertain = true; return Result(FORGE_PLATFORM_OPERATION.UNKNOWN, completion.Detail + " Final cache effect is uncertain; reconcile in a fresh session.", true); }
                if (backend.CurrentUserId != account) { _cloudUncertain = true; return Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed after cloud dispatch; final write ownership is uncertain.", true); }
                return Result(completion.Success ? FORGE_PLATFORM_OPERATION.LOCAL_CHANGE : FORGE_PLATFORM_OPERATION.FAILED, completion.Success ? "Steam acknowledged the local Remote Storage cache write. Server upload is not verified." : completion.Detail);
            }
            catch (Exception error) { if (dispatched) _cloudUncertain = true; return Result(dispatched ? FORGE_PLATFORM_OPERATION.UNKNOWN : FORGE_PLATFORM_OPERATION.FAILED, error.Message, dispatched); }
            finally { _cloudBusy = false; }
        }
        private static bool Matches(ForgeCloudRevision a, ForgeCloudRevision b) => b != null && a.Timestamp == b.Timestamp && a.Length == b.Length && a.Sha256 == b.Sha256;
        private static string Hash(byte[] bytes) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        private Task<SteamNativeCompletion> Await(Func<Action<SteamNativeCompletion>, IDisposable> begin, bool write, bool cloud)
        {
            var pending = new Pending { Source = new TaskCompletionSource<SteamNativeCompletion>(), Deadline = _clock() + _configuration.operationTimeoutSeconds, Write = write, Cloud = cloud };
            _pending.Add(pending);
            try
            {
                var registration = begin(value => Finish(pending, value));
                if (pending.Done) registration?.Dispose(); else pending.Registration = registration;
            }
            catch { Finish(pending, null); throw; }
            return pending.Source.Task;
        }
        private void Finish(Pending pending, SteamNativeCompletion completion)
        {
            if (pending.Done) return; pending.Done = true; _pending.Remove(pending);
            if (completion == null && pending.Write) { if (pending.Cloud) _cloudUncertain = true; else _statsUncertain = true; }
            try { pending.Registration?.Dispose(); }
            finally { pending.Source.TrySetResult(completion); }
        }
        internal void Tick() { MainThread(); foreach (var pending in _pending.ToArray()) if (_clock() >= pending.Deadline) Finish(pending, null); }
        /// <summary>Withdraws owned callbacks and completes pending tasks without claiming native I/O was undone.</summary>
        public void Dispose()
        {
            MainThread(); if (_disposed) return; _disposed = true; var failures = new List<Exception>();
            foreach (var pending in _pending.ToArray()) try { Finish(pending, null); } catch (Exception error) { failures.Add(error); }
            if (failures.Count > 0) throw new AggregateException("Steam service registration cleanup failed.", failures);
        }
        private sealed class Pending { internal TaskCompletionSource<SteamNativeCompletion> Source; internal IDisposable Registration; internal double Deadline; internal bool Write, Cloud, Done; }
    }
}
