using System;
using System.Collections.Generic;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.Codex
{
    /// <summary>
    /// Ecran du Codex Scientifique : liste des fiches a gauche,
    /// contenu detaille a droite. Fiches verrouillees = "???" / "Verrouille".
    /// Construction 100% uGUI — aucune scene ni prefab requis.
    /// </summary>
    public sealed class CodexUI
    {
        private readonly CodexManager _codex;
        private RectTransform _listContainer;
        private RectTransform _detailRoot;
        private int _selected = -1;

        /// <summary>Retourne true si la fiche a un quiz (renseigne par MenuManager).</summary>
        public Func<string, bool> QuizAvailable;

        /// <summary>Demande le lancement du quiz d'une fiche (entryId).</summary>
        public Action<string> QuizRequested;

        public CodexUI(CodexManager codex)
        {
            _codex = codex;
        }

        private RectTransform _areaRoot;
        private GameObject _deepOverlay;

        /// <summary>Construit les deux panneaux dans le rect parent (deja positionne par MenuManager).</summary>
        public void Build(RectTransform parent)
        {
            _areaRoot = parent;
            BuildListPanel(parent);
            BuildDetailPanel(parent);
            Refresh();
        }

        // ---------------------------------------------------------------
        // Panneau liste (gauche)
        // ---------------------------------------------------------------

        private void BuildListPanel(RectTransform parent)
        {
            var panel = UiFactory.CreateRect("CodexListPanel", parent);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0.40f, 1f);
            panel.offsetMin = new Vector2(24f, 16f);
            panel.offsetMax = new Vector2(-16f, -16f);
            panel.gameObject.AddComponent<Image>().color = PanelColor(0.55f);

            var scroll = CreateScrollArea(panel, out _listContainer);
            scroll.anchorMin = Vector2.zero;
            scroll.anchorMax = Vector2.one;
            scroll.offsetMin = new Vector2(12f, 12f);
            scroll.offsetMax = new Vector2(-12f, -12f);
        }

        private void RebuildList()
        {
            for (int i = _listContainer.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_listContainer.GetChild(i).gameObject);

            if (_codex == null)
            {
                UiFactory.CreateText(_listContainer, "NoCodex", "Codex indisponible.", 18,
                    TextAnchor.MiddleCenter, Txt2);
                return;
            }

            var entries = _codex.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                var entry = entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;

                bool unlocked = _codex.IsUnlocked(entry.id);
                bool selected = index == _selected;

                var row = UiFactory.CreateRect("Row_" + entry.id, _listContainer);
                LE(row.gameObject, h: 72f);

                var bg = row.gameObject.AddComponent<Image>();
                bg.sprite = UiFactory.GetRoundedSprite();
                bg.type = Image.Type.Sliced;
                bg.color = selected
                    ? Color.Lerp(UiFactory.Theme != null ? UiFactory.Theme.primary : Color.cyan, Color.black, 0.35f)
                    : unlocked
                        ? PanelColor(0.85f)
                        : PanelColor(0.4f);

                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                var colors = button.colors;
                colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                colors.fadeDuration = 0.08f;
                button.colors = colors;
                button.onClick.AddListener(() => { _selected = index; Refresh(); });

                var label = UiFactory.CreateText(row, "Label",
                    unlocked ? (entry.title ?? "???") : "???",
                    22, TextAnchor.MiddleLeft,
                    unlocked ? TxtP : Txt2);
                label.rectTransform.offsetMin = new Vector2(18f, 0f);
                label.rectTransform.offsetMax = new Vector2(-14f, 0f);

                if (!unlocked)
                {
                    var lockLabel = UiFactory.CreateText(row, "Lock",
                        "Verrouille — niveau " + entry.unlockLevel,
                        13, TextAnchor.MiddleRight, Txt2);
                    lockLabel.rectTransform.offsetMin = new Vector2(0f, 0f);
                    lockLabel.rectTransform.offsetMax = new Vector2(-14f, 0f);
                }
            }
        }

        // ---------------------------------------------------------------
        // Panneau detail (droite)
        // ---------------------------------------------------------------

        private void BuildDetailPanel(RectTransform parent)
        {
            var panel = UiFactory.CreateRect("CodexDetailPanel", parent);
            panel.anchorMin = new Vector2(0.44f, 0f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.offsetMin = new Vector2(0f, 16f);
            panel.offsetMax = new Vector2(-24f, -16f);
            panel.gameObject.AddComponent<Image>().color = PanelColor(0.7f);

            _detailRoot = UiFactory.CreateRect("DetailContent", panel);
            _detailRoot.anchorMin = Vector2.zero;
            _detailRoot.anchorMax = Vector2.one;
            _detailRoot.offsetMin = new Vector2(24f, 20f);
            _detailRoot.offsetMax = new Vector2(-24f, -20f);

            // Structure verticale : titre / date / resume / description.
            var vlg = _detailRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.padding = new RectOffset(8, 8, 10, 10);
        }

        private void RebuildDetail()
        {
            for (int i = _detailRoot.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_detailRoot.GetChild(i).gameObject);

            if (_codex == null)
            {
                UiFactory.CreateText(_detailRoot, "NoCodex", "Codex indisponible.", 20,
                    TextAnchor.MiddleCenter, Txt2);
                return;
            }

            var entries = _codex.Entries;
            if (entries.Count == 0)
            {
                UiFactory.CreateText(_detailRoot, "Empty", "Aucune fiche disponible.", 20);
                return;
            }

            if (_selected < 0 || _selected >= entries.Count || entries[_selected] == null
                || string.IsNullOrEmpty(entries[_selected].id))
                _selected = FirstValidIndex(entries);
            if (_selected < 0)
            {
                UiFactory.CreateText(_detailRoot, "Empty", "Aucune fiche disponible.", 20,
                    TextAnchor.MiddleCenter, Txt2);
                return;
            }

            var entry = entries[_selected];
            bool unlocked = _codex.IsUnlocked(entry.id);
            string displayTitle = unlocked ? (entry.title ?? "???") : "???";

            // --- En-tete : image (petite) + colonne titre/date ---
            var header = UiFactory.CreateRect("Header", _detailRoot);
            LE(header.gameObject, h: 104f);
            var hlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.UpperLeft;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            // Image : sprite de la fiche ou icone ADN procedurale.
            var imgBox = UiFactory.CreateRect("ImageBox", header);
            LE(imgBox.gameObject, w: 104f, h: 104f);
            var imgBg = imgBox.gameObject.AddComponent<Image>();
            imgBg.sprite = UiFactory.GetRoundedSprite();
            imgBg.type = Image.Type.Sliced;
            imgBg.color = unlocked ? PanelColor(0.9f) : PanelColor(0.4f);

            var icon = UiFactory.CreateImage(imgBox, "Icon", Color.white);
            icon.sprite = unlocked && entry.image != null ? entry.image : GetDnaIcon();
            icon.preserveAspect = true;
            icon.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            var iconRT = icon.rectTransform;
            iconRT.anchorMin = new Vector2(0.12f, 0.12f);
            iconRT.anchorMax = new Vector2(0.88f, 0.88f);
            iconRT.offsetMin = Vector2.zero;
            iconRT.offsetMax = Vector2.zero;

            // Colonne titre + date (occupe le reste de la largeur).
            var textCol = UiFactory.CreateRect("TitleCol", header);
            LE(textCol.gameObject, fw: 1f);
            var cvlg = textCol.gameObject.AddComponent<VerticalLayoutGroup>();
            cvlg.spacing = 6f;
            cvlg.childAlignment = TextAnchor.UpperLeft;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;

            var title = UiFactory.CreateText(textCol, "Title", displayTitle, 26,
                TextAnchor.UpperLeft, TxtP, title: true);
            LE(title.gameObject, h: 34f);

            // Separation visuelle sous le titre.
            var sep = UiFactory.CreateImage(textCol, "Sep", AccentLine);
            LE(sep.gameObject, h: 2f, fw: 1f);

            var status = UiFactory.CreateText(textCol, "Status",
                unlocked ? FormatDate(_codex.UnlockDate(entry.id))
                    : "Verrouille — atteindre le niveau " + entry.unlockLevel,
                16, TextAnchor.UpperLeft,
                unlocked ? GoldC : DangerC);
            LE(status.gameObject, h: 24f);

            // --- Resume (plus visible) ---
            var summary = UiFactory.CreateText(_detailRoot, "Summary",
                unlocked ? entry.shortDescription ?? string.Empty
                    : "Decouvrez cette fiche en progressant dans le jeu.",
                20, TextAnchor.UpperLeft, TxtP);
            summary.horizontalOverflow = HorizontalWrapMode.Wrap;
            summary.verticalOverflow = VerticalWrapMode.Overflow;
            LE(summary.gameObject);

            // --- Description complete : zone de lecture qui remplit le reste ---
            var descBox = UiFactory.CreateRect("DescBox", _detailRoot);
            LE(descBox.gameObject, fh: 1f);

            var descScroll = CreateScrollArea(descBox, out var descContent);
            descScroll.anchorMin = Vector2.zero;
            descScroll.anchorMax = Vector2.one;
            descScroll.offsetMin = Vector2.zero;
            descScroll.offsetMax = Vector2.zero;
            // Image transparente : cible de raycast pour le drag.
            var raycast = descScroll.gameObject.AddComponent<Image>();
            raycast.color = new Color(0f, 0f, 0f, 0f);

            var full = UiFactory.CreateText(descContent, "Full",
                unlocked ? entry.fullDescription ?? string.Empty : "???",
                17, TextAnchor.UpperLeft, TxtP);
            full.rectTransform.anchorMin = new Vector2(0f, 1f);
            full.rectTransform.anchorMax = new Vector2(1f, 1f);
            full.rectTransform.pivot = new Vector2(0.5f, 1f);
            full.rectTransform.sizeDelta = new Vector2(0f, 0f);
            full.horizontalOverflow = HorizontalWrapMode.Wrap;
            full.verticalOverflow = VerticalWrapMode.Overflow;

            var fitter = full.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // --- Actions : quiz + approfondir (si contenus disponibles) ---
            if (unlocked && QuizAvailable != null && QuizAvailable(entry.id))
            {
                string capturedId = entry.id;
                var quizBtn = UiFactory.CreateButton(_detailRoot, "QuizButton", "Lancer le Quiz",
                    () => QuizRequested?.Invoke(capturedId), new Vector2(0f, 56f), 20,
                    UI.UITheme.ButtonRole.Primary);
                LE(quizBtn.gameObject, h: 56f);
            }

            if (unlocked && entry.deepSections != null && entry.deepSections.Count > 0)
            {
                var deepEntry = entry;
                var deepBtn = UiFactory.CreateButton(_detailRoot, "DeepButton", "Approfondir",
                    () => OpenDeep(deepEntry), new Vector2(0f, 52f), 19,
                    UI.UITheme.ButtonRole.Secondary);
                LE(deepBtn.gameObject, h: 52f);
            }
        }

        // ---------------------------------------------------------------
        // Mode "Approfondir" : page de lecture plein panneau
        // ---------------------------------------------------------------

        private void OpenDeep(CodexEntryData entry)
        {
            CloseDeep();
            if (_areaRoot == null || entry == null || entry.deepSections == null
                || entry.deepSections.Count == 0) return;

            _deepOverlay = new GameObject("DeepReader", typeof(RectTransform));
            var rt = (RectTransform)_deepOverlay.transform;
            rt.SetParent(_areaRoot, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = UiFactory.CreateImage(rt, "Bg", PanelColor(0.97f));
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            // Bouton retour en haut a gauche.
            var back = UiFactory.CreateButton(rt, "DeepBack", "< Fiches",
                CloseDeep, new Vector2(150f, 46f), 18, UI.UITheme.ButtonRole.Secondary);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(16f, -14f);

            // Titre de la page.
            var title = UiFactory.CreateText(rt, "DeepTitle",
                "Approfondir — " + (entry.title ?? string.Empty), 26,
                TextAnchor.MiddleCenter, TxtP, title: true);
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -16f);
            trt.sizeDelta = new Vector2(-190f, 44f);

            // --- Fenetre de lecture : panneau arrondi + ScrollRect + scrollbar ---
            var reader = UiFactory.CreateRect("Reader", rt);
            reader.anchorMin = Vector2.zero;
            reader.anchorMax = Vector2.one;
            reader.offsetMin = new Vector2(24f, 14f);
            reader.offsetMax = new Vector2(-24f, -72f);
            var readerImg = reader.gameObject.AddComponent<Image>();
            readerImg.sprite = UiFactory.GetRoundedSprite();
            readerImg.type = Image.Type.Sliced;
            readerImg.color = PanelColor(0.98f);

            // ScrollRect : viewport (masque + raycast) + content a defiler.
            var scroll = CreateScrollArea(reader, out var content);
            scroll.anchorMin = Vector2.zero;
            scroll.anchorMax = Vector2.one;
            scroll.offsetMin = new Vector2(22f, 14f);
            scroll.offsetMax = new Vector2(-16f, -14f);
            // Image transparente : cible de raycast pour molette / tactile / drag.
            var hit = scroll.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            // Ajuste le layout du content : interligne, marges interieurs.
            var cvlg = content.GetComponent<VerticalLayoutGroup>();
            if (cvlg != null)
            {
                cvlg.spacing = 16f;
                cvlg.padding = new RectOffset(26, 26, 20, 24);
            }

            // Scrollbar verticale visible (bord droit du panneau de lecture).
            var sbTrack = UiFactory.CreateRect("VScrollTrack", reader);
            sbTrack.anchorMin = new Vector2(1f, 0f);
            sbTrack.anchorMax = new Vector2(1f, 1f);
            sbTrack.offsetMin = new Vector2(-15f, 14f);
            sbTrack.offsetMax = new Vector2(-3f, -14f);
            var trackImg = sbTrack.gameObject.AddComponent<Image>();
            trackImg.color = PanelColor(0.6f);

            var sbHandle = UiFactory.CreateRect("Handle", sbTrack);
            sbHandle.anchorMin = Vector2.zero;
            sbHandle.anchorMax = Vector2.one;
            sbHandle.offsetMin = new Vector2(0f, 0f);
            sbHandle.offsetMax = new Vector2(0f, 0f);
            var handleImg = sbHandle.gameObject.AddComponent<Image>();
            handleImg.color = AccentC;
            handleImg.color = new Color(handleImg.color.r, handleImg.color.g,
                handleImg.color.b, 0.55f);

            var scrollbar = sbTrack.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = sbHandle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.targetGraphic = handleImg;

            var scrollRect = reader.GetComponent<ScrollRect>();
            if (scrollRect != null) scrollRect.verticalScrollbar = scrollbar;

            // Sections : separateurs, titres, images, paragraphes.
            bool first = true;
            foreach (var section in entry.deepSections)
            {
                if (section == null) continue;

                if (!first)
                {
                    var sep = UiFactory.CreateImage(content, "SectionSep", AccentLine);
                    LE(sep.gameObject, h: 2f);
                }
                first = false;

                var head = UiFactory.CreateText(content, "Section_" + (section.title ?? "?"),
                    section.title ?? string.Empty, 24, TextAnchor.MiddleLeft, AccentC, title: true);
                LE(head.gameObject, h: 34f);

                if (!string.IsNullOrEmpty(section.subtitle))
                {
                    var sub = UiFactory.CreateText(content, "SectionSub",
                        section.subtitle, 16, TextAnchor.MiddleLeft, Txt2);
                    LE(sub.gameObject, h: 24f);
                }

                if (section.image != null)
                {
                    var imgBox = UiFactory.CreateRect("SectionImage", content);
                    LE(imgBox.gameObject, h: 180f);
                    var pic = UiFactory.CreateImage(imgBox, "Pic", Color.white);
                    pic.sprite = section.image;
                    pic.preserveAspect = true;
                    var prt = pic.rectTransform;
                    prt.anchorMin = new Vector2(0.5f, 0.5f);
                    prt.anchorMax = new Vector2(0.5f, 0.5f);
                    prt.pivot = new Vector2(0.5f, 0.5f);
                    prt.sizeDelta = new Vector2(320f, 160f);
                }

                var body = UiFactory.CreateText(content, "SectionBody",
                    section.body ?? string.Empty, 17, TextAnchor.UpperLeft, TxtP);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                body.verticalOverflow = VerticalWrapMode.Overflow;
                body.lineSpacing = 1.18f;
                LE(body.gameObject);
            }
        }

        private void CloseDeep()
        {
            if (_deepOverlay != null)
            {
                UnityEngine.Object.Destroy(_deepOverlay);
                _deepOverlay = null;
            }
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        public void Refresh()
        {
            RebuildList();
            RebuildDetail();
        }

        private static Color PanelColor(float alpha)
        {
            var t = UiFactory.Theme;
            var c = t != null ? t.panelBackground : new Color(0.05f, 0.1f, 0.2f);
            c.a = alpha;
            return c;
        }

        private static Color TxtP => UiFactory.Theme != null ? UiFactory.Theme.textPrimary : new Color(0.91f, 0.96f, 1f);
        private static Color Txt2 => UiFactory.Theme != null ? UiFactory.Theme.textSecondary : new Color(0.56f, 0.64f, 0.78f);
        private static Color AccentC => UiFactory.Theme != null ? UiFactory.Theme.accent : new Color(0f, 1f, 0.63f);
        private static Color GoldC => UiFactory.Theme != null ? UiFactory.Theme.gold : new Color(1f, 0.79f, 0.3f);
        private static Color DangerC => UiFactory.Theme != null ? UiFactory.Theme.danger : new Color(1f, 0.36f, 0.48f);
        private static Color AccentLine
        {
            get
            {
                var t = UiFactory.Theme;
                var c = t != null ? t.accent : new Color(0f, 1f, 0.63f);
                c.a = 0.35f;
                return c;
            }
        }

        /// <summary>LayoutElement rapide : tailles preferees / flexibles (-1 = ne pas definir).</summary>
        private static LayoutElement LE(GameObject go, float w = -1f, float h = -1f,
            float fw = -1f, float fh = -1f)
        {
            var le = go.AddComponent<LayoutElement>();
            if (w >= 0f) le.preferredWidth = w;
            if (h >= 0f) le.preferredHeight = h;
            if (fw >= 0f) le.flexibleWidth = fw;
            if (fh >= 0f) le.flexibleHeight = fh;
            return le;
        }

        // ---------------------------------------------------------------
        // Icone ADN procedurale (double helice + echeleons)
        // ---------------------------------------------------------------

        private static Sprite _dnaIcon;

        private static Sprite GetDnaIcon()
        {
            if (_dnaIcon != null) return _dnaIcon;

            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[S * S];

            var t = UiFactory.Theme;
            Color strandA = t != null ? t.primary : new Color(0.2f, 0.85f, 1f);
            Color strandB = t != null ? t.secondary : new Color(0.69f, 0.36f, 1f);
            Color rung = new Color(1f, 1f, 1f, 0.45f);
            strandA.a = 0.95f; strandB.a = 0.95f;

            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S;
                float wave = Mathf.Sin(u * Mathf.PI * 4f);           // 2 oscillations
                float y1 = S * 0.5f + wave * S * 0.30f;
                float y2 = S * 0.5f - wave * S * 0.30f;

                Color c = new Color(0f, 0f, 0f, 0f);
                if (Mathf.Abs(y - y1) < 2.4f) c = strandA;
                if (Mathf.Abs(y - y2) < 2.4f) c = strandB;

                // Echelon horizontal toutes les ~1/8 de largeur.
                if (((u * 8f) % 1f) < 0.10f)
                {
                    float lo = Mathf.Min(y1, y2), hi = Mathf.Max(y1, y2);
                    if (y >= lo - 1f && y <= hi + 1f) c = rung;
                }
                px[y * S + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();

            _dnaIcon = Sprite.Create(tex, new Rect(0f, 0f, S, S),
                new Vector2(0.5f, 0.5f), 100f);
            return _dnaIcon;
        }

        private static int FirstValidIndex(IReadOnlyList<CodexEntryData> entries)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null && !string.IsNullOrEmpty(entries[i].id)) return i;
            return -1;
        }

        private static string FormatDate(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return "";
            if (DateTime.TryParse(iso, out var d)) return "Debloque le " + d.ToString("dd/MM/yyyy");
            return iso;
        }

        /// <summary>ScrollRect + viewport masque + content avec layout vertical.</summary>
        private static RectTransform CreateScrollArea(RectTransform parent, out RectTransform content)
        {
            var viewport = UiFactory.CreateRect("Viewport", parent);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UiFactory.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.padding = new RectOffset(4, 4, 4, 4);

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = parent.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            return viewport;
        }
    }
}
