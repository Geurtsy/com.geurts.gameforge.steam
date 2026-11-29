// IMPORTANT: Follow the active Geurts technical, code, naming, authoring and folder techniques.
using System;
using System.Text;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace Geurts.GameForge.Steam
{
    /// <summary>No-code explicit UTF-8 game-data transfer. Downloads apply only through authored UnityEvent listeners.</summary>
    [AddComponentMenu("Geurts Game Forge/Steam/Cloud Text Binding")]
    public sealed class SteamCloudBinding : MonoBehaviour
    {
        [ForgeSection("Cloud file"), BoxGroup("Cloud file/Values", false), Tooltip("Lower_snake_case game file ID within the configured cloud namespace. This is not a local filesystem path.")]
        public string fileId = "game_data";
        [ForgeSection("Cloud file"), BoxGroup("Cloud file/Values", false), TextArea, Tooltip("Explicit UTF-8 game payload to upload. No settings, local save directories or other profiles are discovered.")]
        public string text = "";
        [ForgeSection("Events"), BoxGroup("Events/Values", false), Tooltip("Complete strictly decoded UTF-8 text after an explicit Download. Connect only to game-owned restore/validation actions.")]
        public UnityEvent<string> downloaded = new UnityEvent<string>();
        [ForgeSection("Events"), BoxGroup("Events/Values", false), Tooltip("Actual cache result. A LOCAL_CHANGE acknowledges Steam's local cache and leaves server sync unverified.")]
        public UnityEvent<string> result = new UnityEvent<string>();
        private ForgeCloudRevision _review;
        private string _reviewFile;
        private bool _busy;
        private int _generation;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        /// <summary>Checks authored data without accessing files or Steam.</summary>
        /// <returns>An actionable finding, or null.</returns>
        public string ConfigurationIssue() => !SteamServices.ValidFileId(fileId) ? "Choose a lower_snake_case file ID of at most 48 characters." : text == null || text.Length > 16777216 ? "Provide bounded game text of at most 16 MiB; the service's byte limit may be smaller." : null;
        /// <summary>Sets game-owned text from a UnityEvent; never uploads implicitly.</summary>
        /// <param name="value">Complete explicit text payload.</param>
        public void SetText(string value) { if (value == null || value.Length > 16777216) throw new ArgumentException("Supply bounded game text."); text = value; }
        /// <summary>Reads a replacement review without invoking gameplay download listeners.</summary>
        public void ReviewRemote() => Read(false);
        /// <summary>Reads and emits complete UTF-8 data for explicit game-owned validation or application.</summary>
        public void Download() => Read(true);
        /// <summary>Creates a new file only. Existing remote cache data is preserved with a CONFLICT result.</summary>
        public void UploadNew() => Write(false);
        /// <summary>Replaces only the exact account-qualified cache content from ReviewRemote or Download.</summary>
        public void ReplaceReviewed() => Write(true);
        /// <summary>Resolves the current owned Steam cloud capability for an explicitly invoked binding action.</summary>
        /// <returns>The Steam cloud service when the live capability is available.</returns>
        private IForgeCloudStorage Service()
        {
            string issue = ConfigurationIssue(); if (issue != null) { result.Invoke(issue); return null; }
            if (BrickHost.Current?.TryGet<IForgeCloudStorage>(out var service) == true) return service;
            result.Invoke("No cloud provider is available. Local saves remain usable."); return null;
        }
        /// <summary>Asynchronously reviews or downloads the selected scoped file and checks binding lifetime before updating results.</summary>
        /// <param name="apply">Whether to publish the decoded text through the download event.</param>
        private async void Read(bool apply)
        {
            if (!isActiveAndEnabled) return;
            if (_busy) { result.Invoke("A cloud request is pending."); return; }
            var service = Service(); if (service == null) return; _busy = true; int generation = _generation; string file = fileId;
            try
            {
                var read = await service.ReadAsync(file);
                if (!this || !isActiveAndEnabled || generation != _generation || file != fileId) return;
                _review = read.Result.Succeeded ? read.Revision : null; _reviewFile = file;
                if (read.Result.Succeeded && apply) downloaded.Invoke(Utf8.GetString(read.Bytes));
                result.Invoke(read.Result.Status + ": " + read.Result.Message);
            }
            catch (Exception error) { if (this && isActiveAndEnabled && generation == _generation) result.Invoke("Cloud text read failed: " + error.Message); }
            finally { _busy = false; }
        }
        /// <summary>Dispatches a new-file or reviewed-replacement write through the current Steam cloud provider.</summary>
        /// <param name="replace">Whether the caller is applying a previously reviewed cache revision.</param>
        private async void Write(bool replace)
        {
            if (!isActiveAndEnabled) return;
            if (_busy) { result.Invoke("A cloud request is pending."); return; }
            if (replace && (_review == null || _reviewFile != fileId)) { result.Invoke("Review this remote file before choosing replacement."); return; }
            var service = Service(); if (service == null) return; _busy = true; int generation = _generation;
            try
            {
                var outcome = await service.WriteAsync(fileId, Utf8.GetBytes(text), replace ? _review : null);
                if (!this || !isActiveAndEnabled || generation != _generation) return;
                if (outcome.Status == FORGE_PLATFORM_OPERATION.LOCAL_CHANGE || outcome.MayHaveCommitted) _review = null;
                result.Invoke(outcome.Status + ": " + outcome.Message);
            }
            catch (Exception error) { if (this && isActiveAndEnabled && generation == _generation) result.Invoke("Cloud text write failed: " + error.Message); }
            finally { _busy = false; }
        }
        /// <summary>Drops the reviewed file and invalidates pending UI results when the binding disables.</summary>
        private void OnDisable() { _generation++; _review = null; }
    }
}
