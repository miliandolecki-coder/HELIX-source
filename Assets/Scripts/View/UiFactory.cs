using BioDoku.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.View
{
    /// <summary>
    /// Helpers de creation d'UI uGUI minimaliste (pas de prefabs, pas de scene setup).
    /// Toute l'interface est construite a l'execution : le prototype est jouable
    /// dans n'importe quelle scene sans configuration.
    ///
    /// Refonte "laboratoire ADN" : couleurs et sprites viennent de UITheme
    /// (Resources/UI/UITheme). Sans l'asset, des fallbacks propres sont utilises.
    /// </summary>
    public static class UiFactory
    {
        private static Font _font;
        private static Sprite _roundedSprite;

        /// <summary>
        /// Sprite rectangle a coins arrondis genere proceduralement (64x64,
        /// 9-slice). Garantit des boutons rectangulaires coherents sur tous
        /// les ecrans, quel que soit le pack d'assets disponible.
        /// </summary>
        public static Sprite GetRoundedSprite()
        {
            if (_roundedSprite != null) return _roundedSprite;

            const int size = 64;
            const float radius = 14f;
            const int border = 20;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var px = new Color32[size * size];
            float half = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance signee au rectangle arrondi (SDF) -> anti-aliasing gratuit.
                float qx = Mathf.Abs(x - half) - (half - radius);
                float qy = Mathf.Abs(y - half) - (half - radius);
                float ax = Mathf.Max(qx, 0f), ay = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();

            _roundedSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            return _roundedSprite;
        }

        /// <summary>
        /// Teinte de fond par role de bouton : derivee du theme actif
        /// (couleur primaire/secondaire/accent assombrie pour le relief).
        /// </summary>
        public static Color ButtonColorFor(UI.UITheme.ButtonRole role)
        {
            var t = Theme;
            if (t == null)
            {
                switch (role)
                {
                    case UI.UITheme.ButtonRole.Primary:   return new Color(0.10f, 0.42f, 0.68f);
                    case UI.UITheme.ButtonRole.Secondary: return new Color(0.16f, 0.24f, 0.42f);
                    case UI.UITheme.ButtonRole.Accent:    return new Color(0.05f, 0.55f, 0.42f);
                    case UI.UITheme.ButtonRole.Danger:    return new Color(0.55f, 0.16f, 0.24f);
                    default:                              return new Color(0.10f, 0.42f, 0.68f);
                }
            }

            switch (role)
            {
                case UI.UITheme.ButtonRole.Primary:   return Color.Lerp(t.primary, Color.black, 0.62f);
                case UI.UITheme.ButtonRole.Secondary: return Color.Lerp(t.secondary, Color.black, 0.45f);
                case UI.UITheme.ButtonRole.Accent:    return Color.Lerp(t.accent, Color.black, 0.45f);
                case UI.UITheme.ButtonRole.Danger:    return Color.Lerp(t.danger, Color.black, 0.25f);
                default:                              return Color.Lerp(t.primary, Color.black, 0.62f);
            }
        }

        /// <summary>Police de secours : built-in LegacyRuntime, sinon police OS dynamique.</summary>
        public static Font GetFont()
        {
            if (_font != null) return _font;

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Roboto", "Liberation Sans" }, 32);
            return _font;
        }

        /// <summary>Theme courant (peut etre null si l'asset est absent).</summary>
        public static UI.UITheme Theme => UI.UITheme.Instance;

        public static Canvas EnsureCanvas()
        {
            var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));

            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Text CreateText(Transform parent, string name, string content,
            int fontSize, TextAnchor anchor = TextAnchor.MiddleCenter, Color? color = null,
            bool title = false)
        {
            var rt = CreateRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var text = rt.gameObject.AddComponent<Text>();
            var theme = Theme;
            text.font = title && theme != null ? theme.TitleFont : theme != null ? theme.BodyFont : GetFont();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.color = color ?? (theme != null ? theme.textPrimary : Color.black);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static Image CreateImage(Transform parent, string name, Color color)
        {
            var rt = CreateRect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>Panneau sombre translucide facon "hologramme".</summary>
        public static Image CreatePanel(Transform parent, string name, float alpha = 0.92f)
        {
            var theme = Theme;
            var image = CreateImage(parent, name,
                theme != null ? theme.panelBackground : new Color(0.05f, 0.1f, 0.2f, alpha));
            return image;
        }

        /// <summary>
        /// Bouton style UI pack : sprite 9-slice + transitions ColorTint
        /// (hover plus clair, pressed plus sombre, disabled grise).
        /// </summary>
        public static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction onClick, Vector2 size, int fontSize = 22,
            UI.UITheme.ButtonRole role = UI.UITheme.ButtonRole.Primary,
            SfxId clickSound = SfxId.UiClick)
        {
            var theme = Theme;
            var rt = CreateRect(name, parent);
            rt.sizeDelta = size;

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = ButtonColorFor(role);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => AudioManager.Instance.Play(clickSound));
            button.onClick.AddListener(onClick);

            var textRT = CreateRect("Label", rt);
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = Vector2.zero;
            textRT.offsetMax = Vector2.zero;
            var text = textRT.gameObject.AddComponent<Text>();
            text.font = theme != null ? theme.BodyFont : GetFont();
            text.text = label;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return button;
        }
    }
}
