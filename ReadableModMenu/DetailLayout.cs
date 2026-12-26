using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ReadableModMenu
{
    internal sealed class DetailLayout : IDisposable
    {
        private HorizontalLayoutGroup header;
        private TextAnchor originalAlignment;
        private GameObject metadata;
        private readonly List<MovedElement> moved = new List<MovedElement>();
        private readonly List<WidthState> widths = new List<WidthState>();
        private readonly List<TextState> texts = new List<TextState>();

        internal void Apply(CustomUIWindow window)
        {
            var author = window?.Get("detail_author");
            var version = window?.Get("detail_version");
            if (author?.root == null || version?.root == null) return;
            Transform column = author.root.transform.parent;
            if (column == null || version.root.transform.parent != column || column.parent == null) return;
            var row = column.parent.GetComponent<HorizontalLayoutGroup>();
            if (row == null || row.transform.parent == null || !(row.transform.parent is RectTransform)) return;
            if (header == row && metadata != null) return;
            Dispose();
            header = row;
            originalAlignment = row.childAlignment;
            row.childAlignment = TextAnchor.UpperLeft;

            // Keep native buttons and their bindings beside the first two fields.
            SetWidth(column.gameObject, 0f, 0f, 1f);
            ExpandLabel(author.root);
            ExpandLabel(version.root);
            foreach (Transform child in row.transform)
            {
                if (child == column) continue;
                var space = child.GetComponent<LayoutElement>();
                if (space != null && space.flexibleWidth > 0f && child.GetComponentInChildren<Selectable>(true) == null)
                    SetWidth(child.gameObject, 0f, 0f, 0f);
            }

            metadata = new GameObject("ModMenuFullWidthMetadata", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            metadata.transform.SetParent(row.transform.parent, false);
            metadata.transform.SetSiblingIndex(row.transform.GetSiblingIndex() + 1);
            var group = metadata.GetComponent<VerticalLayoutGroup>();
            group.spacing = 2f;
            group.childAlignment = TextAnchor.UpperLeft;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            var layout = metadata.GetComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = 0f;
            layout.flexibleWidth = 1f;

            var remaining = new List<Transform>();
            foreach (Transform child in column)
                if (child != author.root.transform && child != version.root.transform) remaining.Add(child);
            // Capture all original indices before removing any siblings.
            foreach (var child in remaining) moved.Add(new MovedElement(child));
            foreach (var child in remaining)
            {
                child.SetParent(metadata.transform, false);
                ExpandLabel(child.gameObject);
            }
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)row.transform.parent);
        }

        private void ExpandLabel(GameObject root)
        {
            var label = root.GetComponentInChildren<TextMeshProUGUI>(true);
            // Native buttons retain their original width and behavior.
            if (label == null || root.GetComponentInChildren<Selectable>(true) != null) return;
            SetWidth(root, 0f, 0f, 1f);
            texts.Add(new TextState(label));
            label.enableWordWrapping = true;
            label.overflowMode = TextOverflowModes.Overflow;
        }

        private void SetWidth(GameObject root, float minimum, float preferred, float flexible)
        {
            var layout = root.GetComponent<LayoutElement>();
            bool added = layout == null;
            if (added) layout = root.AddComponent<LayoutElement>();
            widths.Add(new WidthState(layout, added));
            layout.minWidth = minimum;
            layout.preferredWidth = preferred;
            layout.flexibleWidth = flexible;
        }

        public void Dispose()
        {
            foreach (var child in moved) child.Restore();
            foreach (var width in widths) width.Restore();
            foreach (var text in texts) text.Restore();
            if (header != null) header.childAlignment = originalAlignment;
            if (metadata != null) UnityEngine.Object.Destroy(metadata);
            moved.Clear(); widths.Clear(); texts.Clear();
            header = null; metadata = null;
        }

        private sealed class MovedElement
        {
            private readonly Transform target, parent;
            private readonly int index;
            internal MovedElement(Transform target) { this.target = target; parent = target.parent; index = target.GetSiblingIndex(); }
            internal void Restore()
            {
                if (target == null || parent == null) return;
                target.SetParent(parent, false);
                target.SetSiblingIndex(index);
            }
        }
        private sealed class WidthState
        {
            private readonly LayoutElement layout;
            private readonly bool added;
            private readonly float minimum, preferred, flexible;
            internal WidthState(LayoutElement layout, bool added)
            { this.layout = layout; this.added = added; minimum = layout.minWidth; preferred = layout.preferredWidth; flexible = layout.flexibleWidth; }
            internal void Restore()
            {
                if (layout == null) return;
                layout.minWidth = minimum; layout.preferredWidth = preferred; layout.flexibleWidth = flexible;
                if (added) UnityEngine.Object.Destroy(layout);
            }
        }
        private sealed class TextState
        {
            private readonly TextMeshProUGUI label;
            private readonly bool wrap;
            private readonly TextOverflowModes overflow;
            internal TextState(TextMeshProUGUI label) { this.label = label; wrap = label.enableWordWrapping; overflow = label.overflowMode; }
            internal void Restore() { if (label != null) { label.enableWordWrapping = wrap; label.overflowMode = overflow; } }
        }
    }
}
