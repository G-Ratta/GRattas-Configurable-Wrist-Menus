using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gratta.WristMenus
{
    /// <summary>The rounded world-space card both wrist and overhead panels draw on: accent bar, title,
    /// divider and body text. Callers own its position, rotation and scale.</summary>
    internal sealed class PanelCard
    {
        internal const float BaseWidth = 420f, Scale = 0.0004f;
        const float PadLeft = 28f, PadRight = 22f, PadTop = 16f, PadBottom = 18f;
        const float TitleSize = 29f, BodySize = 27f;
        const float TitleGap = 6f, DividerThickness = 1.5f, DividerGap = 11f, BodySpacing = 4f;

        static readonly Color CardColor = new Color(0.055f, 0.068f, 0.098f, 1f);
        static readonly Color BodyColor = new Color(0.95f, 0.965f, 0.985f, 1f);
        static TMP_FontAsset fontAsset;

        RectTransform root;
        Image shadow, border, back, accent, divider;
        TextMeshProUGUI titleLabel, bodyLabel;

        internal RectTransform Root { get { return root; } }
        internal bool Built { get { return root != null; } }
        internal float LayoutWidth { get { return root == null ? 0f : root.sizeDelta.x; } }
        internal float LayoutHeight { get { return root == null ? 0f : root.sizeDelta.y; } }
        internal float BackgroundAlpha { get { return back == null ? 0f : back.color.a; } }
        internal Color TitleColor { get { return titleLabel == null ? Color.white : titleLabel.color; } }
        internal string RenderedBody { get { return bodyLabel == null ? "" : bodyLabel.text; } }

        internal void Build(string name)
        {
            var canvas = new GameObject(name, typeof(Canvas));
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 100;
            root = (RectTransform)canvas.transform;
            root.sizeDelta = new Vector2(BaseWidth, 100f);

            shadow = MakeImage("shadow", UiSprites.Shadow, Color.black, true);
            Stretch(shadow.rectTransform, 0f);
            shadow.rectTransform.offsetMin = new Vector2(-10f, -16f);
            shadow.rectTransform.offsetMax = new Vector2(10f, 10f);

            border = MakeImage("border", UiSprites.Rounded, Color.white, true);
            Stretch(border.rectTransform, 0f);
            back = MakeImage("back", UiSprites.Rounded, CardColor, true);
            Stretch(back.rectTransform, 1.5f);

            accent = MakeImage("accent", null, Color.white, false);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            accent.rectTransform.offsetMin = new Vector2(11f, 14f);
            accent.rectTransform.offsetMax = new Vector2(15f, -14f);

            divider = MakeImage("divider", null, Color.white, false);
            divider.rectTransform.anchorMin = new Vector2(0f, 1f);
            divider.rectTransform.anchorMax = new Vector2(1f, 1f);
            divider.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            titleLabel = MakeText("title", TitleSize, FontStyles.Bold, false, 0.95f);
            bodyLabel = MakeText("body", BodySize, FontStyles.Normal, true, 0.85f);
            bodyLabel.lineSpacing = BodySpacing;
        }

        internal void SetVisible(bool visible)
        {
            if (root != null)
                root.gameObject.SetActive(visible);
        }

        internal void SetScale(float scale)
        {
            if (root != null)
                root.localScale = new Vector3(scale, scale, scale);
        }

        internal void SetPose(Vector3 position, Quaternion rotation)
        {
            if (root != null)
            {
                root.position = position;
                root.rotation = rotation;
            }
        }

        internal void Destroy()
        {
            if (root != null)
                UnityEngine.Object.Destroy(root.gameObject);
            root = null;
            shadow = border = back = accent = divider = null;
            titleLabel = bodyLabel = null;
        }

        internal void Apply(string title, string body, float widthPct, float backgroundPct, string accentHex)
        {
            float w = BaseWidth * Mathf.Clamp(widthPct, 60f, 140f) / 100f;
            float contentWidth = w - PadLeft - PadRight;
            titleLabel.text = title;
            float titleHeight = Mathf.Ceil(Mathf.Max(TitleSize, titleLabel.GetPreferredValues(title, contentWidth, 0f).y));

            bool hasBody = !string.IsNullOrEmpty(body);
            float bodyHeight = 0f;
            if (hasBody)
            {
                bodyLabel.gameObject.SetActive(true);
                bodyLabel.text = body;
                bodyHeight = Mathf.Ceil(Mathf.Max(BodySize, bodyLabel.GetPreferredValues(body, contentWidth, 0f).y));
            }
            else
            {
                bodyLabel.text = "";
                bodyLabel.gameObject.SetActive(false);
            }

            float top = PadTop + titleHeight;
            float dividerTop = top + TitleGap;
            float bodyTop = dividerTop + DividerThickness + DividerGap;
            float total = hasBody ? bodyTop + bodyHeight + PadBottom : top + PadBottom;

            root.sizeDelta = new Vector2(w, total);
            titleLabel.rectTransform.offsetMin = new Vector2(PadLeft, -(PadTop + titleHeight));
            titleLabel.rectTransform.offsetMax = new Vector2(-PadRight, -PadTop);

            divider.gameObject.SetActive(hasBody);
            divider.rectTransform.offsetMin = new Vector2(PadLeft, -(dividerTop + DividerThickness));
            divider.rectTransform.offsetMax = new Vector2(-PadRight, -dividerTop);

            if (hasBody)
            {
                bodyLabel.rectTransform.offsetMin = new Vector2(PadLeft, -(bodyTop + bodyHeight));
                bodyLabel.rectTransform.offsetMax = new Vector2(-PadRight, -bodyTop);
            }

            float opacity = Mathf.Clamp01(backgroundPct / 100f);
            back.color = new Color(CardColor.r, CardColor.g, CardColor.b, opacity);
            border.color = new Color(1f, 1f, 1f, 0.20f * opacity);
            shadow.color = new Color(0f, 0f, 0f, 0.55f * opacity);
            divider.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.06f, 0.12f, opacity));

            Color accentColor;
            if (!ColorUtility.TryParseHtmlString(accentHex, out accentColor))
                accentColor = Color.white;
            titleLabel.color = accentColor;
            accent.color = accentColor;
            bodyLabel.color = BodyColor;
        }

        internal static Quaternion Facing(Transform head, Vector3 target)
        {
            Vector3 toHead = target - head.position;
            if (toHead.sqrMagnitude < 0.0001f)
                return head.rotation;
            toHead.Normalize();
            // Upright relative to the player's view. With world up, looking steeply down would
            // rotate the card in front of the head; with head up, its lines stay level.
            Vector3 up = head.up;
            if (Mathf.Abs(Vector3.Dot(toHead, up)) > 0.999f)
                up = head.forward;
            return Quaternion.LookRotation(toHead, up);
        }

        internal static string RichSafe(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            if (text.IndexOf('<') < 0 && text.IndexOf('>') < 0)
                return text;
            return "<noparse>" + text.Replace("</noparse>", "") + "</noparse>";
        }

        Image MakeImage(string name, Sprite sprite, Color color, bool sliced)
        {
            var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(root, false);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null)
                image.type = Image.Type.Sliced;
            return image;
        }

        TextMeshProUGUI MakeText(string name, float fontSize, FontStyles style, bool richText, float shadowAlpha)
        {
            var label = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.SetParent(root, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            label.raycastTarget = false;
            label.richText = richText;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.color = Color.white;
            if (fontAsset == null)
                fontAsset = PickFont();
            if (fontAsset != null)
                label.font = fontAsset;
            ApplyUnderlay(label, shadowAlpha);
            return label;
        }

        static TMP_FontAsset PickFont()
        {
            var font = TMP_Settings.defaultFontAsset;
            if (font != null)
                return font;
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            TMP_FontAsset fallback = null;
            foreach (var candidate in fonts)
            {
                if (candidate == null)
                    continue;
                if (candidate.name.StartsWith("LiberationSans", StringComparison.Ordinal))
                    return candidate;
                if (fallback == null && !candidate.name.StartsWith("FA", StringComparison.Ordinal))
                    fallback = candidate;
            }
            return fallback;
        }

        static void ApplyUnderlay(TextMeshProUGUI label, float alpha)
        {
            var material = label.fontMaterial;
            if (material == null)
                return;
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, alpha));
            material.SetFloat("_UnderlayOffsetX", 0.35f);
            material.SetFloat("_UnderlayOffsetY", -0.35f);
            material.SetFloat("_UnderlayDilate", 0.1f);
            material.SetFloat("_UnderlaySoftness", 0.25f);
            label.SetMaterialDirty();
        }

        void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
        }
    }
}
