using System.Collections;
using BioDoku.Audio;
using BioDoku.Codex;
using BioDoku.Core;
using BioDoku.Data;
using BioDoku.Managers;
using BioDoku.Progression;
using BioDoku.Shop;
using BioDoku.UI;
using BioDoku.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BioDoku
{
    /// <summary>
    /// Composition root : construit l'UI, charge les puzzles, orchestre
    /// progression, sauvegarde et victoire. Zero configuration de scene requise.
    ///
    /// Gameplay : toucher une case modifiable ouvre un selecteur A/T/C/G.
    /// Aucune validation temps reel — le joueur verifie lui-meme via "Terminer".
    ///
    /// Ecrans : Chapitres -> Niveaux -> Jeu -> Victoire.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const float GridSizePixels = 600f;
        private const float PlayTimeFlushInterval = 15f;

        private enum Screen { Chapters, Levels, Playing, Victory }

        private PuzzleManager _puzzles;
        private SaveManager _save;
        private PlayerProgressManager _progress;
        private MenuManager _menu;
        private GridModel _model;
        private PuzzleData _currentPuzzle;
        private bool _won;
        private Screen _screen = Screen.Chapters;
        private int _currentChapterIndex;
        private float _playTimeFlushTimer;

        private int _selectedX = -1;
        private int _selectedY = -1;

        private RectTransform _gameUIRoot;
        private RectTransform _menuRoot;
        private RectTransform _gridRT;
        private RectTransform _gridArea;

        private GridManager _gridManager;
        private PopupManager _popupManager;
        private ThemeManager _themes;
        private DailyRewardManager _dailyRewards;
        private DailyRewardPopupUI _dailyPopup;
        private DailyChallengeManager _challenge;
        private DailyChallengePopupUI _challengePopup;
        private WeeklyMissionManager _weekly;
        private WeeklyMissionPopupUI _weeklyPopup;
        private CodexManager _codex;
        private Text _levelText;
        private Text _statusText;
        private Button _prevButton;
        private Button _finishButton;
        private Button _nextButton;
        private Button _restartButton;
        private GameObject _selectorPanel;
        private BioBase[] _selectorValues;
        private Text[] _selectorLabels;

        private GameObject _victoryPanel;
        private Text _victoryRewardText;
        private Text _victoryTotalText;
        private AchievementPopupUI _achievementPopup;

        private void Awake()
        {
            Application.targetFrameRate = 60;

            var chapters = new ChapterManager();
            _save = SaveManager.Load();
            _progress = new PlayerProgressManager(
                _save,
                chapters,
                new RewardSystem(),
                new AchievementManager(chapters));

            // Boutique : applique le theme sauvegarde AVANT la construction de l'UI,
            // ainsi tous les ecrans naissent deja colores.
            _themes = new ThemeManager(_progress);

            // Recompense quotidienne : mise a jour de la serie au lancement.
            _dailyRewards = new DailyRewardManager(_progress);
            _dailyRewards.RefreshOnLaunch();

            // Defi quotidien : nouveau defi si la date a change.
            _challenge = new DailyChallengeManager(_progress);
            _challenge.EnsureToday();

            // Missions hebdomadaires : reset automatique chaque lundi.
            // Les recompenses Theme passent par ThemeManager.UnlockTheme.
            _weekly = new WeeklyMissionManager(_progress, _themes.UnlockTheme);
            _weekly.EnsureWeek();

            // Codex Scientifique : deblocage automatique selon la progression.
            _codex = new CodexManager(_progress);
            _codex.EnsureUnlocks();

            // Audio : singletons (MusicManager initialise AudioManager via son catalogue).
            MusicManager.Instance.Play(MusicContext.Menu);

            BuildUI();

            var levelManager = new LevelManager();
            levelManager.PuzzleGenerated += _progress.RecordPuzzleGenerated;
            // Chapitres rnaMode -> puzzles generes en mode ARN (suffixe ARN-, affichage U).
            levelManager.RnaLevel = lvl =>
            {
                int ci = _progress.Chapters.IndexOfLevel(lvl);
                return ci >= 0 && _progress.Chapters[ci].rnaMode;
            };
            _puzzles = new PuzzleManager(levelManager);

            // File de popups : les succes s'enfilent, la victoire passe devant.
            var popupGO = new GameObject("PopupManager", typeof(RectTransform),
                typeof(PopupManager));
            popupGO.transform.SetParent(_menuRoot, false);
            _popupManager = popupGO.GetComponent<PopupManager>();

            _progress.AchievementUnlocked += def =>
            {
                AudioManager.Instance.Play(SfxId.Achievement);
                _popupManager.Show(() => _achievementPopup.Show(def, _popupManager.Closed));
            };
            _progress.RefreshAchievements(); // recupere les succes deja acquis
            _themes.ThemeChanged += OnThemeChanged;

            _menu = _menuRoot.gameObject.AddComponent<MenuManager>();
            // Defi termine : popup de reclamation (file PopupManager).
            _challenge.ChallengeCompleted += () =>
                _popupManager.Show(() => _challengePopup.Show(_challenge, _popupManager.Closed));

            // Mission hebdo terminee : popup de reclamation (index de mission).
            _weekly.MissionCompleted += i =>
                _popupManager.Show(() => _weeklyPopup.Show(_weekly, i, _popupManager.Closed));

            _menu.Initialize(_menuRoot, _progress, PlayLevel, _popupManager, _themes,
                _dailyRewards, _challenge, _weekly, _codex);
            _menu.ShowChapters();

            // Popup quotidienne apres la disappearance du loading screen (~1,4 s).
            StartCoroutine(ShowDailyRewardWhenReady());
        }

        private IEnumerator ShowDailyRewardWhenReady()
        {
            yield return new WaitForSecondsRealtime(1.8f);
            if (_dailyRewards != null && _dailyRewards.HasPendingClaim && _popupManager != null)
                _popupManager.Show(() => _dailyPopup.Show(_dailyRewards, _popupManager.Closed));
            if (_challenge != null && _challenge.HasPendingClaim && _popupManager != null)
                _popupManager.Show(() => _challengePopup.Show(_challenge, _popupManager.Closed));
            // Missions hebdo terminees mais non reclamees : popup aussi.
            if (_weekly != null && _popupManager != null)
                for (int i = 0; i < _weekly.Missions.Count; i++)
                    if (_weekly.HasPendingClaim(i))
                        _popupManager.Show(() => _weeklyPopup.Show(_weekly, i, _popupManager.Closed));
        }

        /// <summary>Theme equipe en boutique : re-teinte l'UI complete.</summary>
        private void OnThemeChanged()
        {
            _menu?.RefreshTheme();
            _achievementPopup?.RefreshTheme();
            _dailyPopup?.RefreshTheme();
            _challengePopup?.RefreshTheme();
            _weeklyPopup?.RefreshTheme();
            ApplyGameTheme();
        }

        /// <summary>Re-applique les couleurs du theme sur l'ecran de jeu et ses popups.</summary>
        private void ApplyGameTheme()
        {
            var t = UiFactory.Theme;
            if (t == null) return;

            _levelText.color = t.primary;
            _statusText.color = t.textSecondary;

            var role = UI.UITheme.ButtonRole.Primary;
            foreach (var b in new[] { _prevButton, _nextButton, _restartButton, _finishButton })
            {
                var img = b != null ? b.GetComponent<Image>() : null;
                if (img != null) img.color = UiFactory.ButtonColorFor(role);
            }

            _gridManager?.RefreshColors();

            // Popups internes : selecteur de base + panneau de victoire.
            RetintCard(_selectorPanel, t);
            RetintCard(_victoryPanel, t);
            _victoryRewardText.color = t.gold;
            _victoryTotalText.color = t.textSecondary;
            var vTitle = FindText(_victoryPanel, "Card/Title");
            if (vTitle != null) vTitle.color = t.accent;
        }

        /// <summary>Teinte la carte d'une popup (panneau + boutons internes en role Primary).</summary>
        private static void RetintCard(GameObject panel, UI.UITheme t)
        {
            if (panel == null) return;
            var card = panel.transform.Find("Card");
            if (card == null) return;
            var cardImg = card.GetComponent<Image>();
            if (cardImg != null) cardImg.color = t.panelBackground;
            foreach (var btn in card.GetComponentsInChildren<Button>(true))
            {
                var img = btn.GetComponent<Image>();
                if (img != null) img.color = UiFactory.ButtonColorFor(UI.UITheme.ButtonRole.Primary);
            }
        }

        private static Text FindText(GameObject root, string path)
        {
            if (root == null) return null;
            var t = root.transform.Find(path);
            return t != null ? t.GetComponent<Text>() : null;
        }

        private void Update()
        {
            if (_screen != Screen.Playing) return;

            _progress.AddPlaySeconds(Time.deltaTime);
            _playTimeFlushTimer += Time.deltaTime;
            if (_playTimeFlushTimer >= PlayTimeFlushInterval)
            {
                _playTimeFlushTimer = 0f;
                _progress.FlushStats();
            }
        }

        // ---------------------------------------------------------------
        // Niveaux
        // ---------------------------------------------------------------

        /// <summary>Joue un niveau (appele par MenuManager et l'ecran de victoire).</summary>
        private void PlayLevel(int levelIndex)
        {
            HideVictory();
            _menu.HideAll();
            _gameUIRoot.gameObject.SetActive(true);
            _screen = Screen.Playing;

            int chapter = _progress.Chapters.IndexOfLevel(levelIndex + 1);
            _currentChapterIndex = chapter >= 0 ? chapter : 0;

            // Mode ARN : affichage U + deblocage automatique de la fiche Codex ARN.
            bool rna = chapter >= 0 && _progress.Chapters[chapter].rnaMode;
            Core.BioBaseExtensions.DisplayRna = rna;
            if (rna) _codex?.DebugUnlock("arn");

            MusicManager.Instance.Play(MusicContext.Gameplay);
            StartLevel(levelIndex);

            // "Niveau le plus eleve atteint" : index reel apres garde-fou de deblocage.
            if (_puzzles.CurrentIndex > _save.Data.highestLevelIndex)
                _save.Data.highestLevelIndex = _puzzles.CurrentIndex;
        }

        /// <summary>Retour a la selection des niveaux du chapitre courant.</summary>
        private void ReturnToLevelSelect()
        {
            HideVictory();
            _screen = Screen.Levels;
            _gameUIRoot.gameObject.SetActive(false);
            MusicManager.Instance.Play(MusicContext.Menu);
            _menu.ShowLevels(_currentChapterIndex);
        }

        private void StartLevel(int index)
        {
            if (_puzzles.Count == 0)
            {
                _statusText.text = "Aucun puzzle trouve dans Resources/Puzzles.";
                return;
            }

            // Garde-fou : un niveau verrouille ne peut jamais etre charge.
            if (!IsUnlocked(index))
                index = HighestUnlockedIndex();

            _puzzles.Select(Mathf.Clamp(index, 0, _puzzles.Count - 1));
            _save.Data.currentLevelIndex = _puzzles.CurrentIndex;
            _currentPuzzle = _puzzles.Current;
            _won = false;
            HideSelector();

            if (_model != null) _model.CellChanged -= OnModelChanged;
            _model = _currentPuzzle.CreateGrid();
            TryRestoreProgress();
            _model.CellChanged += OnModelChanged;

            var gridPx = ComputeGridPixelSize();
            _gridRT.sizeDelta = new Vector2(gridPx, gridPx);
            _gridManager.BuildGrid(_model, _gridManager.transform, gridPx,
                _currentPuzzle.dnaLinks);

            _levelText.text = $"{_currentPuzzle.levelId} — {_currentPuzzle.levelName}";
            RefreshStatus();
            SaveProgress();
        }

        private void TryRestoreProgress()
        {
            var d = _save.Data;
            if (d.inProgressLevelId == _currentPuzzle.name && d.inProgressValues != null)
                SaveManager.TryApplyProgress(_model, d.inProgressValues);
        }

        // ---------------------------------------------------------------
        // Interaction joueur
        // ---------------------------------------------------------------

        private void OnCellClicked(int x, int y)
        {
            if (_screen != Screen.Playing || _model == null || _won) return;
            if (_model.GetCell(x, y).IsLocked) return; // case pre-remplie : ignoree

            _selectedX = x;
            _selectedY = y;
            // Libelles dynamiques : le selecteur reflete le mode du chapitre
            // courant (ADN -> A T C G, ARN -> A U C G).
            if (_selectorLabels != null && _selectorValues != null)
                for (int i = 0; i < _selectorLabels.Length; i++)
                    if (_selectorLabels[i] != null)
                        _selectorLabels[i].text = _selectorValues[i].ToSymbol().ToString();
            _selectorPanel.SetActive(true);
        }

        private void OnModelChanged(int x, int y, BioBase value)
        {
            SaveProgress();
        }

        /// <summary>Le joueur a choisi une base dans le selecteur.</summary>
        private void SelectBase(BioBase value)
        {
            if (_model != null && _selectedX >= 0)
                _model.TrySetValue(_selectedX, _selectedY, value);
            HideSelector();
        }

        private void HideSelector()
        {
            _selectedX = -1;
            _selectedY = -1;
            if (_selectorPanel != null) _selectorPanel.SetActive(false);
        }

        // ---------------------------------------------------------------
        // Fin de partie : verification complete, aucune aide en cours de route
        // ---------------------------------------------------------------

        private void OnFinishClicked()
        {
            if (_screen != Screen.Playing || _model == null || _currentPuzzle == null || _won) return;

            if (_currentPuzzle.ValidateComplete(_model))
            {
                _won = true;
                // "Nouveau niveau" = jamais termine : index >= completedCount
                // (la progression est un prefixe contigu). Capture AVANT
                // RecordLevelCompleted qui fait avancer completedCount.
                bool isNewLevel = _puzzles.CurrentIndex >= _progress.Data.completedCount;
                _progress.RecordLevelCompleted(_puzzles.CurrentIndex, _currentPuzzle);
                _challenge?.NotifyLevelCompleted(isNewLevel);
                _weekly?.NotifyLevelCompleted(_currentPuzzle);
                _codex?.EnsureUnlocks();
                _screen = Screen.Victory;
                // La victoire passe devant la file : les succes attendent sa fermeture.
                _popupManager.ShowFront(ShowVictory);
            }
            else
            {
                _progress.RecordFailure();
                ResetEditableCells();
                AudioManager.Instance.Play(SfxId.PuzzleFail);
                _statusText.text = "Sequence ADN invalide";
            }
        }

        /// <summary>Remet a zero uniquement les cases modifiables ; les givens sont conserves.</summary>
        private void ResetEditableCells()
        {
            for (int y = 0; y < _model.Size; y++)
            for (int x = 0; x < _model.Size; x++)
                if (!_model.GetCell(x, y).IsLocked)
                    _model.TrySetValue(x, y, BioBase.None);
            SaveProgress();
        }

        // ---------------------------------------------------------------
        // Ecran de victoire
        // ---------------------------------------------------------------

        private void ShowVictory()
        {
            _victoryRewardText.text = $"+{_progress.LastReward} Research Points";
            _victoryTotalText.text = $"Total : {_progress.ResearchPoints} Research Points";
            _victoryPanel.SetActive(true);

            // Audio : fanfare de validation puis petite recompense.
            AudioManager.Instance.Play(SfxId.PuzzleSuccess);
            AudioManager.Instance.PlayDelayed(SfxId.RewardSmall, 0.7f);

            // Feedback visuel : burst de particules + punch d'apparition.
            CelebrationFX.VictoryBurst((RectTransform)_menuRoot.parent);
            var panelRT = (RectTransform)_victoryPanel.transform;
            StartCoroutine(UIAnim.PunchScale(panelRT));
        }

        private void HideVictory()
        {
            if (_victoryPanel == null) return;
            bool wasVisible = _victoryPanel.activeSelf;
            _victoryPanel.SetActive(false);
            // La popup victoire etant fermee, on libere la file (succes suivants).
            if (wasVisible) _popupManager?.Closed();
        }

        private void OnContinueClicked()
        {
            HideVictory();
            if (CanGoNext())
                PlayLevel(_puzzles.CurrentIndex + 1);
            else
                ReturnToLevelSelect();
        }

        private void OnReplayClicked()
        {
            // Rejouer : meme niveau, progression du puzzle effacee.
            _save.Data.inProgressLevelId = null;
            _save.Data.inProgressValues = null;
            _save.Save();
            _progress.RecordLevelRestart();
            HideVictory();
            _screen = Screen.Playing;
            _gameUIRoot.gameObject.SetActive(true);
            StartLevel(_puzzles.CurrentIndex);
        }

        private void RefreshStatus()
        {
            if (_currentPuzzle == null) return;

            if (_won)
                _statusText.text = $"Victoire ! {_currentPuzzle.levelName} complete.";
            else
                _statusText.text = "Choisissez une base pour chaque case, puis Terminer.";

            _prevButton.interactable = _puzzles.CurrentIndex > 0;
            _nextButton.interactable = CanGoNext();
        }

        private void SaveProgress()
        {
            if (_model == null || _currentPuzzle == null) return;
            _save.Data.inProgressLevelId = _currentPuzzle.name;
            _save.Data.inProgressValues = SaveManager.SerializeGrid(_model);
            _save.Save();
        }

        // ---------------------------------------------------------------
        // Deblocage et navigation entre niveaux
        // ---------------------------------------------------------------

        /// <summary>
        /// Regle de progression : le niveau 0 est toujours debloque ;
        /// le niveau i est debloque si le niveau i-1 est termine.
        /// </summary>
        private bool IsUnlocked(int index)
        {
            if (index <= 0) return index == 0;
            return index < _puzzles.Count && _save.IsCompleted(index - 1);
        }

        /// <summary>Plus grand index debloque (le deck est un prefixe contigu).</summary>
        private int HighestUnlockedIndex()
        {
            int h = 0;
            while (h + 1 < _puzzles.Count && IsUnlocked(h + 1)) h++;
            return h;
        }

        private bool CanGoNext()
        {
            int next = _puzzles.CurrentIndex + 1;
            return next < _puzzles.Count && IsUnlocked(next);
        }

        private void OnPrevClicked()
        {
            if (_puzzles.CurrentIndex > 0)
                PlayLevel(_puzzles.CurrentIndex - 1);
        }

        private void OnNextClicked()
        {
            if (CanGoNext())
                PlayLevel(_puzzles.CurrentIndex + 1);
        }

        // ---------------------------------------------------------------
        // UI (construction minimaliste, aucun prefab requis)
        // ---------------------------------------------------------------

        private void BuildUI()
        {
            var canvas = UiFactory.EnsureCanvas();
            var root = canvas.transform;

            // Post-processing URP (Bloom modere).
            PostFX.ApplyBloom();

            // EventSystem requis pour les clics (Input System uniquement).
            var eventSystemGO = new GameObject("EventSystem", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystemGO.transform.SetParent(root, false);

            // Racine des ecrans de menu (au-dessus du gameplay).
            _menuRoot = UiFactory.CreateRect("MenuRoot", root);
            _menuRoot.anchorMin = Vector2.zero;
            _menuRoot.anchorMax = Vector2.one;
            _menuRoot.offsetMin = Vector2.zero;
            _menuRoot.offsetMax = Vector2.zero;

            // Racine du gameplay (masquee tant qu'on est dans les menus).
            _gameUIRoot = UiFactory.CreateRect("GameUI", root);
            _gameUIRoot.anchorMin = Vector2.zero;
            _gameUIRoot.anchorMax = Vector2.one;
            _gameUIRoot.offsetMin = Vector2.zero;
            _gameUIRoot.offsetMax = Vector2.zero;
            _gameUIRoot.gameObject.SetActive(false);

            var gameRoot = _gameUIRoot;

            // ---------- Barre superieure fixe (navigation) ----------
            var topBar = UiFactory.CreateRect("TopBar", gameRoot);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = Vector2.zero;
            topBar.sizeDelta = new Vector2(0f, 118f);
            BioDoku.Energy.EnergyUI.Attach(topBar, _menu != null ? _menu.Energy : null);

            _levelText = UiFactory.CreateText(topBar, "LevelText", string.Empty, 30,
                TextAnchor.MiddleCenter, UiFactory.Theme != null ? UiFactory.Theme.primary : Color.white, title: true);
            var levelRT = _levelText.rectTransform;
            levelRT.anchorMin = new Vector2(0f, 1f);
            levelRT.anchorMax = new Vector2(1f, 1f);
            levelRT.pivot = new Vector2(0.5f, 1f);
            // Titre contraint entre les boutons Précédent/Suivant : jamais de chevauchement.
            levelRT.offsetMin = new Vector2(210f, -56f);
            levelRT.offsetMax = new Vector2(-210f, -10f);

            // [<- Precedent]   [Nom du niveau]   [Suivant ->]
            _prevButton = UiFactory.CreateButton(topBar, "PrevButton", "< Precedent",
                OnPrevClicked, new Vector2(170f, 50f), 20, UI.UITheme.ButtonRole.Primary, SfxId.Navigate);
            var prevRT = (RectTransform)_prevButton.transform;
            prevRT.anchorMin = prevRT.anchorMax = prevRT.pivot = new Vector2(0f, 1f);
            prevRT.anchoredPosition = new Vector2(16f, -66f);

            _nextButton = UiFactory.CreateButton(topBar, "NextButton", "Suivant >",
                OnNextClicked, new Vector2(170f, 50f), 20, UI.UITheme.ButtonRole.Primary, SfxId.Navigate);
            var nextRT = (RectTransform)_nextButton.transform;
            nextRT.anchorMin = nextRT.anchorMax = nextRT.pivot = new Vector2(1f, 1f);
            nextRT.anchoredPosition = new Vector2(-16f, -66f);

            // ---------- Zone centrale : grille seule, aucun bouton ----------
            _gridArea = UiFactory.CreateRect("GridArea", gameRoot);
            _gridArea.anchorMin = Vector2.zero;
            _gridArea.anchorMax = Vector2.one;
            _gridArea.offsetMin = new Vector2(20f, 130f);   // au-dessus de la barre basse
            _gridArea.offsetMax = new Vector2(-20f, -128f); // sous la barre haute

            _gridRT = UiFactory.CreateRect("Grid", _gridArea);
            _gridRT.anchorMin = _gridRT.anchorMax = _gridRT.pivot = new Vector2(0.5f, 0.5f);
            _gridRT.anchoredPosition = Vector2.zero;
            _gridRT.sizeDelta = new Vector2(GridSizePixels, GridSizePixels);

            _gridManager = _gridRT.gameObject.AddComponent<GridManager>();
            _gridManager.CellClicked += OnCellClicked;

            // ---------- Barre inferieure fixe (statut + actions) ----------
            var bottomBar = UiFactory.CreateRect("BottomBar", gameRoot);
            bottomBar.anchorMin = new Vector2(0f, 0f);
            bottomBar.anchorMax = new Vector2(1f, 0f);
            bottomBar.pivot = new Vector2(0.5f, 0f);
            bottomBar.anchoredPosition = Vector2.zero;
            bottomBar.sizeDelta = new Vector2(0f, 112f);

            _statusText = UiFactory.CreateText(bottomBar, "StatusText",
                "Choisissez une base pour chaque case, puis Terminer.", 20,
                TextAnchor.MiddleCenter, UiFactory.Theme != null ? UiFactory.Theme.textSecondary : new Color(0.7f, 0.75f, 0.85f));
            var statusRT = _statusText.rectTransform;
            statusRT.anchorMin = new Vector2(0f, 1f);
            statusRT.anchorMax = new Vector2(1f, 1f);
            statusRT.pivot = new Vector2(0.5f, 1f);
            statusRT.offsetMin = new Vector2(20f, -38f);
            statusRT.offsetMax = new Vector2(-20f, 0f);

            // Rangée de boutons centree : memes dimensions, espacement uniforme.
            var btnRow = UiFactory.CreateRect("ButtonRow", bottomBar);
            btnRow.anchorMin = btnRow.anchorMax = new Vector2(0.5f, 0f);
            btnRow.pivot = new Vector2(0.5f, 0f);
            btnRow.anchoredPosition = new Vector2(0f, 10f);
            btnRow.sizeDelta = new Vector2(430f, 56f);
            var rowLayout = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 28f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            _restartButton = UiFactory.CreateButton(btnRow, "RestartButton", "Recommencer",
                RestartLevel, new Vector2(170f, 54f));
            var restartLE = _restartButton.gameObject.AddComponent<LayoutElement>();
            restartLE.preferredWidth = 170f;
            restartLE.preferredHeight = 54f;

            _finishButton = UiFactory.CreateButton(btnRow, "FinishButton", "Terminer",
                OnFinishClicked, new Vector2(170f, 54f));
            var finishLE = _finishButton.gameObject.AddComponent<LayoutElement>();
            finishLE.preferredWidth = 170f;
            finishLE.preferredHeight = 54f;

            BuildSelector(gameRoot);
            BuildVictoryPanel(root);
            BuildAchievementPopup(root);
            BuildDailyRewardPopup(root);
            BuildDailyChallengePopup(root);
            BuildWeeklyMissionPopup(root);

            // Ecran de chargement Sci-Fi en dernier : il recouvre tout le reste
            // puis s'estompe tout seul (duree minimale interne ~1,4 s).
            LoadingScreenUI.Show((RectTransform)root);
        }

        /// <summary>
        /// Taille de grille adaptee a l'espace libre entre les barres haute et basse.
        /// La grille reste l'element principal : elle occupe tout l'espace disponible,
        /// bornees par GridSizePixels et les marges internes.
        /// </summary>
        private float ComputeGridPixelSize()
        {
            Canvas.ForceUpdateCanvases();
            var r = _gridArea != null ? _gridArea.rect : new Rect();
            if (r.width <= 0f || r.height <= 0f) return GridSizePixels;
            float px = Mathf.Min(GridSizePixels, r.width - 32f, r.height - 32f);
            return Mathf.Max(220f, px);
        }

        /// <summary>Popup de notification des succes debloques (file d'attente integree).</summary>
        private void BuildAchievementPopup(Transform root)
        {
            var go = new GameObject("AchievementPopupUI", typeof(RectTransform),
                typeof(AchievementPopupUI));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _achievementPopup = go.GetComponent<AchievementPopupUI>();
            _achievementPopup.Initialize(rt);
        }

        /// <summary>Popup de recompense quotidienne (file d'attente PopupManager).</summary>
        private void BuildDailyRewardPopup(Transform root)
        {
            var go = new GameObject("DailyRewardPopupUI", typeof(RectTransform),
                typeof(DailyRewardPopupUI));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _dailyPopup = go.GetComponent<DailyRewardPopupUI>();
            _dailyPopup.Initialize(rt);
        }

        /// <summary>Popup de reussite du defi quotidien.</summary>
        private void BuildDailyChallengePopup(Transform root)
        {
            var go = new GameObject("DailyChallengePopupUI", typeof(RectTransform),
                typeof(DailyChallengePopupUI));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _challengePopup = go.GetComponent<DailyChallengePopupUI>();
            _challengePopup.Initialize(rt);
        }

        /// <summary>Popup de mission hebdomadaire terminee.</summary>
        private void BuildWeeklyMissionPopup(Transform root)
        {
            var go = new GameObject("WeeklyMissionPopupUI", typeof(RectTransform),
                typeof(WeeklyMissionPopupUI));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _weeklyPopup = go.GetComponent<WeeklyMissionPopupUI>();
            _weeklyPopup.Initialize(rt);
        }

        /// <summary>Panneau modal de selection d'une base : A / T / C / G.</summary>
        private void BuildSelector(Transform root)
        {
            _selectorPanel = new GameObject("BaseSelector", typeof(RectTransform));
            _selectorPanel.transform.SetParent(root, false);
            var panelRT = (RectTransform)_selectorPanel.transform;
            panelRT.anchorMin = Vector2.zero;
            panelRT.anchorMax = Vector2.one;
            panelRT.offsetMin = Vector2.zero;
            panelRT.offsetMax = Vector2.zero;

            // Fond assombri cliquable : ferme le selecteur sans choisir.
            var dim = UiFactory.CreateImage(panelRT, "Dim", new Color(0f, 0f, 0f, 0.55f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.onClick.AddListener(HideSelector);

            // Carte centrale avec les 4 bases.
            var card = UiFactory.CreatePanel(panelRT, "Card");
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(460f, 130f);
            card.raycastTarget = true;

            // Bases generees depuis CycleOrder (None exclu) : les libelles
            // viennent de ToSymbol() -> 'T' en ADN, 'U' en ARN, extensible.
            var order = BioBaseExtensions.CycleOrder;
            int count = order.Length - 1; // sans None
            _selectorValues = new BioBase[count];
            _selectorLabels = new Text[count];
            for (int i = 0; i < count; i++)
            {
                var v = order[i + 1];
                _selectorValues[i] = v;
                string label = v.ToSymbol().ToString();
                var btn = UiFactory.CreateButton(card.rectTransform, $"Btn_{label}", label,
                    () => SelectBase(v), new Vector2(90f, 90f), 44,
                    UI.UITheme.ButtonRole.Primary, SfxId.BaseSelect);
                var rt = (RectTransform)btn.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * 110f, 0f);
                _selectorLabels[i] = btn.GetComponentInChildren<Text>();
            }

            _selectorPanel.SetActive(false);
        }

        /// <summary>Ecran de victoire : points gagnes + boutons Continuer/Rejouer/Niveaux.</summary>
        private void BuildVictoryPanel(Transform root)
        {
            _victoryPanel = new GameObject("VictoryPanel", typeof(RectTransform));
            _victoryPanel.transform.SetParent(root, false);
            var panelRT = (RectTransform)_victoryPanel.transform;
            panelRT.anchorMin = panelRT.anchorMax = panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.sizeDelta = new Vector2(460f, 380f);

            var card = UiFactory.CreatePanel(panelRT, "Card");
            card.rectTransform.anchorMin = Vector2.zero;
            card.rectTransform.anchorMax = Vector2.one;
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            var title = UiFactory.CreateText(card.rectTransform, "Title", "Niveau terminé", 36,
                TextAnchor.MiddleCenter, UiFactory.Theme != null ? UiFactory.Theme.accent : new Color(0f, 1f, 0.63f), title: true);
            var titleRT = title.rectTransform;
            titleRT.anchorMin = titleRT.anchorMax = titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -30f);
            titleRT.sizeDelta = new Vector2(0f, 60f);

            _victoryRewardText = UiFactory.CreateText(card.rectTransform, "Reward", string.Empty, 28,
                TextAnchor.MiddleCenter, UiFactory.Theme != null ? UiFactory.Theme.gold : new Color(0.8f, 0.55f, 0f));
            var rewardRT = _victoryRewardText.rectTransform;
            rewardRT.anchorMin = rewardRT.anchorMax = rewardRT.pivot = new Vector2(0.5f, 1f);
            rewardRT.anchoredPosition = new Vector2(0f, -110f);
            rewardRT.sizeDelta = new Vector2(0f, 50f);

            _victoryTotalText = UiFactory.CreateText(card.rectTransform, "Total", string.Empty, 20,
                TextAnchor.MiddleCenter, UiFactory.Theme != null ? UiFactory.Theme.textSecondary : new Color(0.7f, 0.75f, 0.85f));
            var totalRT = _victoryTotalText.rectTransform;
            totalRT.anchorMin = totalRT.anchorMax = totalRT.pivot = new Vector2(0.5f, 1f);
            totalRT.anchoredPosition = new Vector2(0f, -160f);
            totalRT.sizeDelta = new Vector2(0f, 40f);

            var continueBtn = UiFactory.CreateButton(card.rectTransform, "Continue", "Continuer",
                OnContinueClicked, new Vector2(300f, 60f));
            var contRT = (RectTransform)continueBtn.transform;
            contRT.anchorMin = contRT.anchorMax = contRT.pivot = new Vector2(0.5f, 0f);
            contRT.anchoredPosition = new Vector2(0f, 110f);

            var replayBtn = UiFactory.CreateButton(card.rectTransform, "Replay", "Rejouer",
                OnReplayClicked, new Vector2(140f, 50f), 18);
            var repRT = (RectTransform)replayBtn.transform;
            repRT.anchorMin = repRT.anchorMax = repRT.pivot = new Vector2(0.5f, 0f);
            repRT.anchoredPosition = new Vector2(-80f, 30f);

            var levelsBtn = UiFactory.CreateButton(card.rectTransform, "Levels", "Retour aux niveaux",
                ReturnToLevelSelect, new Vector2(200f, 50f), 16);
            var levRT = (RectTransform)levelsBtn.transform;
            levRT.anchorMin = levRT.anchorMax = levRT.pivot = new Vector2(0.5f, 0f);
            levRT.anchoredPosition = new Vector2(90f, 30f);

            _victoryPanel.SetActive(false);
        }

        private void RestartLevel()
        {
            if (_currentPuzzle == null) return;
            _progress.RecordLevelRestart();
            _save.Data.inProgressLevelId = null;
            _save.Data.inProgressValues = null;
            _save.Save();
            StartLevel(_puzzles.CurrentIndex);
        }

        private void OnDestroy()
        {
            if (_gridManager != null)
                _gridManager.CellClicked -= OnCellClicked;
            if (_model != null)
                _model.CellChanged -= OnModelChanged;
        }
    }
}
