// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Steam.Editor
{
    /// <summary>Passive themed Steam preparation surface with retained Odin drafts and explicit reviewed saves.</summary>
    public sealed class SteamWindow : EditorWindow
    {
        private const string DraftKey = "Geurts.GameForge.Steam.Draft", BaselineKey = DraftKey + ".Baseline";
        private SteamSettingsView _view;
        private UnityEditor.Editor _inspector;
        private ForgeAuthoringValidation _validation;
        private readonly List<ForgeAuthoringSection> _sections = new List<ForgeAuthoringSection>();
        private Label _message, _overview, _tabSummary, _saveReason;
        private IVisualElementScheduledItem _gateRefresh;
        private ScrollView _body;
        private string _baseline, _tab = "Overview";
        private Button _save;
        private SteamDistributionProfile _distribution;
        private UnityEditor.Editor _distributionInspector;
        /// <summary>Opens the installed owner's standalone or embedded menu surface without starting Steam.</summary>
        [MenuItem("Tools/Geurts Game Forge/Steam"), BrickEditorMenu(SteamBrick.PackageId)]
        public static void Open() => ForgeEditorTheme.OpenWindow<SteamWindow>(new Vector2(420, 360), "Steam").Show();
        /// <summary>Builds native Toolkit controls around an Odin inspector; opening performs no project mutation.</summary>
        public void CreateGUI()
        {
            DisposeSections(); rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            rootVisualElement.style.paddingLeft = rootVisualElement.style.paddingRight = 12; rootVisualElement.style.paddingTop = 12;
            var title = new Label("Steam preparation"); title.style.fontSize = 22; title.style.marginBottom = 8; rootVisualElement.Add(title);
            rootVisualElement.Add(Text("Windows x64 • Steam services are off by default • Partner account and AppID can be added later"));
            _validation ??= new ForgeAuthoringValidation(EvaluateAuthoring);
            var tabs = new VisualElement(); tabs.style.flexDirection = FlexDirection.Row; tabs.style.flexWrap = Wrap.Wrap; tabs.style.marginTop = 16;
            foreach (string label in new[] { "Overview", "Configuration", "Services", "Distribution", "Validation", "Help" })
            { string selected = label; tabs.Add(new Button(() => { _tab = selected; DrawTab(); }) { text = label, name = "steam_tab_" + label.ToLowerInvariant() }); }
            rootVisualElement.Add(tabs);
            _tabSummary = Text(""); _tabSummary.style.marginTop = 8; rootVisualElement.Add(_tabSummary);
            _message = Text(""); _message.style.marginTop = _message.style.marginBottom = 12; rootVisualElement.Add(_message);
            _body = new ScrollView(); _body.style.flexGrow = 1; rootVisualElement.Add(_body);
            if (!_view) Restore(); DrawTab();
            _gateRefresh?.Pause(); _gateRefresh = rootVisualElement.schedule.Execute(RefreshGate).Every(500);
        }
        /// <summary>Creates a wrapping selectable label for the Steam panel.</summary>
        /// <param name="value">The supplied text or configuration value to validate.</param>
        /// <returns>The configured label.</returns>
        private static Label Text(string value) { var label = new Label(value) { enableRichText = false }; label.style.whiteSpace = WhiteSpace.Normal; label.selection.isSelectable = true; label.style.flexShrink = 1; return label; }
        /// <summary>Collects local preparation evidence and validation for the retained draft.</summary>
        /// <returns>The current independent preparation and configuration results.</returns>
        private IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            yield return SteamPreparation.Findings();
            if (_view) yield return SteamAuthoringRules.Configuration(_view.configuration, _view, "Configuration");
            if (_distribution) yield return SteamAuthoringRules.Binding(_distribution, _distribution.ConfigurationIssue(), "Distribution");
        }
        /// <summary>Updates the written summary from current preparation and configuration findings.</summary>
        private void UpdateSummary() { if (_tabSummary != null && _validation != null) _tabSummary.text = "Preparation: " + _validation.Summary("Preparation").Text + " | Configuration: " + _validation.Summary("Configuration").Text + " | Distribution: " + _validation.Summary("Distribution").Text; }
        /// <summary>Creates a workflow section with shared validation and tracked ownership.</summary>
        /// <param name="title">The visible heading for this setup section.</param>
        /// <param name="id">The bounded identity proposed for the profile or output.</param>
        /// <returns>The attached collapsible authoring section.</returns>
        private ForgeAuthoringSection Section(string title, string id)
        {
            var section = new ForgeAuthoringSection(title, id, _validation, true, "steam_" + id); _sections.Add(section); _body.Add(section.Root); return section;
        }
        /// <summary>Rebuilds the selected workflow tab and disposes the prior sections.</summary>
        private void DrawTab()
        {
            if (_body == null) return; DisposeSections(); _body.Clear(); _body.scrollOffset = Vector2.zero;
            UpdateSummary();
            if (_tab == "Overview")
            {
                var section = Section("Current observations", "Overview");
                _overview = Text(BrickHost.Current?.TryGet<IForgePlatformStatus>(out var status) == true ? status.Snapshot.Availability + ": " + status.Snapshot.Reason : "No active platform provider. Local gameplay does not require a Steam session.");
                section.Controls.Add(_overview);
                section.Controls.Add(ForgeAuthoringPresentation.Callout("Evidence scope", "Local prerequisite readiness, native session, identity, client connection and overlay rendering are separate observations. A previous test cannot certify today's session.", FORGE_AUTHORING_SEVERITY.INFORMATION));
            }
            else if (_tab == "Configuration")
            {
                var section = Section("Launch defaults", "Configuration");
                section.Controls.Add(Text("Edit a draft, then Save configuration. Changes apply next Play or player launch. A development App ID and test launch context are needed only for explicit native testing."));
                section.Controls.Add(new IMGUIContainer(DrawInspector));
                _save = new Button(Save) { text = "Review and save configuration", name = "steam_save_configuration" }; section.Controls.Add(_save);
                _saveReason = Text(""); section.Controls.Add(_saveReason);
                section.Controls.Add(new Button(Reload) { text = "Reload saved configuration…" }); RefreshGate();
            }
            else if (_tab == "Validation")
            {
                var section = Section("Local prerequisite", "Preparation");
                section.Controls.Add(new Button(() => { _validation.Invalidate(); SteamPreparation.Inspect(out string detail); _message.text = detail; DrawTab(); }) { text = "Inspect local preparation", name = "steam_inspect_preparation" });
                var source = new TextField("Tested project Git source") { value = SteamCompatibility.Source, isReadOnly = true, multiline = true }; section.Controls.Add(source);
                section.Controls.Add(new Button(() => { var findings = SteamBuildValidation.CheckConfiguration(); _message.text = findings.Count == 0 ? "Selected Windows x64 Mono preparation checks passed. Native launch and overlay remain unverified." : string.Join("\n", findings); }) { text = "Inspect Windows preparation" });
            }
            else if (_tab == "Services")
            {
                var section = Section("Explicit game actions", "Services");
                section.Controls.Add(Text("Enable each optional service in Configuration only after a deliberate native launch context exists. Local development never resolves a native backend.\n\nAchievement Binding: connect a game UnityEvent to UnlockAndCommit. Acknowledged fires only after Steam confirms stats storage. API names must match your published Steamworks dashboard.\n\nStat Binding: SetInteger or SetNumber changes the Steam cache. Connect Commit to a meaningful game milestone; respect Steam rate limits.\n\nCloud Text Binding: SetText chooses game data. UploadNew preserves existing files. ReviewRemote reads a replacement review without applying gameplay; ReplaceReviewed rejects changed content or accounts. Download emits strictly decoded UTF-8 through an explicit authored event. No local save directories or God settings are discovered.\n\nCloud write acknowledgement covers Steam's local cache. Server sync, another device, offline conflicts and game restoration still require real account acceptance. Choose Remote Storage or Steam Auto-Cloud for each file scope; avoid overlapping both."));
                section.Controls.Add(new Button(() => Application.OpenURL("https://partner.steamgames.com/doc/features/cloud")) { text = "Open Valve cloud setup guide" });
            }
            else if (_tab == "Distribution")
            {
                var section = Section("SteamPipe preview draft", "Distribution");
                section.Controls.Add(ForgeAuthoringPresentation.Callout("Before a partner account", "Leave AppID and depot ID at zero. Create an unresolved preview template now, then add assigned IDs after onboarding. Real-ID drafts require a matching clean customer build receipt. Steam launch and release acceptance remain separate.", FORGE_AUTHORING_SEVERITY.INFORMATION));
                var selector = new UnityEditor.UIElements.ObjectField("Distribution profile") { objectType = typeof(SteamDistributionProfile), allowSceneObjects = false, value = _distribution, name = "steam_distribution_profile" };
                selector.RegisterValueChangedCallback(change => { _distribution = change.newValue as SteamDistributionProfile; _validation.Invalidate(); DrawTab(); }); section.Controls.Add(selector);
                section.Controls.Add(new Button(() => EditorApplication.ExecuteMenuItem("Assets/Create/Geurts Game Forge/Steam/Distribution Profile")) { text = "Create distribution profile in selected Project folder", name = "steam_create_distribution_profile" });
                if (_distribution)
                {
                    if (_distributionInspector) DestroyImmediate(_distributionInspector); _distributionInspector = UnityEditor.Editor.CreateEditor(_distribution);
                    section.Controls.Add(new IMGUIContainer(() => { using (var change = new EditorGUI.ChangeCheckScope()) { if (_distributionInspector) _distributionInspector.OnInspectorGUI(); if (change.changed) _validation.Invalidate(); } }));
                    section.Controls.Add(new Button(() => { var review = SteamDistribution.Review(_distribution); _message.text = review.Finding.Length > 0 ? review.Finding : (review.TemplateOnly ? "Unresolved preview template" : "Customer artifact review") + ": " + review.OutputDirectory + ". Nothing was created or uploaded."; }) { text = "Review current draft and artifacts", name = "steam_review_distribution" });
                    section.Controls.Add(new Button(() => { var outcome = SteamDistribution.Save(SteamDistribution.Review(_distribution)); _message.text = outcome.Detail; }) { text = "Review and create preview draft", name = "steam_create_distribution_draft" });
                }
                section.Controls.Add(Text("Drafts are created once under Builds/SteamPipeDrafts/<draft_id>. Existing files are preserved. Preview=1, no SetLive, no credentials and no uploader execution. Review the generated files before manually using Valve's SteamPipe tools."));
                section.Controls.Add(new Button(() => Application.OpenURL("https://partner.steamgames.com/doc/gettingstarted/onboarding")) { text = "Open Steamworks onboarding" });
            }
            else
            {
                var section = Section("Getting started and recovery", "Help");
                section.Controls.Add(Text("1. Install the tested Steamworks.NET Git source in the project through Package Manager. Its import hook may create steam_appid.txt (480) and STEAMWORKS_NET; neither activates Steam.\n\n2. Keep Local development for ordinary authoring and Play. No Steam client or App ID is needed. Inspect local preparation separately.\n\n3. Save deliberate native-test defaults only when a suitable Steam client, matching App ID and account context are available. Start a fresh Editor/player process after a native attempt. The adapter owns callbacks and shutdown only after successful initialization.\n\n4. Use God's bootstrap setup for retained SCN_BigBang and SCN_DevPlayground. This window never changes scenes, profiles, vendor files or another integration.\n\nDuplicate SDKs, legacy SteamManager, malformed defaults or incompatible profiles require explicit reconciliation. Preserve existing files and read the actionable findings. Closing this window retains its draft for this Editor session; save before exiting Unity.\n\nOptional overlay input suspension requires an authored SteamOverlayInput component and selected gameplay maps. UI input, pause and audio behavior remain game choices.\n\nAfter Steamworks onboarding, publish real achievement/stat API names, set cloud quotas and assign the Windows depot, launch options and private test branch. Customer restart is optional and player-only. Actual Steam launch, overlay, cloud conflicts, achievements, depot installation and clean-machine acceptance remain pending. Package Documentation~/SteamworksOnboarding.md, OptionalServices.md and Distribution.md describe the supported workflows."));
            }
        }
        /// <summary>Restores the retained session draft or loads saved settings through the owner.</summary>
        private void Restore()
        {
            try
            {
                string retained = SessionState.GetString(DraftKey, ""); SetView(retained.Length == 0 ? SteamPreparation.Load() : JsonUtility.FromJson<SteamConfiguration>(retained));
                _baseline = retained.Length == 0 ? JsonUtility.ToJson(_view.configuration) : SessionState.GetString(BaselineKey, "");
                if (retained.Length > 0) _message.text = "Restored this Editor session's unsaved draft. Review before saving.";
            }
            catch (Exception error) { _message.text = "Configuration could not be loaded; saved data and retained draft are preserved. " + error.Message; }
        }
        /// <summary>Creates the owned Inspector view for the supplied draft and withdraws the previous view.</summary>
        /// <param name="configuration">The reviewed Steam launch settings to present.</param>
        private void SetView(SteamConfiguration configuration)
        {
            if (configuration == null) throw new InvalidOperationException("The retained draft is malformed. Explicitly reload saved data to discard it.");
            var next = CreateInstance<SteamSettingsView>(); next.hideFlags = HideFlags.HideAndDontSave; next.configuration = configuration;
            var editor = UnityEditor.Editor.CreateEditor(next);
            if (_inspector) DestroyImmediate(_inspector); if (_view) DestroyImmediate(_view); _view = next; _inspector = editor;
        }
        /// <summary>Draws the current draft Inspector and records changes for future review.</summary>
        private void DrawInspector()
        {
            if (!_inspector) return; using (var changed = new EditorGUI.ChangeCheckScope()) { _inspector.OnInspectorGUI(); if (changed.changed) Changed(); }
        }
        /// <summary>Reviews and explicitly saves the retained draft through the shared preparation owner.</summary>
        private void Save()
        {
            if (!_view) return;
            var result = SteamPreparation.Save(SteamPreparation.Review(_view.configuration)); _message.text = result.Detail;
            if (result.Status == FORGE_OPERATION_STATUS.SUCCEEDED) _baseline = JsonUtility.ToJson(_view.configuration);
            Changed();
        }
        /// <summary>Confirms before discarding a changed draft and reloads the saved settings.</summary>
        private void Reload()
        {
            if (_view && JsonUtility.ToJson(_view.configuration) != _baseline && !EditorUtility.DisplayDialog("Reload Steam defaults?", "Discard this unsaved draft and read the saved defaults?", "Discard and reload", "Keep editing")) return;
            try { SetView(SteamPreparation.Load()); _baseline = JsonUtility.ToJson(_view.configuration); SessionState.EraseString(DraftKey); SessionState.EraseString(BaselineKey); Changed(); DrawTab(); }
            catch (Exception error) { _message.text = "Reload failed; the current draft is retained. " + error.Message; }
        }
        /// <summary>Persists the session draft and refreshes its validation after a user change.</summary>
        private void Changed() { Persist(); _validation?.Invalidate(); RefreshGate(); }
        /// <summary>Updates action admission and the explanation shown beside an unavailable save.</summary>
        private void RefreshGate() { UpdateSummary(); string reason = ForgeEditorOperations.UnavailableReason; _save?.SetEnabled(_view && reason == null); if (_saveReason != null) _saveReason.text = !_view ? "Load a readable configuration before saving." : reason ?? "Save reviews current ownership, guidance and configuration before persisting the draft."; }
        /// <summary>Retains the current draft and baseline in Editor session storage.</summary>
        private void Persist()
        {
            if (!_view) return; string json = JsonUtility.ToJson(_view.configuration);
            if (json == _baseline) { SessionState.EraseString(DraftKey); SessionState.EraseString(BaselineKey); }
            else { SessionState.SetString(DraftKey, json); SessionState.SetString(BaselineKey, _baseline ?? ""); }
        }
        /// <summary>Observes native Undo and Play Mode transitions while the window owns the draft.</summary>
        private void OnEnable() { Undo.undoRedoPerformed += Changed; EditorApplication.playModeStateChanged += PlayChanged; }
        /// <summary>Refreshes the current save admission after a Play Mode transition.</summary>
        /// <param name="state">The latest Unity Play Mode lifecycle state.</param>
        private void PlayChanged(PlayModeStateChange state) => RefreshGate();
        /// <summary>Disposes owned authoring sections when their tab or window is replaced.</summary>
        private void DisposeSections() { foreach (var section in _sections) section.Dispose(); _sections.Clear(); }
        /// <summary>Retains the draft and releases scheduled work, subscriptions and owned Inspector objects.</summary>
        private void OnDisable() { Persist(); _gateRefresh?.Pause(); _gateRefresh = null; Undo.undoRedoPerformed -= Changed; EditorApplication.playModeStateChanged -= PlayChanged; DisposeSections(); _validation?.Dispose(); _validation = null; if (_inspector) DestroyImmediate(_inspector); if (_view) DestroyImmediate(_view); if (_distributionInspector) DestroyImmediate(_distributionInspector); }
    }
}
