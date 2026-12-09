using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra.Demo
{
    /// <summary>
    /// Rótulos del vídeo: subtítulo abajo, etiqueta de asignatura arriba a la derecha,
    /// tarjetas a pantalla completa, marco para resaltar un elemento de la UI y un cursor.
    /// Va por encima de toda la interfaz del juego.
    /// </summary>
    public sealed class DemoOverlay : MonoBehaviour
    {
        private static readonly Color Panel = new Color(0.02f, 0.02f, 0.03f, 0.86f);
        public static readonly Color Accent = new Color(0.95f, 0.25f, 0.2f);
        private static readonly Color HighlightColor = new Color(1f, 0.82f, 0.2f);

        private RectTransform root;
        private GameObject captionBox;
        private TextMeshProUGUI captionText;
        private TextMeshProUGUI chipText;
        private GameObject card;
        private Image cardAccent;
        private TextMeshProUGUI cardTitle;
        private TextMeshProUGUI cardBody;
        private RectTransform frame;
        private RectTransform cursor;
        private Image cursorRing;
        private TMP_FontAsset font;

        public static DemoOverlay Create(Transform parent)
        {
            var go = new GameObject("DemoOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var overlay = go.AddComponent<DemoOverlay>();
            overlay.Build();
            return overlay;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)transform;

            // Tarjeta a pantalla completa
            card = Rect("Tarjeta", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            Img(card.transform, new Color(0.03f, 0.03f, 0.04f, 0.97f));
            cardAccent = Img(Rect("Linea", card.transform, new Vector2(0.08f, 0.72f), new Vector2(0.08f, 0.72f), new Vector2(0f, 0f), new Vector2(180f, 8f), new Vector2(0f, 0.5f)), Accent);
            cardTitle = Text(Rect("Titulo", card.transform, new Vector2(0.08f, 0.74f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero), 74f, FontStyles.Bold, TextAlignmentOptions.BottomLeft);
            cardBody = Text(Rect("Cuerpo", card.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.69f), Vector2.zero, Vector2.zero), 36f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            cardBody.lineSpacing = 12f;
            card.SetActive(false);

            // Marco de resaltado
            frame = Rect("Marco", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            foreach (var (min, max, sizeDelta) in new[]
                     {
                         (new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 6f)),
                         (new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 6f)),
                         (new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(6f, 0f)),
                         (new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(6f, 0f)),
                     })
                Img(Rect("Borde", frame, min, max, Vector2.zero, sizeDelta), HighlightColor);
            frame.gameObject.SetActive(false);

            // Subtítulo
            var box = Rect("Rotulo", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1640f, 150f), new Vector2(0.5f, 0f));
            Img(box, Panel);
            Img(Rect("Acento", box, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(10f, 0f), new Vector2(0f, 0.5f)), Accent);
            captionText = Text(Rect("Texto", box, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), 33f, FontStyles.Normal, TextAlignmentOptions.Left);
            captionText.margin = new Vector4(40f, 12f, 30f, 12f);
            captionBox = box.gameObject;
            captionBox.SetActive(false);

            // Etiqueta de asignatura
            var chip = Rect("Asignatura", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(560f, 58f), new Vector2(1f, 1f));
            Img(chip, Panel);
            chipText = Text(Rect("Texto", chip, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            chip.gameObject.SetActive(false);

            // Puntero del ratón (flecha blanca con borde negro, la punta es el punto activo)
            cursor = Rect("Cursor", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300f, -200f), new Vector2(24f, 38f), new Vector2(0f, 1f));
            cursorRing = Img(cursor, Color.white);
            cursorRing.sprite = ArrowSprite();
            cursor.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ API

        /// <summary>Usa la fuente del juego (la primera de la escena) para todos los rótulos.</summary>
        public void AdoptFont()
        {
            if (font != null) return;
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.transform.IsChildOf(transform) || t.font == null) continue;
                font = t.font;
                break;
            }
            if (font == null) return;
            foreach (var t in GetComponentsInChildren<TMP_Text>(true)) t.font = font;
        }

        public void Chip(string text)
        {
            AdoptFont();
            chipText.text = text;
            chipText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Caption(string text)
        {
            AdoptFont();
            captionText.text = text;
            captionBox.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Card(string title, string body, Color? accent = null)
        {
            AdoptFont();
            cardTitle.text = title;
            cardBody.text = body;
            cardAccent.color = accent ?? Accent;
            card.SetActive(true);
        }

        public void HideCard() => card.SetActive(false);

        /// <summary>Marco amarillo alrededor de un elemento de la UI del juego.</summary>
        public void Highlight(RectTransform target, float padding = 14f)
        {
            if (target == null)
            {
                frame.gameObject.SetActive(false);
                return;
            }
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, corners[0], null, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, corners[2], null, out Vector2 max);
            frame.anchoredPosition = (min + max) * 0.5f;
            frame.sizeDelta = (max - min) + Vector2.one * padding * 2f;
            frame.gameObject.SetActive(true);
        }

        public void ClearHighlight() => frame.gameObject.SetActive(false);

        public Vector2 LocalPointOf(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 center = (corners[0] + corners[2]) * 0.5f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, center, null, out Vector2 p);
            return p;
        }

        /// <summary>Lleva el cursor hasta el centro de un elemento (en frames, para el grabador).</summary>
        public IEnumerator MoveCursor(Vector2 to, int frames)
        {
            cursor.gameObject.SetActive(true);
            Vector2 from = cursor.anchoredPosition;
            // Trayectoria de mano: un poco curva, rápida al principio y frenando al llegar.
            Vector2 delta = to - from;
            Vector2 normal = new Vector2(-delta.y, delta.x) * Random.Range(-0.18f, 0.18f);
            Vector2 control = from + delta * 0.45f + normal;
            Vector2 aim = to + Random.insideUnitCircle * 6f;
            for (int i = 1; i <= frames; i++)
            {
                float k = i / (float)frames;
                float t = 1f - Mathf.Pow(1f - k, 3f);
                Vector2 a = Vector2.Lerp(from, control, t), b = Vector2.Lerp(control, aim, t);
                cursor.anchoredPosition = Vector2.Lerp(a, b, t);
                yield return null;
            }
        }

        /// <summary>Un puntero de ratón no cambia al hacer clic: se deja igual.</summary>
        public void CursorDown(bool down) { }

        private static Sprite ArrowSprite()
        {
            // Flecha clásica en una rejilla de 12×19 (y hacia abajo), dibujada a 4 px por celda.
            Vector2[] shape =
            {
                new Vector2(0f, 0f), new Vector2(0f, 16f), new Vector2(4f, 12.3f), new Vector2(6.8f, 18.3f),
                new Vector2(9.2f, 17.2f), new Vector2(6.5f, 11.3f), new Vector2(11.4f, 11.3f),
            };
            const int scale = 4, w = 12 * scale + 4, h = 19 * scale + 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            bool Inside(float x, float y)
            {
                bool inside = false;
                for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                {
                    Vector2 a = shape[i] * scale + Vector2.one * 2f, b = shape[j] * scale + Vector2.one * 2f;
                    if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                }
                return inside;
            }
            const float border = 3.2f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f;
                Color32 c = new Color32(0, 0, 0, 0);
                if (Inside(cx, cy))
                {
                    bool core = true;
                    for (int k = 0; k < 8 && core; k++)
                    {
                        float ang = k * Mathf.PI / 4f;
                        core = Inside(cx + Mathf.Cos(ang) * border, cy + Mathf.Sin(ang) * border);
                    }
                    c = core ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
                }
                px[(h - 1 - y) * w + x] = c; // la textura va de abajo arriba
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 1f), 100f);
        }

        public void HideCursor() => cursor.gameObject.SetActive(false);

        // ------------------------------------------------------------ construcción

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image Img(Transform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI Text(RectTransform rt, float size, FontStyles style, TextAlignmentOptions align)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            return t;
        }
    }
}
