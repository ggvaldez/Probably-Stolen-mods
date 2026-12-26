using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ReadableModMenu
{
    public sealed class ModEntry : IMod
    {
        private GameObject host;
        internal static ConfigEntry<bool> Translate;
        internal static ConfigEntry<bool> SourceNames;
        public void Init(ModManifest manifest)
        {
            MenuRuntime.Log = new ModLog(manifest);
            SourceNames = ModConfig.For("readable_mod_menu").Define("SourceLabels", true, "Source labels",
                () => "Show mod source labels", () => "Show mod origins on items, starting scenarios, perks, difficulties and network upgrades. Uses the same language and translation settings as the menu. Item labels also respect the game's Show Mod Source in Tooltip option.");
            Translate = ModConfig.For("readable_mod_menu").Define("Translate", false, "Translation",
                () => "Translate to game language (Google)",
                () => "Send public mod names and descriptions to Google's online translator. Uncheck to show author-provided text. Bilingual names use the game language when identifiable. Amber text is auto-translated. No API key is required. Results are cached locally.");
        }
        public void OnEnable()
        {
            host = new GameObject("ReadableModMenu");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<MenuRuntime>();
        }
        public void OnDisable()
        {
            if (MenuRuntime.Current != null) MenuRuntime.Current.Cleanup();
            if (host != null) UnityEngine.Object.Destroy(host);
        }
    }

    public sealed class MenuRuntime : MonoBehaviour
    {
        internal static MenuRuntime Current;
        internal static ModLog Log;
        private readonly SteamTitles steam = new SteamTitles();
        private readonly GoogleTranslations translations = new GoogleTranslations();
        private readonly DetailLayout detailLayout = new DetailLayout();
        private readonly SourceLabels sourceLabels = new SourceLabels();
        private readonly HashSet<PreviewScale> previews = new HashSet<PreviewScale>();
        internal void TrackPreview(PreviewScale preview) => previews.Add(preview);
        private readonly HashSet<TextMeshProUGUI> fontLabels = new HashSet<TextMeshProUGUI>();
        private float sourceUseUntil;
        internal bool SourcesEnabled => !cleaned && ModEntry.SourceNames != null && ModEntry.SourceNames.Value;
        internal int SourceStamp => unchecked(translations.Revision * 397 ^ steam.Revision ^ (SourcesEnabled ? 1 : 0));
        private GameObject translationControls;
        private CustomUIElement translationToggle;
        private CustomUIElement translationStatus;
        private int translationRevision = -1;
        private bool TranslationEnabled => ModEntry.Translate != null && ModEntry.Translate.Value;
        private readonly Dictionary<TMP_FontAsset, TMP_FontAsset> fonts = new Dictionary<TMP_FontAsset, TMP_FontAsset>();
        private readonly Dictionary<TMP_FontAsset, TMP_FontAsset> originals = new Dictionary<TMP_FontAsset, TMP_FontAsset>();
        private TMP_FontAsset chinese;
        private float nextTick;
        private bool cleaned;
        private LoadedMod selected;
        private CustomUIWindow details;
        private ModUIManager manager;
        private TMP_InputField searchInput;
        private string filter = "";
        private int revision = -1;

        private void Awake()
        {
            Current = this;
            ModHook.OnCreateTooltipLate += SourceLabels.ItemTooltip;
            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
            if (ModEntry.Translate != null) ModEntry.Translate.OnChanged += PreferenceChanged;
        }

        private static string TargetLanguage()
        {
            var locale = ModHelper.GetCurrentLocale();
            return GoogleProtocol.Language(locale == null ? "en" : locale.Identifier.Code);
        }

        private void LocaleChanged(Locale locale)
        {
            if (cleaned) return;
            translations.SetContext(TranslationEnabled, GoogleProtocol.Language(locale == null ? "en" : locale.Identifier.Code));
            nextTick = 0f;
            sourceLabels.Tick();
            // Also replace hidden details before reopening the panel can expose them.
            if (manager != null && manager.panel != null) Refresh(manager);
        }

        private void PreferenceChanged(bool value)
        {
            translations.SetContext(value, TargetLanguage());
            nextTick = 0f;
            if (manager != null && manager.panel != null && manager.panel.activeInHierarchy)
            {
                Refresh(manager);
            }
        }

        private void EnsureTranslationControls(ModUIManager ui)
        {
            if (translationControls != null || ui.content == null || CustomUIManager.Instance == null) return;
            translationControls = new GameObject("ReadableModMenuTranslation", typeof(RectTransform), typeof(LayoutElement));
            // Place the control after search in the column shared by the two lists.
            Transform parent = ui.content.transform;
            if (ui.activeModLayoutObject != null && ui.inactiveModLayoutObject != null)
                for (var ancestor = ui.activeModLayoutObject.transform.parent; ancestor != null && ancestor != ui.content.transform; ancestor = ancestor.parent)
                    if (ui.inactiveModLayoutObject.transform.IsChildOf(ancestor))
                    {
                        if (ancestor.parent != null && ancestor.parent.IsChildOf(ui.content.transform)) parent = ancestor.parent;
                        break;
                    }
            translationControls.transform.SetParent(parent, false);
            translationControls.transform.SetAsLastSibling();
            var layout = translationControls.GetComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 28f;
            layout.flexibleHeight = 0f;
            var builder = CustomUIManager.Instance.BuildInto((RectTransform)translationControls.transform, true, "readable_mod_menu.translation");
            builder.BeginRow(10f, TextAnchor.MiddleLeft);
            var row = builder.CurrentContainer.GetComponent<HorizontalLayoutGroup>();
            row.childScaleWidth = row.childScaleHeight = true;
            builder.AddToggle("Translate (Google)", TranslationEnabled,
                value => ModEntry.Translate.Set(value), "translation_toggle");
            translationToggle = builder.Last;
            translationToggle.SetFixedWidth(300f);
            var toggleLayout = translationToggle.root.GetComponent<LayoutElement>();
            toggleLayout.minHeight = toggleLayout.preferredHeight = 32f;
            toggleLayout.flexibleHeight = 0f;
            translationToggle.root.transform.localScale = Vector3.one * 0.75f;
            if (translationToggle.text != null)
            {
                translationToggle.text.fontSize = 18f;
                translationToggle.text.enableAutoSizing = false;
            }
            builder.WithTooltip("Checked: Google translation. Unchecked: author-provided text. Amber text was auto-translated. Bilingual names use the game language when identifiable. Public text is sent to Google only while enabled.");
            builder.AddLabel("", "translation_status");
            translationStatus = builder.Last;
            translationStatus.SetFixedWidth(510f);
            builder.WithTooltip("Amber text was changed by Google translation. Author-provided language variants keep the normal color.");
            if (translationStatus.text != null)
            {
                translationStatus.text.richText = true;
                translationStatus.text.fontSize = 14f;
                translationStatus.text.enableAutoSizing = false;
                translationStatus.text.enableWordWrapping = false;
                translationStatus.text.overflowMode = TextOverflowModes.Ellipsis;
            }
            builder.End();
        }
        internal void TouchSource(string source)
        {
            if (SourcesEnabled && !string.IsNullOrWhiteSpace(source) && source != "vanilla") sourceUseUntil = Time.realtimeSinceStartup + 0.8f;
        }
        internal string SourceLabel(string source, string fallback = null)
        {
            if (!SourcesEnabled || string.IsNullOrWhiteSpace(source) || source == "vanilla") return null;
            TouchSource(source);
            translations.SetContext(TranslationEnabled, TargetLanguage());
            var mod = ModLoader.Mods.Find(value => value.Manifest?.ID == source);
            var manifest = translations.Name(mod?.Manifest?.Name ?? fallback ?? source, true);
            string title = mod == null ? null : steam.Get(SteamTitles.Id(mod));
            return HighlightText.Source(manifest, translations.Name(title, true));
        }
        internal void BindSource(TextMeshProUGUI text, string source) => sourceLabels.Bind(text, source);
        internal void BindPerkSource(NewGamePerkTooltip tooltip, StartingPerk perk, StartingPerk locked) => sourceLabels.Bind(tooltip, perk, locked);
        internal void SourceFont(GameObject root) { if (!cleaned && root != null) ApplyFonts(root); }

        private void LateUpdate()
        {
            if (cleaned || Time.realtimeSinceStartup < nextTick) return;
            nextTick = Time.realtimeSinceStartup + 0.5f;
            try
            {
                translations.SetContext(TranslationEnabled, TargetLanguage());
                sourceLabels.Tick();
                fontLabels.RemoveWhere(label => label == null);
                var ui = ModUIManager.Instance;
                bool menuOpen = ui != null && ui.panel != null && ui.panel.activeInHierarchy;
                if (!menuOpen && Time.realtimeSinceStartup > sourceUseUntil) { translations.Pause(); return; }
                steam.Tick(ModLoader.Mods);
                var tooltipRoot = OverlayHandler.current?.GetTooltipWindow()?.handler?.gameObject;
                if (SourcesEnabled && tooltipRoot != null && tooltipRoot.activeInHierarchy) SourceFont(tooltipRoot);
                if (menuOpen) Refresh(ui);
                translations.Tick();
                sourceLabels.Tick();
                if (menuOpen)
                {
                    translationStatus?.SetText(TranslationEnabled ? translations.Status + " | " + HighlightText.Render("highlighted are auto-translated", true) : "");
                    if (revision != steam.Revision || translationRevision != translations.Revision)
                    {
                        revision = steam.Revision;
                        translationRevision = translations.Revision;
                        if (selected != null) ShowDetails(ui, selected, details);
                    }
                }
            }
            catch (Exception error) { Log?.Warning("Could not refresh mod names: " + error.Message); }
        }

        internal void NotifyListChanged() { nextTick = 0f; }

        private void EnsureSearchListener(ModUIManager ui)
        {
            var input = details?.Get("search")?.root?.GetComponentInChildren<TMP_InputField>(true) ?? ui?.panel?.GetComponentInChildren<TMP_InputField>(true);
            if (input == searchInput) return;
            if (searchInput != null) searchInput.onValueChanged.RemoveListener(OnSearchChanged);
            searchInput = input;
            if (searchInput != null) searchInput.onValueChanged.AddListener(OnSearchChanged);
        }

        private void OnSearchChanged(string query)
        {
            if (cleaned) return;
            filter = query ?? "";
            if (manager != null && manager.panel != null && manager.panel.activeInHierarchy) Refresh(manager);
        }

        internal void Refresh(ModUIManager ui)
        {
            if (manager != ui) { selected = null; details = null; revision = -1; }
            manager = ui;
            EnsureSearchListener(ui);
            if (searchInput != null) filter = searchInput.text ?? "";
            translations.SetContext(TranslationEnabled, TargetLanguage());
            EnsureTranslationControls(ui);
            translationToggle?.SetBool(TranslationEnabled);
            translationStatus?.SetText(TranslationEnabled ? translations.Status + " | " + HighlightText.Render("highlighted are auto-translated", true) : "");
            ApplyFonts(ui.panel);
            if (ui.activeModLayoutObject != null) Rows(ui.activeModLayoutObject);
            if (ui.inactiveModLayoutObject != null) Rows(ui.inactiveModLayoutObject);
            if (selected != null) ShowDetails(ui, selected, details);
        }

        private void Rows(GameObject container)
        {
            foreach (var element in container.GetComponentsInChildren<ModElement>(true))
            {
                var mod = ModLoader.Mods.Find(m => m.Manifest.ID == element.ModID);
                if (mod == null || element.modNameTMP == null) continue;
                string title = steam.Get(SteamTitles.Id(mod));
                string text = HighlightText.Names(translations.Name(mod.Manifest.Name), translations.Name(title), SteamTitles.Id(mod) != 0, steam.State(SteamTitles.Id(mod)));
                var label = element.modNameTMP;
                var row = element.GetComponent<LayoutElement>();
                var state = element.GetComponent<RowRestore>();
                if (state == null)
                {
                    state = element.gameObject.AddComponent<RowRestore>();
                    state.Capture(label, row);
                }
                bool changed = label.text != text;
                label.richText = true;
                label.text = text;
                label.fontSize = 16f;
                label.enableAutoSizing = false;
                label.enableWordWrapping = true;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                float width = label.rectTransform.rect.width;
                if (width < 100f) width = 300f;
                float minimumHeight = text.IndexOf('\n') >= 0 ? 64f : 34f;
                float height = Mathf.Clamp(label.GetPreferredValues(text, width, 0f).y + 14f, minimumHeight, 150f);
                if (row != null && !Mathf.Approximately(row.preferredHeight, height))
                {
                    row.minHeight = row.preferredHeight = height;
                    changed = true;
                }
                bool visible = MatchesNames(mod, title, element.ModID);
                if (element.gameObject.activeSelf != visible) { element.gameObject.SetActive(visible); changed = true; }
                if (changed) LayoutRebuilder.MarkLayoutForRebuild((RectTransform)container.transform);
            }
        }

        internal void SetFilter(string query) { filter = query ?? ""; }

        internal bool Matches(ModElement element, string query)
        {
            filter = query ?? "";
            var mod = ModLoader.Mods.Find(m => m.Manifest.ID == element.ModID);
            return mod != null && MatchesNames(mod, steam.Get(SteamTitles.Id(mod)), element.ModID);
        }

        private bool MatchesNames(LoadedMod mod, string title, string id) =>
            Names.Matches(filter, mod.Manifest.Name, title, id) ||
            Names.Matches(filter, translations.Cached(mod.Manifest.Name), translations.Cached(title), id) ||
            Names.Matches(filter,
                translations.Cached(BilingualName.Select(mod.Manifest.Name, translations.Language).Text),
                translations.Cached(BilingualName.Select(title, translations.Language).Text), id);

        internal void ShowDetails(ModUIManager ui, LoadedMod mod, CustomUIWindow handle)
        {
            selected = mod;
            details = handle;
            EnsureSearchListener(ui);
            if (mod == null || handle == null) return;
            detailLayout.Apply(handle);
            PreviewScale.ApplyToWindow(handle);
            translations.SetContext(TranslationEnabled, TargetLanguage());
            var heading = handle.Get("detail_name");
            if (heading?.text != null)
            {
                var restore = heading.text.GetComponent<RowRestore>();
                if (restore == null)
                {
                    restore = heading.text.gameObject.AddComponent<RowRestore>();
                    restore.Capture(heading.text, null);
                }
                heading.text.richText = true;
                heading.text.text = HighlightText.Names(translations.Name(mod.Manifest.Name, true), translations.Name(steam.Get(SteamTitles.Id(mod)), true), SteamTitles.Id(mod) != 0, steam.State(SteamTitles.Id(mod)));
                heading.text.enableWordWrapping = true;
                heading.text.fontSize = 20f;
            }
            var description = handle.Get("detail_description");
            if (description?.text != null)
            {
                var restore = description.text.GetComponent<RowRestore>();
                if (restore == null)
                {
                    restore = description.text.gameObject.AddComponent<RowRestore>();
                    restore.Capture(description.text, null);
                }
                description.text.richText = true;
                string original = GoogleProtocol.PlainDescription(mod.Manifest.Description);
                string displayed = TranslationEnabled ? translations.Display(original, true) : null;
                description.text.text = TranslationEnabled
                    ? HighlightText.Render(displayed, HighlightText.Changed(original, displayed))
                    : mod.Manifest.Description;
            }
            ApplyFonts(ui.panel);
        }

        private void ApplyFonts(GameObject panel)
        {
            var loader = FontLoader.Instance;
            if (loader == null || loader.simplifiedChineseFont == null) return;
            chinese = loader.simplifiedChineseFont;
            foreach (var label in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                var source = label.font;
                if (source == null || source == chinese || originals.ContainsKey(source)) continue;
                if (!fonts.TryGetValue(source, out var clone))
                {
                    clone = UnityEngine.Object.Instantiate(source);
                    clone.name = source.name + " Readable Mod Menu";
                    var fallback = new List<TMP_FontAsset>();
                    if (source.fallbackFontAssetTable != null) fallback.AddRange(source.fallbackFontAssetTable);
                    if (!fallback.Contains(chinese)) fallback.Add(chinese);
                    clone.fallbackFontAssetTable = fallback;
                    fonts[source] = clone;
                    originals[clone] = source;
                }
                label.font = clone;
                fontLabels.Add(label);
            }
        }

        internal void Cleanup()
        {
            if (cleaned) return;
            cleaned = true;
            steam.Dispose();
            translations.Dispose();
            detailLayout.Dispose();
            foreach (var preview in previews) if (preview != null) preview.Restore();
            previews.Clear();
            ModHook.OnCreateTooltipLate -= SourceLabels.ItemTooltip;
            sourceLabels.Dispose();
            foreach (var label in fontLabels)
                if (label != null && label.font != null && originals.TryGetValue(label.font, out var originalFont)) label.font = originalFont;
            fontLabels.Clear();
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            if (ModEntry.Translate != null) ModEntry.Translate.OnChanged -= PreferenceChanged;
            if (searchInput != null) { searchInput.onValueChanged.RemoveListener(OnSearchChanged); searchInput = null; }
            if (translationControls != null) UnityEngine.Object.Destroy(translationControls);
            if (manager != null && manager.panel != null)
            {
                foreach (var label in manager.panel.GetComponentsInChildren<TextMeshProUGUI>(true))
                    if (label.font != null && originals.TryGetValue(label.font, out var original)) label.font = original;
                foreach (var row in manager.panel.GetComponentsInChildren<RowRestore>(true)) row.Restore();
                if (selected != null && details?.Get("detail_name")?.text != null)
                {
                    var heading = details.Get("detail_name").text;
                    heading.richText = true;
                    heading.text = selected.Manifest.Name;
                }
                if (selected != null && details?.Get("detail_description")?.text != null)
                {
                    var description = details.Get("detail_description").text;
                    description.richText = true;
                    description.text = selected.Manifest.Description;
                }
            }
            foreach (var font in originals.Keys) UnityEngine.Object.Destroy(font);
            originals.Clear(); fonts.Clear();
            if (Current == this) Current = null;
        }
        private void OnDestroy() { Cleanup(); }
    }

    public sealed class RowRestore : MonoBehaviour
    {
        private TextMeshProUGUI label;
        private LayoutElement row;
        private string text;
        private float size, minHeight, height;
        private bool rich, wrap, auto;
        private TextAlignmentOptions alignment;
        private TextOverflowModes overflow;
        internal void Capture(TextMeshProUGUI label, LayoutElement row)
        {
            this.label = label; this.row = row; text = label.text; size = label.fontSize;
            rich = label.richText; wrap = label.enableWordWrapping; auto = label.enableAutoSizing;
            alignment = label.alignment; overflow = label.overflowMode;
            if (row != null) { minHeight = row.minHeight; height = row.preferredHeight; }
        }
        internal void Restore()
        {
            if (label != null)
            {
                label.text = text; label.fontSize = size; label.richText = rich; label.enableWordWrapping = wrap;
                label.enableAutoSizing = auto; label.alignment = alignment; label.overflowMode = overflow;
            }
            if (row != null) { row.minHeight = minHeight; row.preferredHeight = height; }
            UnityEngine.Object.Destroy(this);
        }
    }

    [HarmonyPatch(typeof(ModElement), "Init")]
    internal static class ElementInitPatch
    {
        private static void Postfix()
        {
            MenuRuntime.Current?.NotifyListChanged();
        }
    }

    [HarmonyPatch(typeof(ModUIManager), "ShowMod")]
    internal static class DetailPatch
    {
        private static void Postfix(ModUIManager __instance, LoadedMod mod, CustomUIWindow ___handle)
        {
            MenuRuntime.Current?.ShowDetails(__instance, mod, ___handle);
        }
    }
}
