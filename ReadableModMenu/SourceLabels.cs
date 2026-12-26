using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ReadableModMenu
{
    internal sealed class SourceLabels : IDisposable
    {
        private readonly List<SourceTextBinding> labels = new List<SourceTextBinding>();
        private readonly List<PerkSourceBinding> perks = new List<PerkSourceBinding>();
        internal void Bind(TextMeshProUGUI text, string source)
        {
            if (text == null) return;
            var binding = text.GetComponent<SourceTextBinding>();
            if (binding == null) { binding = text.gameObject.AddComponent<SourceTextBinding>(); labels.Add(binding); }
            binding.Bind(text, source);
        }
        internal void Bind(NewGamePerkTooltip tooltip, StartingPerk perk, StartingPerk locked)
        {
            var binding = tooltip.GetComponent<PerkSourceBinding>();
            if (binding == null) { binding = tooltip.gameObject.AddComponent<PerkSourceBinding>(); perks.Add(binding); }
            binding.Bind(tooltip, perk, locked);
        }
        internal void Tick()
        {
            labels.RemoveAll(value => value == null);
            perks.RemoveAll(value => value == null);
            foreach (var label in labels) if (label.gameObject.activeInHierarchy) label.Refresh();
            foreach (var perk in perks) if (perk.gameObject.activeInHierarchy) perk.Refresh();
        }
        public void Dispose()
        {
            foreach (var label in labels) if (label != null) { label.Restore(); UnityEngine.Object.Destroy(label); }
            foreach (var perk in perks) if (perk != null) { perk.Restore(); UnityEngine.Object.Destroy(perk); }
            labels.Clear(); perks.Clear();
        }
        internal static string PerkSource(StartingPerk perk) => perk == null ? null : (string.IsNullOrWhiteSpace(perk.id) ? perk.source : StartingPerkList.GetModPerk(perk.id)?.source ?? perk.source);
        internal static void ItemTooltip(RichTextBuilder builder, GameItem item)
        {
            var runtime = MenuRuntime.Current;
            if (runtime == null || !runtime.SourcesEnabled || !EmporiumOption.ShowModSourceInTooltip || builder == null || item == null) return;
            string source = item.IsTag("MOD_ID_TAG") ? item.GetTagReadonly("MOD_ID_TAG").GetString() : null;
            string fallback = item.IsTag("MOD_NAME_TAG") ? item.GetTagReadonly("MOD_NAME_TAG").GetString() : null;
            if (string.IsNullOrWhiteSpace(source))
                source = ModSourceHelper.FindModByDelegate(DirectoryMaster.GetFactory<GameItem>(item.identifier))?.Manifest?.ID;
            string text = runtime.SourceLabel(source, fallback);
            if (text != null) builder.AddLine(text, italic: true);
        }
    }

    public sealed class SourceTextBinding : MonoBehaviour
    {
        private TextMeshProUGUI label;
        private string source;
        private readonly SourceTextState state = new SourceTextState();
        private bool originalRich;
        internal void Bind(TextMeshProUGUI target, string modId)
        {
            if (label == null) { label = target; originalRich = label.richText; }
            source = modId;
            Refresh();
        }
        internal void Refresh()
        {
            if (label == null) return;
            string suffix = MenuRuntime.Current?.SourceLabel(source);
            label.richText = suffix == null ? originalRich : true;
            label.text = state.Update(label.text, suffix);
            if (suffix != null) MenuRuntime.Current?.SourceFont(label.gameObject);
        }
        internal void Restore() { if (label != null) { label.text = state.Restore(label.text); label.richText = originalRich; } }
    }

    public sealed class PerkSourceBinding : MonoBehaviour
    {
        private NewGamePerkTooltip tooltip;
        private StartingPerk perk, locked;
        private int stamp;
        internal void Bind(NewGamePerkTooltip target, StartingPerk value, StartingPerk lockValue)
        { tooltip = target; perk = value; locked = lockValue; stamp = MenuRuntime.Current?.SourceStamp ?? 0; }
        internal void Refresh()
        {
            var runtime = MenuRuntime.Current;
            if (runtime == null || tooltip == null || !tooltip.IsShown) return;
            runtime.TouchSource(SourceLabels.PerkSource(perk));
            if (stamp == runtime.SourceStamp) return;
            tooltip.Show(perk, locked);
            runtime.SourceFont(tooltip.gameObject);
        }
        internal void Restore() { if (tooltip != null && tooltip.IsShown) tooltip.Show(perk, locked); }
    }

    [HarmonyPatch(typeof(ModSourceHelper), "CreateTooltip")]
    internal static class NativeSourceLinePatch
    {
        private static bool Prefix() => MenuRuntime.Current?.SourcesEnabled != true;
    }

    [HarmonyPatch(typeof(NewGameSpecializationUI), "ShowScenario")]
    internal static class ScenarioSourcePatch
    {
        private static void Postfix()
        {
            var frame = CustomUIManager.Instance?.GetWindow(NewGameSpecializationUI.WINDOW_ID)?.root?.GetComponent<NewGameSpecializationFrame>();
            var scenario = NewGameSpecializationUI.Selected;
            MenuRuntime.Current?.BindSource(frame?.description, scenario?.startType == NewGameData.StartType.MODDED ? scenario.source : null);
        }
    }

    [HarmonyPatch(typeof(NewGameDifficultyUI), "BuildPlate")]
    internal static class DifficultySourcePatch
    {
        private static void Postfix(Difficulty difficulty)
        {
            if (difficulty == null) return;
            var frame = CustomUIManager.Instance?.GetWindow(NewGameDifficultyUI.WINDOW_ID)?.root?.GetComponent<NewGameDifficultyFrame>();
            if (frame?.platesHost == null) return;
            var plate = frame.platesHost.Find("plate_" + difficulty.id);
            MenuRuntime.Current?.BindSource(plate?.Find("subtitle")?.GetComponent<TextMeshProUGUI>(), difficulty.source);
        }
    }

    [HarmonyPatch(typeof(WildNetworkUI), "ShowInfo")]
    internal static class NetworkSourcePatch
    {
        private static void Postfix(string id)
        {
            var frame = CustomUIManager.Instance?.GetWindow(WildNetworkUI.WINDOW_ID)?.root?.GetComponent<WildNetworkFrame>();
            string source = null;
            if (id != null && PlayerStore.Instance?.networkUpgrade != null && PlayerStore.Instance.networkUpgrade.TryGetValue(id, out var upgrade)) source = upgrade?.source;
            MenuRuntime.Current?.BindSource(frame?.infoDescription, source);
        }
    }

    // Restrict the extra description line to the native perk-tooltip render call.
    [HarmonyPatch(typeof(NewGamePerkTooltip), "Show", new[] { typeof(StartingPerk), typeof(StartingPerk) })]
    internal static class PerkSourceScopePatch
    {
        [ThreadStatic] internal static StartingPerk Rendering;
        private static void Prefix(StartingPerk perk, out StartingPerk __state) { __state = Rendering; Rendering = perk; }
        private static void Postfix(NewGamePerkTooltip __instance, StartingPerk perk, StartingPerk lockedBy)
        {
            MenuRuntime.Current?.BindPerkSource(__instance, perk, lockedBy);
            MenuRuntime.Current?.SourceFont(__instance.gameObject);
        }
        private static Exception Finalizer(Exception __exception, StartingPerk __state) { Rendering = __state; return __exception; }
    }

    [HarmonyPatch(typeof(StartingPerk), "GetLocalizedDescription")]
    internal static class PerkSourceDescriptionPatch
    {
        private static void Postfix(StartingPerk __instance, ref string __result)
        {
            if (!ReferenceEquals(PerkSourceScopePatch.Rendering, __instance)) return;
            string label = MenuRuntime.Current?.SourceLabel(SourceLabels.PerkSource(__instance));
            if (label != null) __result = (__result ?? "").TrimEnd() + "\n" + label;
        }
    }
}
