using System;
using System.Collections.Generic;
using BioDoku.Audio;
using BioDoku.Codex;
using BioDoku.Energy;
using BioDoku.Progression;
using BioDoku.Quiz;
using BioDoku.Shop;
using BioDoku.View;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using AudioSettings = BioDoku.Audio.AudioSettings;

namespace BioDoku.UI
{
    /// <summary>
    /// Ecrans de menus construits a l'execution (aucun prefab) :
    /// - selection de chapitre
    /// - selection de niveau dans un chapitre
    /// - ecran succès
    /// - ecran statistiques (sections visuelles)
    /// - popup mot de passe debug -> panneau debug
    ///
    /// Le gameplay n'est pas touche : MenuManager ne fait qu'afficher et
    /// remonter le niveau choisi via le callback onPlayLevel.
    /// Toutes les popups passent par PopupManager (jamais deux visibles).
    /// </summary>
    public sealed class MenuManager : MonoBehaviour
    {
        private const string DebugPassword = "7373";

        private RectTransform _root;
        private PlayerProgressManager _progress;
        private GameObject _debugOverlay;
        private GameObject _resetOverlay;

        /// <summary>ESC ferme le panneau debug (PC).</summary>
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_resetOverlay != null) { Destroy(_resetOverlay); _resetOverlay = null; }
                else if (_debugOverlay != null) CloseDebugPanel();
            }
        }

        /// <summary>Ferme le panneau debug et libere la file de popups.</summary>
        private void CloseDebugPanel()
        {
            if (_debugOverlay != null)
            {
                Destroy(_debugOverlay);
                _debugOverlay = null;
            }
            _popups?.Closed();
        }
        private Action<int> _onPlayLevel;
        private PopupManager _popups;

        // Acces theme avec fallbacks (le jeu reste fonctionnel sans l'asset UITheme).
        private static UITheme T => UiFactory.Theme;
        private static Color Accent => T != null ? T.primary : new Color(0.2f, 0.84f, 1f);
        private static Color Accent2 => T != null ? T.secondary : new Color(0.69f, 0.36f, 1f);
        private static Color Ok => T != null ? T.accent : new Color(0f, 1f, 0.63f);
        private static Color Gold => T != null ? T.gold : new Color(1f, 0.79f, 0.3f);
        private static Color Danger => T != null ? T.danger : new Color(1f, 0.36f, 0.48f);
        private static Color Txt => T != null ? T.textPrimary : new Color(0.91f, 0.96f, 1f);
        private static Color Txt2 => T != null ? T.textSecondary : new Color(0.56f, 0.64f, 0.78f);
        private static Color Bg => T != null ? T.background : new Color(0.035f, 0.067f, 0.122f);
        private static Color Panel => T != null ? T.panelBackground : new Color(0.055f, 0.106f, 0.2f, 0.92f);

        private RectTransform _chapterScreen;
        private RectTransform _levelScreen;
        private RectTransform _achievementsScreen;
        private RectTransform _statsScreen;
        private RectTransform _settingsScreen;
        private RectTransform _shopScreen;
        private RectTransform _missionsScreen;
        private RectTransform _missionsContent;
        private Text _missionsWeekText;
        private RectTransform _shopListContent;
        private Text _shopBalanceText;
        private ThemeManager _themes;
        private CosmeticManager _cosmetics;
        private int _shopTab;
        private DailyRewardManager _daily;
        private DailyChallengeManager _challenge;
        private WeeklyMissionManager _weekly;
        private CodexManager _codex;
        private CodexUI _codexUI;
        private RectTransform _codexScreen;
        private QuizManager _quiz;
        private QuizUI _quizUI;
        private EnergyManager _energy;
        private EnergyPopupUI _energyPopup;

        /// <summary>Acces a l'energie (GameManager l'affiche sur l'ecran de jeu).</summary>
        public EnergyManager Energy => _energy;
        private RectTransform _chapterListContent;
        private RectTransform _levelListContent;
        private RectTransform _achievementListContent;
        private Text _statsText;
        private Text _levelScreenTitle;
        private int _selectedChapter = -1;
        private int _lastUnlockedChapterCount = -1;

        public void Initialize(RectTransform root, PlayerProgressManager progress,
            Action<int> onPlayLevel, PopupManager popups, ThemeManager themes,
            DailyRewardManager daily = null, DailyChallengeManager challenge = null,
            WeeklyMissionManager weekly = null, CodexManager codex = null)
        {
            _root = root;
            _progress = progress;
            _onPlayLevel = onPlayLevel;
            _popups = popups;
            _themes = themes;
            _cosmetics = new CosmeticManager(_progress);
            _daily = daily;
            _challenge = challenge;
            _weekly = weekly;
            _codex = codex;
            if (_codex != null)
                _codex.CodexChanged += OnCodexChanged;
            BuildChapterScreen();
            BuildLevelScreen();
            BuildAchievementsScreen();
            BuildStatsScreen();
            BuildSettingsScreen();
            BuildShopScreen();
            BuildMissionsScreen();
            BuildCodexScreen();

            // Quiz du Codex : manager + popup (gerez par PopupManager).
            _quiz = new QuizManager(_progress);
            var quizGO = new GameObject("QuizUI", typeof(RectTransform));
            quizGO.transform.SetParent(_root, false);
            _quizUI = quizGO.AddComponent<QuizUI>();
            _quizUI.Initialize(_root);

            // Energie Scientifique : manager + popup laboratoire.
            _energy = new EnergyManager(_progress);
            _quiz.Energy = _energy;
            var energyGO = new GameObject("EnergyPopupUI", typeof(RectTransform));
            energyGO.transform.SetParent(_root, false);
            _energyPopup = energyGO.AddComponent<EnergyPopupUI>();
            _energyPopup.Initialize(_root);

            // Indicateur energie : menu principal + selection de niveau.
            EnergyUI.Attach(_chapterScreen, _energy);
            EnergyUI.Attach(_levelScreen, _energy);

            if (_codexUI != null)
            {
                _codexUI.QuizAvailable = id => _quiz.FindQuiz(id) != null;
                _codexUI.QuizRequested = LaunchQuiz;
            }
        }

        /// <summary>Lance le quiz associe a une fiche du Codex (popup geree par PopupManager).</summary>
        private void LaunchQuiz(string entryId)
        {
            var quiz = _quiz != null ? _quiz.FindQuiz(entryId) : null;
            if (quiz == null || _quizUI == null || _popups == null) return;
            var manager = _quiz;
            _popups.Show(() => _quizUI.Show(quiz, manager, _popups.Closed));
        }

        // ---------------------------------------------------------------
        // Navigation entre ecrans
        // ---------------------------------------------------------------

        public void ShowChapters()
        {
            RefreshChapterList();
            SetScreen(_chapterScreen);
        }

        /// <summary>Garde energie : 0 => popup laboratoire, sinon lance le niveau.</summary>
    private void TryPlayLevel(int levelIndex)
    {
        if (_energy != null && !_energy.CanPlay)
        {
            AudioManager.Instance?.Play(SfxId.UiClick);
            if (_energyPopup != null && _popups != null)
                _popups.Show(() => _energyPopup.Show(_energy, ShowCodex, _popups.Closed));
            else
                _onPlayLevel?.Invoke(levelIndex);
            return;
        }
        _onPlayLevel?.Invoke(levelIndex);
    }

    public void ShowLevels(int chapterIndex)
        {
            _selectedChapter = chapterIndex;
            RefreshLevelList();
            SetScreen(_levelScreen);
        }

        public void ShowAchievements()
        {
            RefreshAchievementList();
            SetScreen(_achievementsScreen);
        }

        public void ShowStats()
        {
            RefreshStatsScreen();
            SetScreen(_statsScreen);
        }

        public void ShowSettings()
        {
            SetScreen(_settingsScreen);
        }

        public void ShowShop()
        {
            RefreshShopScreen();
            SetScreen(_shopScreen);
        }

        public void ShowMissions()
        {
            RefreshMissionsScreen();
            SetScreen(_missionsScreen);
        }

        public void ShowCodex()
        {
            Debug.Log("Codex opened");
            try
            {
                _codex?.EnsureUnlocks();
            }
            catch (Exception e)
            {
                Debug.LogError("Codex EnsureUnlocks a echoue : " + e);
            }
            try
            {
                _codexUI?.Refresh();
            }
            catch (Exception e)
            {
                Debug.LogError("CodexUI.Refresh a echoue : " + e);
            }
            SetScreen(_codexScreen);
        }

        /// <summary>Reconstruit tous les ecrans avec le theme courant (equipement boutique).
        /// Preserve l'ecran actuellement affiche (ex. on reste dans la boutique apres un achat).</summary>
        public void RefreshTheme()
        {
            // Identifie l'ecran actif AVANT destruction (les references vont etre recreees).
            int active = _chapterScreen.gameObject.activeSelf ? 0
                : _levelScreen.gameObject.activeSelf ? 1
                : _achievementsScreen.gameObject.activeSelf ? 2
                : _statsScreen.gameObject.activeSelf ? 3
                : _settingsScreen.gameObject.activeSelf ? 4
                : _shopScreen != null && _shopScreen.gameObject.activeSelf ? 5
                : _missionsScreen != null && _missionsScreen.gameObject.activeSelf ? 6
                : _codexScreen != null && _codexScreen.gameObject.activeSelf ? 7 : 0;

            var screens = new[] { _chapterScreen, _levelScreen, _achievementsScreen,
                _statsScreen, _settingsScreen, _shopScreen, _missionsScreen, _codexScreen };
            foreach (var s in screens)
            {
                if (s == null) continue;
                s.gameObject.SetActive(false);
                Destroy(s.gameObject);
            }
            BuildChapterScreen();
            BuildLevelScreen();
            BuildAchievementsScreen();
            BuildStatsScreen();
            BuildSettingsScreen();
            BuildShopScreen();
            BuildCodexScreen();

            switch (active)
            {
                case 1: ShowLevels(_selectedChapter); break;
                case 2: ShowAchievements(); break;
                case 3: ShowStats(); break;
                case 4: ShowSettings(); break;
                case 5: ShowShop(); break;
                case 6: ShowMissions(); break;
                case 7: ShowCodex(); break;
                default: ShowChapters(); break;
            }
        }

        public void HideAll()
        {
            _chapterScreen.gameObject.SetActive(false);
            _levelScreen.gameObject.SetActive(false);
            _achievementsScreen.gameObject.SetActive(false);
            _statsScreen.gameObject.SetActive(false);
            _settingsScreen.gameObject.SetActive(false);
            _shopScreen.gameObject.SetActive(false);
            if (_missionsScreen != null) _missionsScreen.gameObject.SetActive(false);
            if (_codexScreen != null) _codexScreen.gameObject.SetActive(false);
        }

        private void SetScreen(RectTransform screen)
        {
            _chapterScreen.gameObject.SetActive(screen == _chapterScreen);
            _levelScreen.gameObject.SetActive(screen == _levelScreen);
            _achievementsScreen.gameObject.SetActive(screen == _achievementsScreen);
            _statsScreen.gameObject.SetActive(screen == _statsScreen);
            _settingsScreen.gameObject.SetActive(screen == _settingsScreen);
            _shopScreen.gameObject.SetActive(screen == _shopScreen);
            if (_missionsScreen != null)
                _missionsScreen.gameObject.SetActive(screen == _missionsScreen);
            if (_codexScreen != null)
                _codexScreen.gameObject.SetActive(screen == _codexScreen);
            StartCoroutine(UIAnim.FadeIn(screen));
        }

        // ---------------------------------------------------------------
        // Ecran chapitres (menu principal)
        // ---------------------------------------------------------------

        private void BuildChapterScreen()
        {
            _chapterScreen = CreateScreen("ChapterScreen", Bg);

            var title = UiFactory.CreateText(_chapterScreen, "Title", "HELIX", 56,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(800f, 58f);

            var subtitle = UiFactory.CreateText(_chapterScreen, "Subtitle", "Decode the Genome", 20,
                TextAnchor.MiddleCenter, Txt2);
            var subRT = subtitle.rectTransform;
            subRT.anchorMin = subRT.anchorMax = subRT.pivot = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0f, -92f);
            subRT.sizeDelta = new Vector2(800f, 24f);

            // Stats en bas de l'ecran (sous la liste) : deux lignes espacees.
            _statsText = UiFactory.CreateText(_chapterScreen, "Stats", string.Empty, 18,
                TextAnchor.MiddleCenter, Txt2);
            var statsRT = _statsText.rectTransform;
            statsRT.anchorMin = statsRT.anchorMax = statsRT.pivot = new Vector2(0.5f, 0f);
            statsRT.anchoredPosition = new Vector2(0f, 26f);
            statsRT.sizeDelta = new Vector2(900f, 56f);

            // Decorations holographiques : grands cercles du UI pack en fond.
            AddDecoration(_chapterScreen, new Vector2(1f, 1f), new Vector2(-160f, 120f), 0.10f);
            AddDecoration(_chapterScreen, new Vector2(0f, 0f), new Vector2(140f, -100f), 0.08f);

            // Colonne de chapitres centree (marges largees -> cartes alignees).
            var (scroll, content) = CreateScrollArea(_chapterScreen, "ChapterScroll",
                new Vector2(200f, 140f), new Vector2(-200f, -160f));
            _chapterListContent = content;

            // Acces ecrans secondaires (haut droite).
            var achievementsBtn = UiFactory.CreateButton(_chapterScreen, "AchievementsButton", "Succès",
                ShowAchievements, new Vector2(150f, 48f), 19, UI.UITheme.ButtonRole.Secondary);
            var achRT = (RectTransform)achievementsBtn.transform;
            achRT.anchorMin = achRT.anchorMax = achRT.pivot = new Vector2(1f, 1f);
            achRT.anchoredPosition = new Vector2(-20f, -24f);

            var statsBtn = UiFactory.CreateButton(_chapterScreen, "StatsButton", "Statistiques",
                ShowStats, new Vector2(150f, 48f), 19, UI.UITheme.ButtonRole.Secondary);
            var stRT = (RectTransform)statsBtn.transform;
            stRT.anchorMin = stRT.anchorMax = stRT.pivot = new Vector2(1f, 1f);
            stRT.anchoredPosition = new Vector2(-190f, -24f);

            var settingsBtn = UiFactory.CreateButton(_chapterScreen, "SettingsButton", "Paramètres",
                ShowSettings, new Vector2(150f, 48f), 19, UI.UITheme.ButtonRole.Secondary);
            var setRT = (RectTransform)settingsBtn.transform;
            setRT.anchorMin = setRT.anchorMax = setRT.pivot = new Vector2(1f, 1f);
            setRT.anchoredPosition = new Vector2(-360f, -24f);

            // Boutique : sous le bouton Succès (colonne droite).
            var shopBtn = UiFactory.CreateButton(_chapterScreen, "ShopButton", "Boutique",
                ShowShop, new Vector2(150f, 48f), 19, UI.UITheme.ButtonRole.Secondary);
            var shopRT = (RectTransform)shopBtn.transform;
            shopRT.anchorMin = shopRT.anchorMax = shopRT.pivot = new Vector2(1f, 1f);
            shopRT.anchoredPosition = new Vector2(-20f, -84f);

            // Missions hebdomadaires : sous Boutique (colonne droite).
            var missionsBtn = UiFactory.CreateButton(_chapterScreen, "MissionsButton", "Missions",
                ShowMissions, new Vector2(150f, 48f), 19, UI.UITheme.ButtonRole.Secondary);
            var misRT = (RectTransform)missionsBtn.transform;
            misRT.anchorMin = misRT.anchorMax = misRT.pivot = new Vector2(1f, 1f);
            misRT.anchoredPosition = new Vector2(-20f, -144f);

            // Codex scientifique : sous Missions (colonne droite).
            var codexBtn = UiFactory.CreateButton(_chapterScreen, "CodexButton", "Codex",
                ShowCodex, new Vector2(150f, 48f), 19, UI.UITheme.ButtonRole.Secondary);
            var codRT = (RectTransform)codexBtn.transform;
            codRT.anchorMin = codRT.anchorMax = codRT.pivot = new Vector2(1f, 1f);
            codRT.anchoredPosition = new Vector2(-20f, -204f);

            // Bouton debug discret en bas a gauche.
            var debugBtn = UiFactory.CreateButton(_chapterScreen, "DebugButton", "Debug",
                ShowPasswordPopup, new Vector2(76f, 30f), 13, UI.UITheme.ButtonRole.Secondary);
            var dbgImg = debugBtn.GetComponent<Image>();
            dbgImg.color = new Color(dbgImg.color.r, dbgImg.color.g, dbgImg.color.b, 0.45f);
            var dbgRT = (RectTransform)debugBtn.transform;
            dbgRT.anchorMin = dbgRT.anchorMax = dbgRT.pivot = new Vector2(0f, 0f);
            dbgRT.anchoredPosition = new Vector2(16f, 16f);
        }

        /// <summary>Cercle decoratif semi-transparent (sprite du UI pack).</summary>
        private void AddDecoration(RectTransform parent, Vector2 anchor, Vector2 offset, float alpha)
        {
            var sprite = T != null ? T.circleDecoration : null;
            if (sprite == null) return;
            var img = UiFactory.CreateImage(parent, "Decoration", Color.white);
            img.sprite = sprite;
            img.color = new Color(Accent.r, Accent.g, Accent.b, alpha);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(420f, 420f);
        }

        private void RefreshChapterList()
        {
            ClearChildren(_chapterListContent);
            var d = _progress.Data;

            // Burst quand un nouveau chapitre vient d'etre debloque.
            int unlockedNow = 0;
            for (int i = 0; i < _progress.Chapters.Count; i++)
                if (_progress.Chapters.IsUnlocked(i, d)) unlockedNow++;
            if (_lastUnlockedChapterCount >= 0 && unlockedNow > _lastUnlockedChapterCount)
            {
                CelebrationFX.Burst(_chapterScreen, Vector2.zero, Ok, 48);
                AudioManager.Instance.Play(SfxId.ChapterPremium);
            }
            _lastUnlockedChapterCount = unlockedNow;

            _statsText.text =
                $"Niveaux terminés : {StatisticsManager.LevelsCompleted(d)}   •   " +
                $"Research Points : {_progress.ResearchPoints}\n" +
                $"Temps de jeu : {FormatTime(StatisticsManager.TotalPlaySeconds(d))}   •   " +
                $"Progression : {StatisticsManager.ProgressPercent(d, _progress.Chapters):0}%";

            // Carte "Defi Quotidien" en tete de liste, puis les chapitres.
            CreateChallengeCard();

            for (int i = 0; i < _progress.Chapters.Count; i++)
                CreateChapterButton(i);
        }

        /// <summary>
        /// Carte du defi quotidien : titre, description, progression n/10,
        /// recompense +100 RP et bouton [RECLAMER] quand l'objectif est atteint.
        /// Zones gauche/droite separees par des LayoutGroups (marges >= 20 px).
        /// </summary>
        private void CreateChallengeCard()
        {
            if (_challenge == null) return;

            var rt = UiFactory.CreateRect("DailyChallengeCard", _chapterListContent);
            rt.sizeDelta = new Vector2(0f, 132f);

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiFactory.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = new Color(Accent.r, Accent.g, Accent.b, 0.12f);

            // Barre accentuee a gauche.
            var bar = UiFactory.CreateImage(rt, "AccentBar", Accent);
            var barRT = bar.rectTransform;
            barRT.anchorMin = new Vector2(0f, 0.15f);
            barRT.anchorMax = new Vector2(0f, 0.85f);
            barRT.pivot = new Vector2(0f, 0.5f);
            barRT.anchoredPosition = new Vector2(10f, 0f);
            barRT.sizeDelta = new Vector2(6f, 0f);

            // ---- Zone gauche (x 0.06..0.48) : titre + description ----
            var left = UiFactory.CreateRect("LeftZone", rt);
            StretchZone(left, 0.06f, 0.48f);
            var leftLayout = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLayout.spacing = 8f;
            leftLayout.childAlignment = TextAnchor.MiddleLeft;
            leftLayout.childForceExpandWidth = true;
            leftLayout.childForceExpandHeight = false;
            leftLayout.childControlWidth = true;
            leftLayout.childControlHeight = false;
            leftLayout.padding = new RectOffset(8, 8, 0, 0);

            AddCardText(left, "ChallengeTitle", _challenge.Title, 24, Accent, 34f);
            AddCardText(left, "ChallengeDesc", _challenge.Description, 17, Txt2, 26f);

            // ---- Zone centrale (x 0.52..0.76) : progression + recompense ----
            var mid = UiFactory.CreateRect("MidZone", rt);
            StretchZone(mid, 0.52f, 0.76f);
            var midLayout = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            midLayout.spacing = 6f;
            midLayout.childAlignment = TextAnchor.MiddleCenter;
            midLayout.childForceExpandWidth = true;
            midLayout.childForceExpandHeight = false;
            midLayout.childControlWidth = true;
            midLayout.childControlHeight = false;

            AddCardText(mid, "ProgLabel", "PROGRESSION", 14, Txt2, 20f);
            AddCardText(mid, "ChallengeProgress",
                $"{_challenge.Progress} / {DailyChallengeManager.Target}", 32, Accent, 42f);
            AddCardText(mid, "RewardLabel", "RÉCOMPENSE", 14, Gold, 20f);
            AddCardText(mid, "ChallengeReward", $"+{_challenge.RewardRp} RP", 24, Gold, 32f);

            // ---- Zone action (x 0.82..0.97) : bouton ou statut ----
            var action = UiFactory.CreateRect("ActionZone", rt);
            action.anchorMin = new Vector2(0.82f, 0.5f);
            action.anchorMax = new Vector2(0.97f, 0.5f);
            action.pivot = new Vector2(0.5f, 0.5f);
            action.anchoredPosition = Vector2.zero;
            action.sizeDelta = new Vector2(0f, 76f);

            if (_challenge.HasPendingClaim)
            {
                var btn = UiFactory.CreateButton(action, "ChallengeClaim", "RÉCLAMER",
                    () =>
                    {
                        if (_challenge.Claim() > 0)
                        {
                            AudioManager.Instance.Play(SfxId.RewardSmall);
                            RefreshChapterList();
                        }
                    },
                    new Vector2(0f, 58f), 19, UI.UITheme.ButtonRole.Primary);
                var bRT = (RectTransform)btn.transform;
                bRT.anchorMin = new Vector2(0f, 0.5f);
                bRT.anchorMax = new Vector2(1f, 0.5f);
                bRT.pivot = new Vector2(0.5f, 0.5f);
                bRT.anchoredPosition = Vector2.zero;
                bRT.sizeDelta = new Vector2(0f, 58f);
            }
            else
            {
                string status = _challenge.IsComplete ? "RÉCLAMÉ ✓" : "EN COURS";
                Color statusColor = _challenge.IsComplete ? Ok : Txt2;
                var st = UiFactory.CreateText(action, "ChallengeStatus", status, 17,
                    TextAnchor.MiddleCenter, statusColor);
                var sRT = st.rectTransform;
                sRT.anchorMin = sRT.anchorMax = sRT.pivot = new Vector2(0.5f, 0.5f);
                sRT.anchoredPosition = Vector2.zero;
                sRT.sizeDelta = new Vector2(0f, 40f);
            }
        }

        /// <summary>Texte enfant d'une zone a LayoutGroup : hauteur fixe, largeur geree.</summary>
        private static Text AddCardText(RectTransform zone, string name, string content,
            int fontSize, Color color, float height)
        {
            var t = UiFactory.CreateText(zone, name, content, fontSize,
                TextAnchor.MiddleLeft, color);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, height);
            return t;
        }

        /// <summary>Zone interne pleine hauteur, ancree horizontalement.</summary>
        private static void StretchZone(RectTransform rt, float xMin, float xMax)
        {
            rt.anchorMin = new Vector2(xMin, 0f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void CreateChapterButton(int chapterIndex)
        {
            var ch = _progress.Chapters[chapterIndex];
            bool unlocked = _progress.Chapters.IsUnlocked(chapterIndex, _progress.Data);
            int done = _progress.Chapters.LevelsCompletedIn(chapterIndex, _progress.Data);
            int size = _progress.Chapters.ChapterSize(chapterIndex);

            var rt = UiFactory.CreateRect($"Chapter_{chapterIndex}", _chapterListContent);
            rt.sizeDelta = new Vector2(0f, 96f);

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = unlocked ? Panel : new Color(0.05f, 0.07f, 0.12f, 0.7f);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = unlocked;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            button.colors = colors;
            int idx = chapterIndex;
            button.onClick.AddListener(() => { AudioManager.Instance.Play(SfxId.UiClick); ShowLevels(idx); });

            var nameText = UiFactory.CreateText(rt, "Name", $"{ch.chapterId} — {ch.displayName}", 26,
                TextAnchor.MiddleLeft, unlocked ? Txt : Txt2);
            var nameRT = nameText.rectTransform;
            nameRT.anchorMin = new Vector2(0f, 0.52f);
            nameRT.anchorMax = new Vector2(0.7f, 0.98f);
            nameRT.offsetMin = new Vector2(30f, 0f);
            nameRT.offsetMax = Vector2.zero;

            string status = unlocked ? $"{done}/{size} niveaux" : "Verrouillé";
            var infoText = UiFactory.CreateText(rt, "Info", status, 20,
                TextAnchor.MiddleRight, unlocked ? Ok : Danger);
            var infoRT = infoText.rectTransform;
            infoRT.anchorMin = new Vector2(0.7f, 0.52f);
            infoRT.anchorMax = new Vector2(1f, 0.98f);
            infoRT.offsetMin = Vector2.zero;
            infoRT.offsetMax = new Vector2(-30f, 0f);
        }

        // ---------------------------------------------------------------
        // Ecran niveaux
        // ---------------------------------------------------------------

        private void BuildLevelScreen()
        {
            _levelScreen = CreateScreen("LevelScreen", Bg);

            _levelScreenTitle = UiFactory.CreateText(_levelScreen, "Title", string.Empty, 34,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = _levelScreenTitle.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(800f, 56f);

            var back = UiFactory.CreateButton(_levelScreen, "BackButton", "< Chapitres",
                ShowChapters, new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            var (scroll, content) = CreateScrollArea(_levelScreen, "LevelScroll",
                new Vector2(200f, 140f), new Vector2(-200f, -100f));
            _levelListContent = content;
        }

        private void RefreshLevelList()
        {
            ClearChildren(_levelListContent);
            if (_selectedChapter < 0) return;

            var ch = _progress.Chapters[_selectedChapter];
            _levelScreenTitle.text = $"{ch.chapterId} — {ch.displayName}";

            for (int level = ch.firstLevel; level <= ch.lastLevel; level++)
                CreateLevelButton(level);
        }

        private void CreateLevelButton(int level)
        {
            int levelIndex = level - 1; // ADN-001 = index 0
            bool unlocked = _progress.IsLevelUnlocked(levelIndex);
            bool completed = _progress.Save.IsCompleted(levelIndex);

            string label = $"Niveau {level}" + (completed ? "  —  terminé" : string.Empty);
            var btn = UiFactory.CreateButton(_levelListContent, $"Level_{level}", label,
                () => TryPlayLevel(levelIndex), new Vector2(0f, 60f), 22,
                completed ? UI.UITheme.ButtonRole.Accent : UI.UITheme.ButtonRole.Primary);
            btn.interactable = unlocked;
        }

        // ---------------------------------------------------------------
        // Ecran succès
        // ---------------------------------------------------------------

        private void BuildAchievementsScreen()
        {
            _achievementsScreen = CreateScreen("AchievementsScreen", Bg);

            var title = UiFactory.CreateText(_achievementsScreen, "Title", "Succès", 34,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(800f, 56f);

            var back = UiFactory.CreateButton(_achievementsScreen, "BackButton", "< Chapitres",
                ShowChapters, new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            var (scroll, content) = CreateScrollArea(_achievementsScreen, "AchievementScroll",
                new Vector2(200f, 140f), new Vector2(-200f, -100f));
            _achievementListContent = content;
        }

        private void RefreshAchievementList()
        {
            ClearChildren(_achievementListContent);
            var data = _progress.Data;

            foreach (var def in _progress.Achievements.All)
                CreateAchievementRow(def, data);
        }

        private void CreateAchievementRow(AchievementDefinition def, PlayerProgressData data)
        {
            bool unlocked = _progress.Achievements.IsUnlocked(def.id, data);
            var (current, target) = _progress.Achievements.GetProgress(def, data);

            var rt = UiFactory.CreateRect($"Ach_{def.id}", _achievementListContent);
            rt.sizeDelta = new Vector2(0f, 104f);

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = unlocked ? Panel : new Color(0.05f, 0.07f, 0.12f, 0.7f);

            var icon = UiFactory.CreateText(rt, "Icon", def.icon, 32,
                TextAnchor.MiddleCenter, unlocked ? Gold : Txt2);
            var iconRT = icon.rectTransform;
            iconRT.anchorMin = new Vector2(0f, 0.5f);
            iconRT.anchorMax = new Vector2(0.12f, 0.5f);
            iconRT.pivot = new Vector2(0.5f, 0.5f);
            iconRT.anchoredPosition = Vector2.zero;
            iconRT.sizeDelta = new Vector2(0f, 56f);

            var nameText = UiFactory.CreateText(rt, "Name", def.displayName, 23,
                TextAnchor.MiddleLeft, unlocked ? Txt : Txt2);
            var nameRT = nameText.rectTransform;
            nameRT.anchorMin = new Vector2(0.14f, 0.54f);
            nameRT.anchorMax = new Vector2(0.78f, 0.98f);
            nameRT.offsetMin = Vector2.zero;
            nameRT.offsetMax = Vector2.zero;

            var descText = UiFactory.CreateText(rt, "Desc", def.description, 17,
                TextAnchor.MiddleLeft, unlocked ? Txt2 : new Color(0.45f, 0.48f, 0.55f));
            var descRT = descText.rectTransform;
            descRT.anchorMin = new Vector2(0.14f, 0.04f);
            descRT.anchorMax = new Vector2(0.78f, 0.52f);
            descRT.offsetMin = Vector2.zero;
            descRT.offsetMax = Vector2.zero;

            string progress = unlocked
                ? "Débloqué"
                : target > 0 ? $"{current}/{target}" : "—";
            var progText = UiFactory.CreateText(rt, "Progress", progress, 19,
                TextAnchor.MiddleRight, unlocked ? Ok : Txt2);
            var progRT = progText.rectTransform;
            progRT.anchorMin = new Vector2(0.8f, 0.5f);
            progRT.anchorMax = new Vector2(1f, 0.5f);
            progRT.pivot = new Vector2(0.5f, 0.5f);
            progRT.anchoredPosition = Vector2.zero;
            progRT.sizeDelta = new Vector2(0f, 48f);
        }

        // ---------------------------------------------------------------
        // Ecran statistiques (sections visuelles)
        // ---------------------------------------------------------------

        private void BuildStatsScreen()
        {
            _statsScreen = CreateScreen("StatsScreen", Bg);

            var title = UiFactory.CreateText(_statsScreen, "Title", "Statistiques", 34,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(800f, 56f);

            var back = UiFactory.CreateButton(_statsScreen, "BackButton", "< Chapitres",
                ShowChapters, new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            // CreateScrollArea fournit deja VerticalLayoutGroup + ContentSizeFitter.
            CreateScrollArea(_statsScreen, "StatsScroll",
                new Vector2(200f, 140f), new Vector2(-200f, -100f));
        }

        private void RefreshStatsScreen()
        {
            var content = _statsScreen.Find("StatsScroll/Viewport/Content");
            if (content == null) return;
            ClearChildren((RectTransform)content);

            var d = _progress.Data;
            var s = d.stats;
            int chaptersUnlocked = 0;
            for (int i = 0; i < _progress.Chapters.Count; i++)
                if (_progress.Chapters.IsUnlocked(i, d)) chaptersUnlocked++;

            AddStatsSection((RectTransform)content, "PROGRESSION", Accent,
                $"Niveau maximum atteint : {StatisticsManager.HighestLevelReached(d)}\n" +
                $"Chapitres débloqués : {chaptersUnlocked} / {_progress.Chapters.Count}\n" +
                $"Research Points : {_progress.ResearchPoints}");

            AddStatsSection((RectTransform)content, "PERFORMANCE", Ok,
                $"Niveaux terminés : {StatisticsManager.LevelsCompleted(d)}\n" +
                $"Taux de réussite : {StatisticsManager.SuccessRate(d) * 100f:0}%\n" +
                $"Meilleure série : {s.bestWinStreak}\n" +
                $"Série actuelle : {s.currentWinStreak}");

            AddStatsSection((RectTransform)content, "TEMPS DE JEU", Accent2,
                $"Temps total : {FormatTime(StatisticsManager.TotalPlaySeconds(d))}\n" +
                $"Temps moyen par puzzle : {FormatTime(StatisticsManager.AverageSecondsPerPuzzle(d))}");

            AddStatsSection((RectTransform)content, "ADN", Gold,
                $"Liaisons ADN résolues : {s.dnaLinksResolved}\n" +
                $"Puzzles résolus : {s.puzzlesSolved}\n" +
                $"Puzzles générés : {s.puzzlesGenerated}\n" +
                $"Échecs : {s.totalFailures}\n" +
                $"Niveaux Expert réussis : {s.expertLevelsCompleted}\n" +
                $"Rejouages : {s.levelRestarts}");

            AddStatsSection((RectTransform)content, "RÉCOMPENSES QUOTIDIENNES", Ok,
                $"Récompenses récupérées : {s.dailyRewardsClaimed}\n" +
                $"Plus longue série : {s.bestLoginStreak} jour{(s.bestLoginStreak > 1 ? "s" : string.Empty)}\n" +
                $"Série actuelle : {d.loginStreak} jour{(d.loginStreak > 1 ? "s" : string.Empty)}\n" +
                $"Total gagné : {d.dailyRewardsRpTotal} RP");

            AddStatsSection((RectTransform)content, "DÉFI QUOTIDIEN", Accent,
                $"Défis terminés : {s.dailyChallengesCompleted}\n" +
                $"Meilleure série : {s.dailyChallengeBestStreak} jour{(s.dailyChallengeBestStreak > 1 ? "s" : string.Empty)}\n" +
                $"Série actuelle : {d.dailyChallengeStreak} jour{(d.dailyChallengeStreak > 1 ? "s" : string.Empty)}\n" +
                $"Total gagné : {d.dailyChallengeRpTotal} RP");

            AddStatsSection((RectTransform)content, "MISSIONS HEBDOMADAIRES", Gold,
                $"Semaine : {(_weekly != null ? _weekly.WeekLabel : d.weeklyMissionsWeekStart)}\n" +
                $"Missions terminées : {d.weeklyMissionsCompletedTotal}\n" +
                $"RP gagnés : {d.weeklyMissionRpTotal}\n" +
                $"Meilleure semaine : {d.weeklyMissionBestWeek} mission{(d.weeklyMissionBestWeek > 1 ? "s" : string.Empty)}");

            int quizDone = _quiz != null ? _quiz.TotalQuizzesCompleted : 0;
            int quizAvg = _quiz != null ? _quiz.AverageBestPercent : -1;
            var quizLines = new List<string>
            {
                $"Quiz terminés : {quizDone}",
                $"Score moyen : {(quizAvg >= 0 ? quizAvg + " %" : "—")}",
                $"Quiz réussis à 100 % : {d.quizPerfectCount}",
                $"RP gagnés (quiz) : {d.quizRpTotal}"
            };
            if (_quiz != null && _codex != null)
                foreach (var e in _codex.Entries)
                {
                    if (e == null) continue;
                    int best = _quiz.BestPercentForEntry(e.id);
                    quizLines.Add($"{e.title} : {(best >= 0 ? best + " %" : "—")}");
                }
            AddStatsSection((RectTransform)content, "QUIZ DU CODEX", Accent2,
                string.Join("\n", quizLines));

            var energyLines = new List<string>
            {
                $"Énergie actuelle : {(_energy != null ? _energy.Current : d.energy)}/{EnergyManager.MaxEnergy}",
                $"Total consommée : {d.energyConsumedTotal}",
                $"Total récupérée : {d.energyRecoveredTotal}",
                $"Récupérée via quiz : {d.energyQuizTotal}"
            };
            AddStatsSection((RectTransform)content, "ÉNERGIE SCIENTIFIQUE", Accent2,
                string.Join("\n", energyLines));

            int arnQuizDone = 0;
            foreach (var r in d.quizRecords)
                if (r.quizId != null && r.quizId.StartsWith("arn:"))
                    arnQuizDone += r.timesCompleted;
            var rnaLines = new List<string>
            {
                $"Puzzles ARN terminés : {d.rnaLevelsCompleted}",
                $"Quiz ARN terminés : {arnQuizDone}"
            };
            AddStatsSection((RectTransform)content, "MODE ARN", Accent2,
                string.Join("\n", rnaLines));
        }

        /// <summary>Panneau de section : en-tete colore + corps de texte.</summary>
        private void AddStatsSection(RectTransform parent, string header, Color headerColor, string body)
        {
            int lineCount = body.Split('\n').Length;
            float height = 56f + lineCount * 30f;

            var panel = UiFactory.CreateRect($"Section_{header}", parent);
            panel.sizeDelta = new Vector2(0f, height);
            var bg = panel.gameObject.AddComponent<Image>();
            bg.sprite = UiFactory.GetRoundedSprite();
            bg.type = Image.Type.Sliced;
            bg.color = Panel;

            var head = UiFactory.CreateText(panel, "Header", header, 20,
                TextAnchor.MiddleLeft, headerColor, title: true);
            var headRT = head.rectTransform;
            headRT.anchorMin = new Vector2(0f, 1f);
            headRT.anchorMax = new Vector2(1f, 1f);
            headRT.pivot = new Vector2(0.5f, 1f);
            headRT.offsetMin = new Vector2(24f, -48f);
            headRT.offsetMax = new Vector2(-24f, -8f);

            var bodyText = UiFactory.CreateText(panel, "Body", body, 19,
                TextAnchor.UpperLeft, Txt);
            var bodyRT = bodyText.rectTransform;
            bodyRT.anchorMin = new Vector2(0f, 0f);
            bodyRT.anchorMax = new Vector2(1f, 1f);
            bodyRT.offsetMin = new Vector2(24f, 10f);
            bodyRT.offsetMax = new Vector2(-24f, -52f);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // ---------------------------------------------------------------
        // Ecran Boutique (themes cosmetiques)
        // ---------------------------------------------------------------

        private void BuildShopScreen()
        {
            _shopScreen = CreateScreen("ShopScreen", Bg);

            var title = UiFactory.CreateText(_shopScreen, "Title", "Boutique", 34,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(800f, 56f);

            _shopBalanceText = UiFactory.CreateText(_shopScreen, "Balance", string.Empty, 20,
                TextAnchor.MiddleCenter, Gold);
            var balRT = _shopBalanceText.rectTransform;
            balRT.anchorMin = balRT.anchorMax = balRT.pivot = new Vector2(0.5f, 1f);
            balRT.anchoredPosition = new Vector2(0f, -100f);
            balRT.sizeDelta = new Vector2(800f, 34f);

            // Onglets boutique : Themes / Energie / Effets / Apparences.
            _shopTab = 0;
            string[] tabNames = { "Thèmes", "Énergie", "Effets", "Apparences" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                int t = i;
                var tab = UiFactory.CreateButton(_shopScreen, $"ShopTab_{i}", tabNames[i],
                    () => { _shopTab = t; RefreshShopScreen(); },
                    new Vector2(160f, 40f), 17, UI.UITheme.ButtonRole.Secondary, SfxId.UiClick);
                var trt = (RectTransform)tab.transform;
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 1f);
                trt.anchoredPosition = new Vector2((i - 1.5f) * 175f, -146f);
            }

            var back = UiFactory.CreateButton(_shopScreen, "BackButton", "< Chapitres",
                ShowChapters, new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            var (scroll, content) = CreateScrollArea(_shopScreen, "ShopScroll",
                new Vector2(200f, 150f), new Vector2(-200f, -205f));
            _shopListContent = content;
        }

        private void RefreshShopScreen()
        {
            if (_shopBalanceText != null)
                _shopBalanceText.text = $"Research Points : {_progress.ResearchPoints}";

            if (_shopListContent == null) return;
            ClearChildren(_shopListContent);
            switch (_shopTab)
            {
                case 1: BuildEnergyTab(); break;
                case 2: BuildCosmeticTab(true); break;
                case 3: BuildCosmeticTab(false); break;
                default:
                    if (_themes != null)
                        foreach (var theme in _themes.Themes)
                            CreateThemeCard(theme);
                    break;
            }
        }

        /// <summary>Onglet Energie : +1 (100 RP), +3 (250 RP), recharge (500 RP).</summary>
        private void BuildEnergyTab()
        {
            if (_energy == null) return;
            int cur = _energy.Current;
            string status = $"Énergie : {cur}/{EnergyManager.MaxEnergy}";
            Color sc = cur <= 0 ? new Color(0.95f, 0.45f, 0.55f) : Txt2;
            bool full = cur >= EnergyManager.MaxEnergy;

            CreateShopCard("energy-plus1", "ÉNERGIE +1",
                "Ajoute une énergie immédiatement (plafond 3).", status, sc,
                "Acheter — 100 RP",
                () => { _energy.BuyOne(); RefreshShopScreen(); }, !full);
            CreateShopCard("energy-plus3", "ÉNERGIE +3",
                "Ajoute jusqu'à 3 énergies (plafond 3).", status, sc,
                "Acheter — 250 RP",
                () => { _energy.BuyThree(); RefreshShopScreen(); }, !full);
            CreateShopCard("energy-full", "RECHARGE COMPLÈTE",
                "Remet l'énergie au maximum immédiatement.", status, sc,
                "Acheter — 500 RP",
                () => { _energy.ShopRefill(); RefreshShopScreen(); }, !full);
        }

        /// <summary>Onglets Effets / Apparences : catalogue CosmeticManager.</summary>
        private void BuildCosmeticTab(bool effects)
        {
            if (_cosmetics == null) return;
            foreach (var item in _cosmetics.OfKind(effects))
            {
                var captured = item;
                bool owned = _cosmetics.IsOwned(captured);
                bool equipped = _cosmetics.IsEquipped(captured);
                string status = equipped ? "Équipé" : owned ? "Possédé" : captured.IsFree ? "Gratuit" : $"{captured.price} RP";
                Color sc = equipped ? Ok : owned ? Txt2 : Gold;
                string btn = equipped ? "Équipé" : owned || captured.IsFree ? "Équiper" : $"Acheter — {captured.price} RP";
                CreateShopCard($"cos_{captured.id}", captured.displayName, captured.description,
                    status, sc, btn,
                    () =>
                    {
                        if (!_cosmetics.IsOwned(captured)) _cosmetics.Buy(captured);
                        else _cosmetics.Equip(captured);
                        RefreshShopScreen();
                    },
                    !equipped);
            }
        }

        /// <summary>Carte boutique générique : nom + description + statut + bouton action.</summary>
        private void CreateShopCard(string id, string name, string desc, string status,
            Color statusColor, string buttonLabel, UnityEngine.Events.UnityAction onClick, bool interactable)
        {
            var rt = UiFactory.CreateRect($"Shop_{id}", _shopListContent);
            rt.sizeDelta = new Vector2(0f, 110f);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = Panel;

            var nameText = UiFactory.CreateText(rt, "Name", name, 22,
                TextAnchor.MiddleLeft, Txt, title: true);
            var nrt = nameText.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0.62f); nrt.anchorMax = new Vector2(0.74f, 1f);
            nrt.offsetMin = new Vector2(20f, 0f); nrt.offsetMax = new Vector2(-190f, -6f);

            var descText = UiFactory.CreateText(rt, "Desc", desc, 15,
                TextAnchor.UpperLeft, Txt2);
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var drt = descText.rectTransform;
            drt.anchorMin = new Vector2(0f, 0.30f); drt.anchorMax = new Vector2(0.74f, 0.62f);
            drt.offsetMin = new Vector2(20f, 0f); drt.offsetMax = new Vector2(-190f, 0f);

            var statusText = UiFactory.CreateText(rt, "Status", status, 15,
                TextAnchor.MiddleLeft, statusColor);
            var srt = statusText.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(0.74f, 0.30f);
            srt.offsetMin = new Vector2(20f, 0f); srt.offsetMax = new Vector2(-190f, 0f);

            var btn = UiFactory.CreateButton(rt, "Action", buttonLabel, onClick,
                new Vector2(0f, 0f), 17, UI.UITheme.ButtonRole.Primary, SfxId.UiClick);
            btn.interactable = interactable;
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = new Vector2(0.76f, 0.5f); brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-14f, 0f);
            brt.sizeDelta = new Vector2(170f, 60f);
        }

        /// <summary>Carte boutique : aperçu couleurs + nom + description + prix + action.</summary>
        private void CreateThemeCard(ThemeData theme)
        {
            var rt = UiFactory.CreateRect($"Theme_{theme.id}", _shopListContent);
            rt.sizeDelta = new Vector2(0f, 176f);

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = Panel;

            bool owned = _themes.IsOwned(theme);
            bool equipped = _themes.Equipped == theme;

            // ---- Apercu visuel : panneau teinte + 3 echantillons ----
            var preview = UiFactory.CreateRect("Preview", rt);
            preview.anchorMin = new Vector2(0f, 0f);
            preview.anchorMax = new Vector2(0f, 1f);
            preview.pivot = new Vector2(0f, 0.5f);
            preview.offsetMin = new Vector2(14f, 14f);
            preview.offsetMax = new Vector2(164f, -14f);

            var prevBg = UiFactory.CreateImage(preview, "Bg", theme.backgroundColor);
            prevBg.sprite = UiFactory.GetRoundedSprite();
            prevBg.type = Image.Type.Sliced;
            prevBg.rectTransform.anchorMin = Vector2.zero;
            prevBg.rectTransform.anchorMax = Vector2.one;
            prevBg.rectTransform.offsetMin = Vector2.zero;
            prevBg.rectTransform.offsetMax = Vector2.zero;

            Color[] swatches = { theme.primaryColor, theme.secondaryColor, theme.accentColor };
            for (int i = 0; i < swatches.Length; i++)
            {
                var sw = UiFactory.CreateImage(preview, $"Swatch_{i}", swatches[i]);
                sw.sprite = UiFactory.GetRoundedSprite();
                sw.type = Image.Type.Sliced;
                var swRT = sw.rectTransform;
                swRT.anchorMin = new Vector2(0.5f, 1f);
                swRT.anchorMax = new Vector2(0.5f, 1f);
                swRT.pivot = new Vector2(0.5f, 1f);
                swRT.anchoredPosition = new Vector2((i - 1f) * 34f, -12f);
                swRT.sizeDelta = new Vector2(26f, 26f);
            }

            // ---- Textes (zone mediane, le bouton occupe la colonne de droite) ----
            var nameText = UiFactory.CreateText(rt, "Name", theme.displayName, 24,
                TextAnchor.MiddleLeft, Txt, title: true);
            var nameRT = nameText.rectTransform;
            nameRT.anchorMin = new Vector2(0f, 0.55f);
            nameRT.anchorMax = new Vector2(0.78f, 1f);
            nameRT.offsetMin = new Vector2(180f, 0f);
            nameRT.offsetMax = new Vector2(-200f, -8f);

            var descText = UiFactory.CreateText(rt, "Desc", theme.description, 16,
                TextAnchor.UpperLeft, Txt2);
            var descRT = descText.rectTransform;
            descRT.anchorMin = new Vector2(0f, 0.24f);
            descRT.anchorMax = new Vector2(0.78f, 0.56f);
            descRT.offsetMin = new Vector2(180f, 0f);
            descRT.offsetMax = new Vector2(-200f, 0f);
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.verticalOverflow = VerticalWrapMode.Truncate;

            string status = equipped ? "Équipé"
                : owned ? "Possédé"
                : theme.IsFree ? "Gratuit"
                : $"{theme.price} Research Points";
            var statusText = UiFactory.CreateText(rt, "Status", status, 16,
                TextAnchor.MiddleLeft,
                equipped ? Ok : owned ? Txt2 : Gold);
            var stRT = statusText.rectTransform;
            stRT.anchorMin = new Vector2(0f, 0.02f);
            stRT.anchorMax = new Vector2(0.78f, 0.22f);
            stRT.offsetMin = new Vector2(180f, 0f);
            stRT.offsetMax = new Vector2(-200f, 0f);

            // ---- Bouton d'action ----
            ThemeData captured = theme;
            if (equipped)
            {
                var btn = UiFactory.CreateButton(rt, "Action", "Équipé",
                    () => { }, new Vector2(0f, 0f), 18, UI.UITheme.ButtonRole.Accent);
                btn.interactable = false;
                PositionCardButton(btn, rt);
            }
            else if (owned)
            {
                var btn = UiFactory.CreateButton(rt, "Action", "Équiper",
                    () => _themes.Equip(captured), new Vector2(0f, 0f), 18,
                    UI.UITheme.ButtonRole.Primary);
                PositionCardButton(btn, rt);
            }
            else
            {
                string label = theme.IsFree ? "Obtenir" : $"Acheter — {theme.price} RP";
                var btn = UiFactory.CreateButton(rt, "Action", label,
                    () => { if (_themes.Buy(captured)) RefreshShopScreen(); },
                    new Vector2(0f, 0f), 17, UI.UITheme.ButtonRole.Secondary);
                PositionCardButton(btn, rt);
            }
        }

        /// <summary>Positionne le bouton d'action en colonne fixe a droite de la carte.</summary>
        private static void PositionCardButton(Button btn, RectTransform card)
        {
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-14f, 0f);
            rt.sizeDelta = new Vector2(180f, 64f);
        }

        // ---------------------------------------------------------------
        // Ecran Missions hebdomadaires
        // ---------------------------------------------------------------

        private void BuildMissionsScreen()
        {
            _missionsScreen = CreateScreen("MissionsScreen", Bg);

            var title = UiFactory.CreateText(_missionsScreen, "Title", "MISSIONS HEBDOMADAIRES", 30,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -26f);
            titleRT.sizeDelta = new Vector2(900f, 50f);

            _missionsWeekText = UiFactory.CreateText(_missionsScreen, "Week", string.Empty, 18,
                TextAnchor.MiddleCenter, Gold);
            var weekRT = _missionsWeekText.rectTransform;
            weekRT.anchorMin = weekRT.anchorMax = weekRT.pivot = new Vector2(0.5f, 1f);
            weekRT.anchoredPosition = new Vector2(0f, -80f);
            weekRT.sizeDelta = new Vector2(800f, 30f);

            var back = UiFactory.CreateButton(_missionsScreen, "BackButton", "< Chapitres",
                ShowChapters, new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            var (scroll, content) = CreateScrollArea(_missionsScreen, "MissionsScroll",
                new Vector2(200f, 140f), new Vector2(-200f, -120f));
            _missionsContent = content;
        }

        // ---------------------------------------------------------------
        // Ecran Codex Scientifique
        // ---------------------------------------------------------------

        private void BuildCodexScreen()
        {
            _codexScreen = CreateScreen("CodexScreen", Bg);

            var title = UiFactory.CreateText(_codexScreen, "Title", "CODEX SCIENTIFIQUE", 30,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -26f);
            titleRT.sizeDelta = new Vector2(900f, 50f);

            var count = UiFactory.CreateText(_codexScreen, "Count", string.Empty, 18,
                TextAnchor.MiddleCenter, Gold);
            var countRT = count.rectTransform;
            countRT.anchorMin = countRT.anchorMax = countRT.pivot = new Vector2(0.5f, 1f);
            countRT.anchoredPosition = new Vector2(0f, -80f);
            countRT.sizeDelta = new Vector2(800f, 30f);
            count.text = _codex != null
                ? $"Fiches debloquees : {_codex.UnlockedCount} / {_codex.Entries.Count}"
                : string.Empty;

            var back = UiFactory.CreateButton(_codexScreen, "BackButton", "< Chapitres",
                () => { Debug.Log("Codex closed"); ShowChapters(); },
                new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            // Zone de contenu : liste a gauche, detail a droite (CodexUI).
            var area = UiFactory.CreateRect("CodexArea", _codexScreen);
            area.anchorMin = new Vector2(0f, 0f);
            area.anchorMax = new Vector2(1f, 1f);
            area.offsetMin = new Vector2(24f, 16f);
            area.offsetMax = new Vector2(-24f, -110f);

            _codexUI = new CodexUI(_codex);
            try
            {
                _codexUI.Build(area);
            }
            catch (Exception e)
            {
                Debug.LogError("CodexUI.Build a echoue : " + e);
            }
        }

        /// <summary>Nouvelle fiche debloquee : met a jour le compteur et l'ecran si visible.</summary>
        private void OnCodexChanged()
        {
            var countText = _codexScreen != null
                ? _codexScreen.Find("Count")?.GetComponent<Text>() : null;
            if (countText != null && _codex != null)
                countText.text = $"Fiches debloquees : {_codex.UnlockedCount} / {_codex.Entries.Count}";
            if (_codexScreen != null && _codexScreen.gameObject.activeSelf)
                _codexUI?.Refresh();
        }

        private void RefreshMissionsScreen()
        {
            if (_missionsScreen == null) return;
            _weekly?.EnsureWeek();
            if (_missionsWeekText != null && _weekly != null)
                _missionsWeekText.text = _weekly.WeekLabel;
            if (_missionsContent == null || _weekly == null) return;
            ClearChildren(_missionsContent);
            for (int i = 0; i < _weekly.Missions.Count; i++)
                CreateMissionCard(i);
        }

        /// <summary>
        /// Carte mission : titre + description (gauche), progression + barre
        /// (centre), recompense + action (droite).
        /// </summary>
        private void CreateMissionCard(int index)
        {
            var m = _weekly.Mission(index);
            int progress = _weekly.GetProgress(index);
            bool complete = _weekly.IsComplete(index);
            bool claimed = _weekly.IsClaimed(index);
            float pct = m.target > 0 ? Mathf.Clamp01((float)progress / m.target) : 0f;

            var rt = UiFactory.CreateRect($"Mission_{m.id}", _missionsContent);
            rt.sizeDelta = new Vector2(0f, 132f);

            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = claimed ? new Color(Ok.r, Ok.g, Ok.b, 0.10f) : Panel;

            // ---- Gauche : titre + description ----
            var left = UiFactory.CreateRect("LeftZone", rt);
            StretchZone(left, 0.05f, 0.50f);
            var leftLayout = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLayout.spacing = 8f;
            leftLayout.childAlignment = TextAnchor.MiddleLeft;
            leftLayout.childForceExpandWidth = true;
            leftLayout.childForceExpandHeight = false;
            leftLayout.childControlWidth = true;
            leftLayout.childControlHeight = false;
            leftLayout.padding = new RectOffset(10, 10, 0, 0);

            AddCardText(left, "MissionTitle", m.title, 22, Accent, 32f);
            AddCardText(left, "MissionDesc", m.description, 16, Txt2, 26f);

            // ---- Centre : progression + barre ----
            var mid = UiFactory.CreateRect("MidZone", rt);
            StretchZone(mid, 0.54f, 0.78f);
            var midLayout = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            midLayout.spacing = 6f;
            midLayout.childAlignment = TextAnchor.MiddleCenter;
            midLayout.childForceExpandWidth = true;
            midLayout.childForceExpandHeight = false;
            midLayout.childControlWidth = true;
            midLayout.childControlHeight = false;

            AddCardText(mid, "ProgLabel", "PROGRESSION", 13, Txt2, 20f);
            AddCardText(mid, "MissionProgress", $"{progress} / {m.target}", 28,
                complete && !claimed ? Gold : Accent, 38f);

            // Barre de progression sous le texte (ancree en bas de la carte).
            var barBg = UiFactory.CreateImage(rt, "ProgressBarBg",
                new Color(Txt2.r, Txt2.g, Txt2.b, 0.18f));
            var barBgRT = barBg.rectTransform;
            barBgRT.anchorMin = new Vector2(0.54f, 0.10f);
            barBgRT.anchorMax = new Vector2(0.78f, 0.24f);
            barBgRT.offsetMin = Vector2.zero;
            barBgRT.offsetMax = Vector2.zero;

            var barFill = UiFactory.CreateImage(barBgRT, "Fill",
                claimed ? Ok : (complete ? Gold : Accent));
            var fillRT = barFill.rectTransform;
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = new Vector2(pct, 1f);
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;

            // ---- Droite : recompense + action ----
            var right = UiFactory.CreateRect("RightZone", rt);
            right.anchorMin = new Vector2(0.83f, 0f);
            right.anchorMax = new Vector2(0.98f, 1f);
            right.offsetMin = Vector2.zero;
            right.offsetMax = Vector2.zero;
            var rightLayout = right.gameObject.AddComponent<VerticalLayoutGroup>();
            rightLayout.spacing = 10f;
            rightLayout.childAlignment = TextAnchor.MiddleCenter;
            rightLayout.childForceExpandWidth = true;
            rightLayout.childForceExpandHeight = false;
            rightLayout.childControlWidth = true;
            rightLayout.childControlHeight = false;
            rightLayout.padding = new RectOffset(6, 6, 0, 0);

            AddCardText(right, "RewardLabel", "RÉCOMPENSE", 13, Gold, 20f);
            AddCardText(right, "MissionReward", m.reward.Label, 20, Gold, 30f);

            int captured = index;
            if (claimed)
            {
                AddCardText(right, "MissionStatus", "RÉCLAMÉ ✓", 17, Ok, 30f);
            }
            else if (complete)
            {
                var btn = UiFactory.CreateButton(right, "MissionClaim", "RÉCLAMER",
                    () =>
                    {
                        if (_weekly != null && _weekly.Claim(captured))
                        {
                            AudioManager.Instance.Play(SfxId.RewardSmall);
                            RefreshMissionsScreen();
                        }
                    },
                    new Vector2(0f, 46f), 18, UI.UITheme.ButtonRole.Primary);
                var bRT = (RectTransform)btn.transform;
                bRT.sizeDelta = new Vector2(0f, 46f);
            }
            else
            {
                AddCardText(right, "MissionStatus", "EN COURS", 15, Txt2, 26f);
            }
        }

        // ---------------------------------------------------------------
        // Ecran Parametres audio
        // ---------------------------------------------------------------

        private void BuildSettingsScreen()
        {
            _settingsScreen = CreateScreen("SettingsScreen", Bg);

            var title = UiFactory.CreateText(_settingsScreen, "Title", "Paramètres", 34,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(800f, 56f);

            var back = UiFactory.CreateButton(_settingsScreen, "BackButton", "< Chapitres",
                ShowChapters, new Vector2(170f, 48f), 19, UI.UITheme.ButtonRole.Secondary, SfxId.Navigate);
            var backRT = (RectTransform)back.transform;
            backRT.anchorMin = backRT.anchorMax = backRT.pivot = new Vector2(0f, 1f);
            backRT.anchoredPosition = new Vector2(20f, -28f);

            // Section AUDIO : volumes + mute, persistes via PlayerPrefs.
            var section = UiFactory.CreateText(_settingsScreen, "Section", "AUDIO", 18,
                TextAnchor.MiddleCenter, Accent2);
            var secRT = section.rectTransform;
            secRT.anchorMin = secRT.anchorMax = secRT.pivot = new Vector2(0.5f, 1f);
            secRT.anchoredPosition = new Vector2(0f, -110f);
            secRT.sizeDelta = new Vector2(400f, 30f);

            CreateVolumeRow(_settingsScreen, "Musique", -170f, AudioSettings.MusicVolume,
                v =>
                {
                    AudioSettings.MusicVolume = v;
                    MusicManager.Instance.RefreshVolume();
                });
            CreateVolumeRow(_settingsScreen, "Effets sonores", -255f, AudioSettings.SfxVolume,
                v => AudioSettings.SfxVolume = v);
            CreateMuteRow(_settingsScreen, "Musique", -340f,
                () => AudioSettings.MusicMuted,
                v => { AudioSettings.MusicMuted = v; MusicManager.Instance.RefreshVolume(); });
            CreateMuteRow(_settingsScreen, "Effets sonores", -425f,
                () => AudioSettings.SfxMuted,
                v => AudioSettings.SfxMuted = v);
        }

        /// <summary>Rangee : label a gauche, slider centre, pourcentage a droite.</summary>
        private void CreateVolumeRow(RectTransform parent, string label, float y,
            float value, Action<float> onChanged)
        {
            var row = UiFactory.CreateRect($"Vol_{label}", parent);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, y);
            row.sizeDelta = new Vector2(640f, 60f);

            var lbl = UiFactory.CreateText(row, "Label", label, 22,
                TextAnchor.MiddleLeft, Txt);
            var lblRT = lbl.rectTransform;
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0.3f, 1f);
            lblRT.offsetMin = Vector2.zero;
            lblRT.offsetMax = Vector2.zero;

            var sliderObj = UiFactory.CreateRect("Slider", row);
            sliderObj.anchorMin = new Vector2(0.33f, 0.2f);
            sliderObj.anchorMax = new Vector2(0.68f, 0.8f);
            sliderObj.offsetMin = Vector2.zero;
            sliderObj.offsetMax = Vector2.zero;

            var valueText = UiFactory.CreateText(row, "Value", AudioSettings.Percent(value), 20,
                TextAnchor.MiddleRight, Txt2);
            var valRT = valueText.rectTransform;
            valRT.anchorMin = new Vector2(0.7f, 0f);
            valRT.anchorMax = new Vector2(1f, 1f);
            valRT.offsetMin = Vector2.zero;
            valRT.offsetMax = Vector2.zero;

            var slider = CreateSlider(sliderObj, value);
            slider.onValueChanged.AddListener(v => valueText.text = AudioSettings.Percent(v));
            slider.onValueChanged.AddListener(v => onChanged(v));
        }

        /// <summary>Slider uGUI minimal : fond sombre + remplissage accent + poignée.</summary>
        private Slider CreateSlider(RectTransform parent, float value)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Fond
            var bg = UiFactory.CreateImage(rt, "Background",
                new Color(1f, 1f, 1f, 0.08f));
            bg.sprite = UiFactory.GetRoundedSprite();
            bg.type = Image.Type.Sliced;
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = new Vector2(0f, -4f);
            bg.rectTransform.offsetMax = new Vector2(0f, 4f);

            // Zone de remplissage
            var fillArea = UiFactory.CreateRect("Fill Area", rt);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(2f, 2f);
            fillArea.offsetMax = new Vector2(-14f, -2f);

            var fill = UiFactory.CreateImage(fillArea, "Fill", Accent);
            fill.sprite = UiFactory.GetRoundedSprite();
            fill.type = Image.Type.Sliced;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            // Zone de la poignee
            var handleArea = UiFactory.CreateRect("Handle Slide Area", rt);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(2f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);

            var handle = UiFactory.CreateImage(handleArea, "Handle", Color.white);
            handle.sprite = UiFactory.GetRoundedSprite();
            handle.type = Image.Type.Sliced;
            var hrt = handle.rectTransform;
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(0f, 1f);
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(18f, 0f);
            hrt.anchoredPosition = Vector2.zero;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = hrt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = value;
            return slider;
        }

        /// <summary>Bouton toggle : "Label : Active/Désactivee".</summary>
        private void CreateMuteRow(RectTransform parent, string label, float y,
            Func<bool> getMuted, Action<bool> setMuted)
        {
            var btn = UiFactory.CreateButton(parent, $"Mute_{label}", string.Empty,
                () => { }, new Vector2(300f, 52f), 20, UI.UITheme.ButtonRole.Secondary);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            btn.onClick.AddListener(() =>
            {
                bool muted = !getMuted();
                setMuted(muted);
                RefreshMuteLabel(btn, label, muted);
            });
            RefreshMuteLabel(btn, label, getMuted());
        }

        private static void RefreshMuteLabel(Button btn, string label, bool muted)
        {
            var text = btn.GetComponentInChildren<Text>();
            if (text != null)
                text.text = $"{label} : {(muted ? "coupée" : "active")}";
        }

        // ---------------------------------------------------------------
        // Popup mot de passe -> panneau debug
        // ---------------------------------------------------------------

        private void ShowPasswordPopup()
        {
            _popups.Show(() => BuildPasswordPopup(_root));
        }

        private void BuildPasswordPopup(RectTransform parent)
        {
            var overlay = CreateOverlay(parent, "PasswordOverlay", () => _popups.Closed());
            var card = CreatePopupCard(overlay, "PasswordCard", new Vector2(440f, 300f));

            var title = UiFactory.CreateText(card, "Title", "Accès Debug", 26,
                TextAnchor.MiddleCenter, Accent, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -24f);
            titleRT.sizeDelta = new Vector2(380f, 44f);

            var hint = UiFactory.CreateText(card, "Hint", "Entrez le mot de passe", 17,
                TextAnchor.MiddleCenter, Txt2);
            var hintRT = hint.rectTransform;
            hintRT.anchorMin = hintRT.anchorMax = hintRT.pivot = new Vector2(0.5f, 1f);
            hintRT.anchoredPosition = new Vector2(0f, -76f);
            hintRT.sizeDelta = new Vector2(380f, 30f);

            var input = CreateInputField(card, "PasswordInput", "Mot de passe");
            var inputRT = input.transform as RectTransform;
            inputRT.anchorMin = inputRT.anchorMax = inputRT.pivot = new Vector2(0.5f, 1f);
            inputRT.anchoredPosition = new Vector2(0f, -118f);
            inputRT.sizeDelta = new Vector2(320f, 48f);

            var error = UiFactory.CreateText(card, "Error", string.Empty, 16,
                TextAnchor.MiddleCenter, Danger);
            var errRT = error.rectTransform;
            errRT.anchorMin = errRT.anchorMax = errRT.pivot = new Vector2(0.5f, 1f);
            errRT.anchoredPosition = new Vector2(0f, -176f);
            errRT.sizeDelta = new Vector2(380f, 26f);

            var validate = UiFactory.CreateButton(card, "Validate", "Valider",
                () =>
                {
                    if (input.text == DebugPassword)
                    {
                        AudioManager.Instance.Play(SfxId.Positive);
                        Destroy(overlay.gameObject);
                        _popups.Closed();
                        _popups.Show(() => BuildDebugPanelPopup(_root));
                    }
                    else
                    {
                        AudioManager.Instance.Play(SfxId.ErrorSoft);
                        error.text = "Mot de passe incorrect";
                        input.text = string.Empty;
                        input.ActivateInputField();
                    }
                },
                new Vector2(160f, 52f), 20, UI.UITheme.ButtonRole.Primary);
            var valRT = (RectTransform)validate.transform;
            valRT.anchorMin = valRT.anchorMax = valRT.pivot = new Vector2(0.5f, 0f);
            valRT.anchoredPosition = new Vector2(-95f, 28f);

            var cancel = UiFactory.CreateButton(card, "Cancel", "Annuler",
                () => { Destroy(overlay.gameObject); _popups.Closed(); },
                new Vector2(160f, 52f), 20, UI.UITheme.ButtonRole.Secondary);
            var canRT = (RectTransform)cancel.transform;
            canRT.anchorMin = canRT.anchorMax = canRT.pivot = new Vector2(0.5f, 0f);
            canRT.anchoredPosition = new Vector2(95f, 28f);

            input.ActivateInputField();
        }

        private void BuildDebugPanelPopup(RectTransform parent)
        {
            AudioManager.Instance.Play(SfxId.TechOpen);
            var overlay = CreateOverlay(parent, "DebugOverlay", () => _popups.Closed());
            _debugOverlay = overlay.gameObject;
            var card = CreatePopupCard(overlay, "DebugCard", new Vector2(800f, 860f));

            var title = UiFactory.CreateText(card, "Title", "Panneau Debug", 26,
                TextAnchor.MiddleCenter, Danger, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -22f);
            titleRT.sizeDelta = new Vector2(600f, 44f);

            // Info resolution : aide au debug responsive.
            float ratio = Screen.height > 0 ? Screen.width / (float)Screen.height : 0f;
            var resInfo = UiFactory.CreateText(card, "Resolution",
                $"Écran : {Screen.width}×{Screen.height}  •  ratio {ratio:F2}", 13,
                TextAnchor.MiddleCenter, Txt2);
            var resRT = resInfo.rectTransform;
            resRT.anchorMin = resRT.anchorMax = resRT.pivot = new Vector2(0.5f, 1f);
            resRT.anchoredPosition = new Vector2(0f, -64f);
            resRT.sizeDelta = new Vector2(600f, 22f);

            var close = UiFactory.CreateButton(card, "Close", "Fermer",
                CloseDebugPanel,
                new Vector2(130f, 44f), 18, UI.UITheme.ButtonRole.Secondary);
            var closeRT = (RectTransform)close.transform;
            closeRT.anchorMin = closeRT.anchorMax = closeRT.pivot = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(-16f, -14f);

            var actions = new (string label, Action action)[]
            {
                ("Tout débloquer (niveaux)", _progress.UnlockAllLevels),
                ("Débloquer chapitres", _progress.UnlockAllChapters),
                ("+1000 Research Points", () => _progress.AddResearchPoints(1000)),
                ("Réinitialiser la progression", _progress.ResetProgress),
                ("Tous les succès", _progress.UnlockAllAchievements),
                ("Reset succès", _progress.ResetAchievements),
                ("Reset stats", _progress.ResetStatistics),
                ("+ stats test", _progress.AddTestStatistics),
                ("Test musique", () => MusicManager.Instance.Replay()),
                ("Test SFX", () => AudioManager.Instance.Play(SfxId.Achievement)),
                ("Tous les thèmes", () => _themes?.DebugUnlockAllThemes()),
                ("Reset thèmes", () => _themes?.DebugResetThemes()),
            ("Boutique : tout débloquer", () => { _themes?.DebugUnlockAllThemes(); _cosmetics?.DebugUnlockAll(); }),
            ("Boutique : reset", () => { _themes?.DebugResetThemes(); _cosmetics?.DebugReset(); }),
            ("Boutique : +100000 RP", () => _progress?.AddResearchPoints(100000)),
                ("Quotidien : +1 jour", () => _daily?.DebugAdvanceDay()),
                ("Quotidien : -1 jour", () => _daily?.DebugRewindDay()),
                ("Quotidien : reset série", () => _daily?.DebugResetStreak()),
                ("Quotidien : simuler J7", () => _daily?.DebugSimulateDay7()),
                ("Quotidien : réclamer", () => _daily?.DebugClaim()),
                ("Défi : compléter", () => _challenge?.DebugComplete()),
                ("Défi : reset", () => _challenge?.DebugReset()),
                ("Défi : changer date", () => _challenge?.DebugChangeDate()),
                ("Défi : reset stats", () => _challenge?.DebugResetStats()),
                ("Hebdo : compléter 1 mission", () => _weekly?.DebugCompleteMission()),
                ("Hebdo : tout compléter", () => _weekly?.DebugCompleteAll()),
                ("Hebdo : reset semaine", () => _weekly?.DebugResetWeek()),
                ("Hebdo : +progression", () => _weekly?.DebugAddProgress()),
            ("Quiz : forcer 100% ADN", () => _quiz?.DebugForcePerfect("adn")),
            ("Quiz : reset récompenses", () => _quiz?.DebugResetQuizRewards()),
            ("Quiz : reset stats", () => _quiz?.DebugResetQuizStats()),
            ("Énergie : +1", () => _energy?.DebugAdd(1)),
            ("Énergie : -1", () => _energy?.DebugRemove(1)),
            ("Énergie : 0", () => _energy?.DebugSet(0)),
            ("Énergie : remplir", () => _energy?.DebugSet(3)),
            ("Énergie : +1h regen", () => _energy?.DebugAdvanceHour()),
            };

            // Grille d'actions dans un ScrollRect : le panneau ne deborde
            // jamais, le contenu reste accessible par scroll si besoin.
            var scrollRT = CreateDebugScroll(card);
            var content = scrollRT.Find("Viewport/Content") as RectTransform;

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(205f, 52f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.childAlignment = TextAnchor.UpperCenter;

            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < actions.Length; i++)
            {
                var a = actions[i];
                UiFactory.CreateButton(content, $"Debug_{i}", a.label,
                    () => { a.action(); RefreshDebugAffected(); },
                    new Vector2(205f, 52f), 15, UI.UITheme.ButtonRole.Secondary);
            }

            // Bouton rouge separe en bas : remise a zero complete de HELIX.
            var reset = UiFactory.CreateButton(card, "ResetGame", "⚠ Réinitialiser le Jeu",
                ShowResetConfirmPopup, new Vector2(0f, 56f), 18,
                UI.UITheme.ButtonRole.Danger);
            var resetRT = (RectTransform)reset.transform;
            resetRT.anchorMin = new Vector2(0.5f, 0f);
            resetRT.anchorMax = new Vector2(0.5f, 0f);
            resetRT.pivot = new Vector2(0.5f, 0f);
            resetRT.anchoredPosition = new Vector2(0f, 22f);
            resetRT.sizeDelta = new Vector2(560f, 56f);
        }

        /// <summary>
        /// Popup de confirmation irreversible : le joueur doit taper RESET
        /// pour activer le bouton [Réinitialiser].
        /// </summary>
        private void ShowResetConfirmPopup()
        {
            AudioManager.Instance.Play(SfxId.WindowOpen);
            // Overlay transitoire (hors file PopupManager) : sa fermeture ne
            // doit PAS appeler _popups.Closed() — le panneau debug garde son slot.
            RectTransform overlay = null;
            overlay = CreateOverlay(_root, "ResetOverlay",
                () => { if (_resetOverlay != null) { Destroy(_resetOverlay); _resetOverlay = null; } });
            _resetOverlay = overlay.gameObject;
            var card = CreatePopupCard(overlay, "ResetCard", new Vector2(560f, 460f));

            var title = UiFactory.CreateText(card, "Title", "Réinitialiser HELIX ?", 28,
                TextAnchor.MiddleCenter, Danger, title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -24f);
            titleRT.sizeDelta = new Vector2(500f, 44f);

            var warn = UiFactory.CreateText(card, "Warning",
                "Cette action est irréversible.\nToute votre progression sera supprimée.",
                18, TextAnchor.MiddleCenter, Txt2);
            var warnRT = warn.rectTransform;
            warnRT.anchorMin = warnRT.anchorMax = warnRT.pivot = new Vector2(0.5f, 1f);
            warnRT.anchoredPosition = new Vector2(0f, -80f);
            warnRT.sizeDelta = new Vector2(500f, 60f);

            var hint = UiFactory.CreateText(card, "Hint", "Tapez RESET pour confirmer", 16,
                TextAnchor.MiddleCenter, Gold);
            var hintRT = hint.rectTransform;
            hintRT.anchorMin = hintRT.anchorMax = hintRT.pivot = new Vector2(0.5f, 1f);
            hintRT.anchoredPosition = new Vector2(0f, -160f);
            hintRT.sizeDelta = new Vector2(500f, 28f);

            var input = CreateInputField(card, "ResetInput", "RESET");
            var inputRT = input.transform as RectTransform;
            inputRT.anchorMin = inputRT.anchorMax = inputRT.pivot = new Vector2(0.5f, 1f);
            inputRT.anchoredPosition = new Vector2(0f, -198f);
            inputRT.sizeDelta = new Vector2(260f, 48f);

            var confirm = UiFactory.CreateButton(card, "Confirm", "Réinitialiser",
                () => { FullResetGame(); },
                new Vector2(200f, 54f), 19, UI.UITheme.ButtonRole.Danger);
            confirm.interactable = false;
            var confRT = (RectTransform)confirm.transform;
            confRT.anchorMin = confRT.anchorMax = confRT.pivot = new Vector2(0.5f, 0f);
            confRT.anchoredPosition = new Vector2(-110f, 30f);

            var cancel = UiFactory.CreateButton(card, "Cancel", "Annuler",
                () => { Destroy(overlay.gameObject); _resetOverlay = null; },
                new Vector2(200f, 54f), 19, UI.UITheme.ButtonRole.Secondary);
            var canRT = (RectTransform)cancel.transform;
            canRT.anchorMin = canRT.anchorMax = canRT.pivot = new Vector2(0.5f, 0f);
            canRT.anchoredPosition = new Vector2(110f, 30f);

            // Double securite : le bouton ne s'active que si RESET est tape.
            input.onValueChanged.AddListener(v =>
                confirm.interactable = v.Trim().Equals("RESET", StringComparison.OrdinalIgnoreCase));

            input.ActivateInputField();
        }

        /// <summary>
        /// Remise a zero complete :
        /// 1. SaveManager.Reset() remplace les donnees en memoire par un
        ///    PlayerProgressData neuf ET reecrit le fichier JSON — aucune
        ///    sauvegarde ulterieure ne peut ressusciter les anciennes donnees.
        /// 2. PlayerPrefs.DeleteAll() efface les reglages (audio inclus).
        /// 3. Ferme toutes les popups ouvertes.
        /// 4. Recharge la scene : etat identique a une premiere installation.
        /// </summary>
        private void FullResetGame()
        {
            try
            {
                _progress.Save.Reset();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DEBUG : reinitialisation des donnees impossible : {e.Message}");
            }

            // Reglages utilisateur persistes (PlayerPrefs : volumes, mutes).
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            // Ferme toutes les popups ouvertes avant le rechargement.
            if (_resetOverlay != null) { Destroy(_resetOverlay); _resetOverlay = null; }
            if (_debugOverlay != null) { Destroy(_debugOverlay); _debugOverlay = null; }

            Debug.Log("Réinitialisation complète effectuée.");
            Debug.Log("Relancement du jeu.");

            // Rechargement de scene si possible ; sinon reconstruction directe
            // du GameManager (equivalent : tout est recree a zero par Awake).
            try
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.buildIndex >= 0)
                {
                    SceneManager.LoadScene(scene.buildIndex);
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DEBUG : LoadScene impossible ({e.Message}), reconstruction directe.");
            }

            RebuildGameManager();
        }

        /// <summary>
        /// Fallback sans rechargement de scene : detruit l'ancien GameManager
        /// (UI + managers enfants) et en recree un — Awake reconstruit tout
        /// depuis la sauvegarde vide, comme GameBootstrap au premier lancement.
        /// </summary>
        private static void RebuildGameManager()
        {
            // Le canvas est une racine separee du GameObject GameManager :
            // il porte toute l'UI (menus, popups, popup manager) — il doit
            // etre detruit aussi, sinon la nouvelle UI s'empilerait dessus.
            var gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            if (gm != null) UnityEngine.Object.Destroy(gm.gameObject);
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);

            var go = new GameObject("HELIX");
            go.AddComponent<GameManager>();
        }

        /// <summary>
        /// Zone scrollable du panneau debug : entre le titre et le bouton
        /// reset, en fractions de la carte (s'adapte a la taille clausee).
        /// </summary>
        private RectTransform CreateDebugScroll(RectTransform card)
        {
            var go = new GameObject("DebugScroll", typeof(RectTransform),
                typeof(Image), typeof(ScrollRect));
            var rt = (RectTransform)go.transform;
            rt.SetParent(card, false);
            rt.anchorMin = new Vector2(0.02f, 0.11f);
            rt.anchorMax = new Vector2(0.98f, 0.84f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);

            var scroll = go.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var viewport = UiFactory.CreateRect("Viewport", rt);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UiFactory.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            scroll.viewport = viewport;
            scroll.content = content;
            return rt;
        }

        /// <summary>Recharge les ecrans sous-jacents apres une action debug.</summary>
        private void RefreshDebugAffected()
        {
            if (_chapterScreen.gameObject.activeSelf) RefreshChapterList();
            if (_statsScreen.gameObject.activeSelf) RefreshStatsScreen();
            if (_achievementsScreen.gameObject.activeSelf) RefreshAchievementList();
            if (_missionsScreen != null && _missionsScreen.gameObject.activeSelf)
                RefreshMissionsScreen();
        }

        /// <summary>Overlay assombri cliquable : clic = fermer la popup.</summary>
        private RectTransform CreateOverlay(RectTransform parent, string name, Action onClose)
        {
            var overlay = UiFactory.CreateRect(name, parent);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;

            var dim = UiFactory.CreateImage(overlay, "Dim", new Color(0f, 0f, 0f, 0.6f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.onClick.AddListener(() => { onClose(); });
            return overlay;
        }

        /// <summary>
        /// Carte centrale de popup (panneau arrondi sombre).
        /// Taille plafonnee a 70 % x 80 % de l'ecran : aucune popup ne deborde.
        /// </summary>
        private RectTransform CreatePopupCard(RectTransform overlay, string name, Vector2 size)
        {
            var card = UiFactory.CreateRect(name, overlay);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);

            // Clamp responsive : min(taille demandee, 70 % largeur, 80 % hauteur).
            Canvas.ForceUpdateCanvases();
            var bounds = overlay.rect;
            float maxW = bounds.width > 0f ? bounds.width * 0.70f : size.x;
            float maxH = bounds.height > 0f ? bounds.height * 0.80f : size.y;
            card.sizeDelta = new Vector2(Mathf.Min(size.x, maxW), Mathf.Min(size.y, maxH));

            var img = card.gameObject.AddComponent<Image>();
            img.sprite = UiFactory.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = Panel;
            img.raycastTarget = true; // bloque les clics a travers la carte
            return card;
        }

        /// <summary>Champ de saisie uGUI simple (une ligne).</summary>
        private InputField CreateInputField(Transform parent, string name, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.sprite = UiFactory.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, 0.08f);

            var textGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var textRT = (RectTransform)textGO.transform;
            textRT.SetParent(rt, false);
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(14f, 4f);
            textRT.offsetMax = new Vector2(-14f, -4f);
            var text = textGO.GetComponent<Text>();
            text.font = T != null ? T.BodyFont : UiFactory.GetFont();
            text.fontSize = 22;
            text.color = Txt;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;

            var phGO = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            var phRT = (RectTransform)phGO.transform;
            phRT.SetParent(textRT, false);
            phRT.anchorMin = Vector2.zero;
            phRT.anchorMax = Vector2.one;
            phRT.offsetMin = Vector2.zero;
            phRT.offsetMax = Vector2.zero;
            var ph = phGO.GetComponent<Text>();
            ph.font = text.font;
            ph.fontSize = 20;
            ph.color = new Color(Txt2.r, Txt2.g, Txt2.b, 0.6f);
            ph.text = placeholder;
            ph.alignment = TextAnchor.MiddleLeft;

            var input = go.GetComponent<InputField>();
            input.textComponent = text;
            input.placeholder = ph;
            input.text = string.Empty;
            input.characterLimit = 32;
            return input;
        }

        // ---------------------------------------------------------------
        // Helpers UI
        // ---------------------------------------------------------------

        private RectTransform CreateScreen(string name, Color bg)
        {
            var rt = UiFactory.CreateRect(name, _root);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var image = rt.gameObject.AddComponent<Image>();
            image.color = bg;
            image.raycastTarget = true; // bloque les clics vers le jeu en dessous
            return rt;
        }

        /// <summary>Cree une zone ScrollRect verticale. Retourne (scroll, content).</summary>
        private (ScrollRect, RectTransform) CreateScrollArea(Transform parent, string name,
            Vector2 bottomLeft, Vector2 topRight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = bottomLeft;
            rt.offsetMax = topRight;
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.04f);

            var scroll = go.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = UiFactory.CreateRect("Viewport", rt);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UiFactory.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.padding = new RectOffset(20, 20, 10, 10);

            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return (scroll, content);
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }

        private static string FormatTime(double seconds)
        {
            var ts = TimeSpan.FromSeconds(seconds);
            return ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours}h {ts.Minutes:00}min"
                : $"{ts.Minutes}min {ts.Seconds:00}s";
        }
    }
}
