using UnityEngine;
using UnityEngine.UI;

namespace ReadableModMenu
{
    public sealed class PreviewScale : MonoBehaviour
    {
        private LayoutElement panel, image;
        private float panelMinimum, panelPreferred, imagePreferred;
        private float scaledImagePreferred = -1f;
        internal void Apply(LayoutElement panelLayout, LayoutElement imageLayout)
        {
            if (panel == panelLayout && image == imageLayout && Mathf.Approximately(imageLayout.preferredHeight, scaledImagePreferred))
                return;
            panel = panelLayout; image = imageLayout;
            panelMinimum = panel.minHeight;
            panelPreferred = panel.preferredHeight;
            imagePreferred = image.preferredHeight;
            float reduction = imagePreferred * 0.3f;
            scaledImagePreferred = imagePreferred * 0.7f;
            image.preferredHeight = scaledImagePreferred;
            panel.minHeight = Mathf.Max(0f, panelMinimum - reduction);
            panel.preferredHeight = Mathf.Max(0f, panelPreferred - reduction);
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)panel.transform);
        }
        internal void Restore()
        {
            if (panel != null) { panel.minHeight = panelMinimum; panel.preferredHeight = panelPreferred; }
            if (image != null) image.preferredHeight = imagePreferred;
            scaledImagePreferred = -1f;
            Object.Destroy(this);
        }
        internal static void ApplyToWindow(CustomUIWindow handle)
        {
            if (MenuRuntime.Current == null || handle == null) return;
            var panel = handle.Get("preview_panel");
            var image = handle.Get("preview");
            if (panel?.root == null || image?.root == null || !panel.root.activeSelf) return;
            var panelLayout = panel.root.GetComponent<LayoutElement>();
            var imageLayout = image.root.GetComponent<LayoutElement>();
            if (panelLayout == null || imageLayout == null || imageLayout.preferredHeight <= 0f) return;
            var state = panel.root.GetComponent<PreviewScale>() ?? panel.root.AddComponent<PreviewScale>();
            state.Apply(panelLayout, imageLayout);
            MenuRuntime.Current.TrackPreview(state);
        }
    }
}
