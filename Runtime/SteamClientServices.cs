// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Steam
{
    /// <summary>Optional adapter surface for concrete client features, borrowed from the same owned native session.</summary>
    public interface ISteamClientBackend
    {
        string CurrentUserId { get; }
        bool Connected { get; }
        bool OverlayAvailable { get; }
        /// <summary>Reads this user's current presence field so owned cleanup can preserve another writer's value.</summary>
        string GetPresence(string key);
        /// <summary>Sets or removes one presence field, retaining Valve's cache-acceptance result.</summary>
        bool SetPresence(string key, string value);
        /// <summary>Reads application, language, build and local subscription observations.</summary>
        ForgePlatformApplication ReadApplication();
        /// <summary>Reads a bounded immediate-friend snapshot without fetching chat or sending invitations.</summary>
        IReadOnlyList<ForgePlatformFriend> ReadFriends(int maximumCount);
        /// <summary>Reads whether the explicit DLC is subscribed and installed locally.</summary>
        bool ContentInstalled(uint applicationId);
        /// <summary>Requests one validated overlay page.</summary>
        void OpenOverlay(FORGE_OVERLAY_PAGE page);
        /// <summary>Requests Steam's normal screenshot action without changing hooks or uploading files.</summary>
        void RequestScreenshot();
    }

    /// <summary>Explicit presence, bounded client observations and overlay actions; all use one bootstrap-owned native backend.</summary>
    internal sealed class SteamClientServices : IForgeRichPresence, IForgePlatformClient, IDisposable
    {
        private readonly Func<ISteamClientBackend> _resolve;
        private readonly bool _presenceEnabled, _utilitiesEnabled;
        private readonly int _thread = Thread.CurrentThread.ManagedThreadId;
        private ForgePresenceField[] _fields;
        private string _account;
        private ISteamClientBackend _publicationBackend;
        private bool _disposed, _uncertain;
        /// <summary>Freezes default-off configuration without resolving or initializing the adapter.</summary>
        internal SteamClientServices(SteamConfiguration configuration, Func<ISteamClientBackend> resolve)
        { _resolve = resolve; _presenceEnabled = configuration != null && configuration.mode != STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT && configuration.enableRichPresence; _utilitiesEnabled = configuration != null && configuration.mode != STEAM_EXECUTION_MODE.LOCAL_DEVELOPMENT && configuration.enableClientUtilities; }
        /// <summary>Checks owned main-thread, enabled service and actual account state before every action.</summary>
        private ForgePlatformResult Ready(bool presence, out ISteamClientBackend backend, out string account)
        {
            if (Thread.CurrentThread.ManagedThreadId != _thread) throw new InvalidOperationException("Steam client services require their owning Unity main thread.");
            backend = null; account = null;
            if (_disposed || !(presence ? _presenceEnabled : _utilitiesEnabled)) return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "This optional Steam client feature is off. Configure it explicitly; local gameplay remains available.");
            backend = _resolve();
            if (backend == null || !backend.Connected || string.IsNullOrEmpty(account = backend.CurrentUserId)) return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "A connected owned Steam session is required.");
            return null;
        }
        /// <summary>Validates exact external keys and UTF-8 byte bounds before any native presence change.</summary>
        internal static string ValidatePresence(IReadOnlyList<ForgePresenceField> fields)
        {
            if (fields == null || fields.Count < 1 || fields.Count > 30) return "Supply 1–30 explicit presence fields.";
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var utf8 = new UTF8Encoding(false, true);
            foreach (var field in fields)
            {
                if (field == null || string.IsNullOrEmpty(field.Key) || string.IsNullOrEmpty(field.Value) || field.Key.IndexOf('\0') >= 0 || field.Value.IndexOf('\0') >= 0 || !keys.Add(field.Key)) return "Presence fields need distinct nonempty keys/values without null characters.";
                try { if (utf8.GetByteCount(field.Key) >= 64 || utf8.GetByteCount(field.Value) >= 256) return "Presence keys must fit 63 UTF-8 bytes and values 255 UTF-8 bytes."; }
                catch (EncoderFallbackException) { return "Presence fields must contain valid UTF-8 text."; }
            }
            return null;
        }
        /// <summary>Publishes an exclusive bounded field set; failed/foreign keys are preserved and only owned fields are released.</summary>
        public ForgePresencePublication Publish(IReadOnlyList<ForgePresenceField> fields)
        {
            var issue = Ready(true, out var backend, out string account);
            if (issue != null) return new ForgePresencePublication(issue);
            string finding = ValidatePresence(fields);
            if (finding != null) return new ForgePresencePublication(Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, finding));
            if (_fields != null || _uncertain) return new ForgePresencePublication(Result(FORGE_PLATFORM_OPERATION.BUSY, "Release the existing presence publication first. Uncertain cleanup needs a fresh Steam session."));
            var owned = fields.Select(field => new ForgePresenceField(field.Key, field.Value)).ToArray();
            try
            {
                foreach (var field in owned) if (!string.IsNullOrEmpty(backend.GetPresence(field.Key))) return new ForgePresencePublication(Result(FORGE_PLATFORM_OPERATION.CONFLICT, "Another writer already owns presence key " + field.Key + ". Release it explicitly; no fields changed."));
                _fields = Array.Empty<ForgePresenceField>(); _account = account; _publicationBackend = backend;
                for (int index = 0; index < owned.Length; index++)
                {
                    if (backend.CurrentUserId != account) throw new InvalidOperationException("Account changed during presence publication.");
                    // Retain attempted fields before dispatch so an exception cannot strand an untracked cache change.
                    _fields = owned.Take(index + 1).ToArray();
                    if (!backend.SetPresence(owned[index].Key, owned[index].Value)) throw new InvalidOperationException("Steam rejected presence key " + owned[index].Key + ". Check published localization and provider limits.");
                }
                return new ForgePresencePublication(Result(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE, "Presence cache accepted the authored fields. Friends' display and localization are not verified."), ReleasePresence);
            }
            catch (Exception error)
            {
                try { ReleasePresence(); } catch (Exception cleanup) { return new ForgePresencePublication(new ForgePlatformResult(FORGE_PLATFORM_OPERATION.UNKNOWN, error.Message + " Cleanup: " + cleanup.Message, true)); }
                return new ForgePresencePublication(Result(FORGE_PLATFORM_OPERATION.FAILED, error.Message));
            }
        }
        /// <summary>Clears only unchanged owned values for the same account, preserving foreign updates and another account.</summary>
        private void ReleasePresence()
        {
            if (Thread.CurrentThread.ManagedThreadId != _thread) throw new InvalidOperationException("Release presence on its owning Unity thread.");
            var fields = _fields; var backend = _publicationBackend; string account = _account;
            _fields = null; _publicationBackend = null; _account = null;
            if (fields == null || backend == null) return;
            var errors = new List<string>();
            foreach (var field in fields)
            {
                try
                {
                    if (backend.CurrentUserId != account) { errors.Add("Account changed; old-account presence cleanup is unverified."); break; }
                    if (backend.GetPresence(field.Key) == field.Value && !backend.SetPresence(field.Key, "")) errors.Add("Steam refused removal of " + field.Key + ".");
                }
                catch (Exception error) { errors.Add(error.Message); }
            }
            if (errors.Count > 0) { _uncertain = true; throw new InvalidOperationException(string.Join(" ", errors)); }
        }
        /// <summary>Returns a read-only application snapshot, with account changes rejecting the result.</summary>
        public ForgePlatformValue<ForgePlatformApplication> GetApplication() => Read(backend => backend.ReadApplication());
        /// <summary>Reads a bounded current friends snapshot without communication side effects.</summary>
        public ForgePlatformValue<IReadOnlyList<ForgePlatformFriend>> GetFriends(int maximumCount = 100)
            => maximumCount < 1 || maximumCount > 500 ? new ForgePlatformValue<IReadOnlyList<ForgePlatformFriend>>(Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Choose a friend count between 1 and 500."), null) : Read(backend => backend.ReadFriends(maximumCount));
        /// <summary>Checks explicit DLC installation without acquiring, purchasing or installing content.</summary>
        public ForgePlatformValue<bool> IsContentInstalled(string applicationId)
            => uint.TryParse(applicationId, NumberStyles.None, CultureInfo.InvariantCulture, out uint id) && id > 0 ? Read(backend => backend.ContentInstalled(id)) : new ForgePlatformValue<bool>(Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Supply an explicit positive DLC AppID."), false);
        /// <summary>Reads on the owned thread and discards observations crossing an account change.</summary>
        private ForgePlatformValue<T> Read<T>(Func<ISteamClientBackend, T> read)
        {
            var issue = Ready(false, out var backend, out string account);
            if (issue != null) return new ForgePlatformValue<T>(issue, default);
            try { T value = read(backend); return backend.CurrentUserId == account ? new ForgePlatformValue<T>(Result(FORGE_PLATFORM_OPERATION.SUCCEEDED, "Current Steam client observation; no server authentication claim."), value) : new ForgePlatformValue<T>(Result(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed; observation discarded."), default); }
            catch (Exception error) { return new ForgePlatformValue<T>(Result(FORGE_PLATFORM_OPERATION.FAILED, error.Message), default); }
        }
        /// <summary>Requests one supported overlay page; acceptance does not certify rendering.</summary>
        public ForgePlatformResult OpenOverlay(FORGE_OVERLAY_PAGE page)
            => !Enum.IsDefined(typeof(FORGE_OVERLAY_PAGE), page) ? Result(FORGE_PLATFORM_OPERATION.INVALID_REQUEST, "Choose a supported overlay page.") : Dispatch(backend => backend.OpenOverlay(page), "Overlay request dispatched; actual rendering remains unverified.");
        /// <summary>Requests Steam's ordinary screenshot capture; no automatic library upload is performed by this package.</summary>
        public ForgePlatformResult RequestScreenshot() => Dispatch(backend => backend.RequestScreenshot(), "Screenshot requested. Saved-file completion and upload are not verified.");
        /// <summary>Requires an available overlay and reports dispatch exceptions as uncertain rather than pretending rollback.</summary>
        private ForgePlatformResult Dispatch(Action<ISteamClientBackend> action, string message)
        {
            var issue = Ready(false, out var backend, out string account); if (issue != null) return issue;
            if (!backend.OverlayAvailable) return Result(FORGE_PLATFORM_OPERATION.UNAVAILABLE, "Steam overlay is unavailable. Test a graphics-enabled Steam-launched Windows player.");
            try { action(backend); return backend.CurrentUserId == account ? Result(FORGE_PLATFORM_OPERATION.LOCAL_CHANGE, message) : new ForgePlatformResult(FORGE_PLATFORM_OPERATION.ACCOUNT_CHANGED, "Account changed after client request; its effect is uncertain.", true); }
            catch (Exception error) { return new ForgePlatformResult(FORGE_PLATFORM_OPERATION.UNKNOWN, "Client request effect is uncertain: " + error.Message, true); }
        }
        /// <summary>Creates an actual result without promoting local cache evidence to server acknowledgement.</summary>
        private static ForgePlatformResult Result(FORGE_PLATFORM_OPERATION status, string message) => new ForgePlatformResult(status, message);
        /// <summary>Releases owned presence before the native session shuts down.</summary>
        public void Dispose() { if (_disposed) return; _disposed = true; ReleasePresence(); }
    }
}
