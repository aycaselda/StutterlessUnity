using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>
    /// Kodla arayüz kurmak için kısa yardımcılar. Koordinatlar 1920x1080 referans çözünürlüğe göre,
    /// ekranın ortası (0,0) kabul edilerek verilir.
    /// </summary>
    public static class UI
    {
        public static Font Font;

        public static RectTransform RT(this Component c) { return (RectTransform)c.transform; }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Ebeveynin ortasına göre konumlandırır.</summary>
        public static RectTransform At(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Ebeveynin bir köşesine/kenarına göre konumlandırır (ax, ay: 0..1).</summary>
        public static RectTransform Corner(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Pivot(this RectTransform rt, float px, float py)
        {
            rt.pivot = new Vector2(px, py);
            return rt;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "Img")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Box(Transform parent, Color color, float radius = 22f, string name = "Box")
        {
            var img = Img(parent, Gfx.Rounded, color, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 22f / Mathf.Max(1f, radius);
            return img;
        }

        /// <summary>Gölgeli kart. Dönen Image kartın kendisi; konum için kartın ebeveynini (holder) kullan.</summary>
        public static Image Card(Transform parent, Color color, float x, float y, float w, float h, float radius = 28f)
        {
            var holder = Rect("Card", parent).At(x, y, w, h);
            var shadow = Img(holder, Gfx.SoftRounded, new Color(0.13f, 0.24f, 0.26f, 0.16f), "Shadow");
            shadow.type = Image.Type.Sliced;
            shadow.RT().Stretch(-16f, -6f, -16f, -24f);
            var box = Box(holder, color, radius, "Body");
            box.RT().Stretch();
            return box;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, string name = "Label")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string text, Action onClick, Color bg, Color fg, int size = 28, float radius = 22f)
        {
            var img = Box(parent, bg, radius, "Button");
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.93f, 0.93f, 0.93f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() =>
            {
                // Seçili kalan buton boşluk tuşuyla tetiklenmesin (boşluk = nefes al).
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                if (App.I != null) App.I.Sfx.Click();
                if (onClick != null) onClick();
            });
            var label = Label(img.transform, text, size, fg, TextAnchor.MiddleCenter, true, "Text");
            label.RT().Stretch(12f, 4f, 12f, 4f);
            img.gameObject.AddComponent<Hover>();
            return b;
        }

        public static void SetText(this Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        public static void SetColors(this Button b, Color bg, Color fg)
        {
            var img = b.targetGraphic as Image;
            if (img != null) img.color = bg;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = fg;
        }

        public static InputField TextInput(Transform parent, string placeholder, int size = 34)
        {
            var bg = Box(parent, Color.white, 18f, "Input");
            bg.raycastTarget = true;
            var text = Label(bg.transform, "", size, Theme.Ink, TextAnchor.MiddleLeft, false, "Text");
            text.supportRichText = false;
            text.RT().Stretch(26f, 6f, 26f, 6f);
            var ph = Label(bg.transform, placeholder, size, Theme.A(Theme.InkSoft, 0.55f), TextAnchor.MiddleLeft, false, "Placeholder");
            ph.fontStyle = FontStyle.Italic;
            ph.RT().Stretch(26f, 6f, 26f, 6f);
            var input = bg.gameObject.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = ph;
            input.targetGraphic = bg;
            input.lineType = InputField.LineType.SingleLine;
            return input;
        }

        /// <summary>İçeriğine göre genişleyen hap biçimli etiket.</summary>
        public static Image Chip(Transform parent, string text, Color bg, Color fg, out Text label, int size = 24, Image dotOut = null)
        {
            var img = Box(parent, bg, 30f, "Chip");
            var h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(22, 22, 10, 10);
            h.spacing = 10f;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            var f = img.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            label = Label(img.transform, text, size, fg, TextAnchor.MiddleCenter, true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return img;
        }

        public static Image Dot(Transform parent, Color color, float size)
        {
            var d = Img(parent, Gfx.Circle, color, "Dot");
            var le = d.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            return d;
        }

        /// <summary>Yukarı süzülüp kaybolan kısa mesaj.</summary>
        public static void Popup(Transform parent, string text, Vector2 pos, Color color, int size = 38)
        {
            var label = Label(parent, text, size, color, TextAnchor.MiddleCenter, true, "Popup");
            var rt = label.RT().At(pos.x, pos.y, 900f, 80f);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(1f, 1f, 1f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            App.I.Animate(label.gameObject, 1.8f, k =>
            {
                rt.anchoredPosition = pos + Vector2.up * (110f * Ease.OutCubic(k));
                float s = k < 0.12f ? Ease.OutBack(k / 0.12f) : 1f;
                rt.localScale = new Vector3(s, s, 1f);
                var c = color;
                c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                label.color = c;
            }, () => UnityEngine.Object.Destroy(label.gameObject));
        }

        public static void Punch(RectTransform rt, float amount = 0.08f)
        {
            App.I.Animate(rt.gameObject, 0.35f, k =>
            {
                float s = 1f + amount * Mathf.Sin(k * Mathf.PI) * (1f - k);
                rt.localScale = new Vector3(s, s, 1f);
            });
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }

    /// <summary>Üzerine gelince hafifçe büyür, basınca küçülür.</summary>
    public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float Amount = 1.04f;
        float target = 1f;
        bool over, down;

        public void OnPointerEnter(PointerEventData e) { over = true; Refresh(); }
        public void OnPointerExit(PointerEventData e) { over = false; down = false; Refresh(); }
        public void OnPointerDown(PointerEventData e) { down = true; Refresh(); }
        public void OnPointerUp(PointerEventData e) { down = false; Refresh(); }

        void Refresh() { target = down ? 0.96f : over ? Amount : 1f; }

        void Update()
        {
            float s = transform.localScale.x;
            if (Mathf.Abs(s - target) < 0.0005f) return;
            s = Mathf.Lerp(s, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
            transform.localScale = new Vector3(s, s, 1f);
        }

        void OnDisable()
        {
            over = down = false;
            target = 1f;
            transform.localScale = Vector3.one;
        }
    }

    /// <summary>Yatay ya da dikey dolum çubuğu.</summary>
    public class Bar
    {
        public readonly RectTransform Track, Fill;
        readonly bool vertical;

        public Bar(Transform parent, float x, float y, float w, float h, Color fill, bool vertical, Color? track = null)
        {
            this.vertical = vertical;
            float r = Mathf.Min(w, h) / 2f;
            var tr = UI.Box(parent, track ?? new Color(0.13f, 0.24f, 0.26f, 0.08f), r, "Track");
            Track = tr.RT().At(x, y, w, h);
            var f = UI.Box(tr.transform, fill, r, "Fill");
            Fill = f.RT();
            Fill.anchorMin = Vector2.zero;
            Fill.anchorMax = vertical ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
            Fill.offsetMin = Fill.offsetMax = Vector2.zero;
        }

        public void Set(float v)
        {
            v = Mathf.Clamp01(v);
            Fill.anchorMax = vertical ? new Vector2(1f, v) : new Vector2(v, 1f);
        }
    }
}
