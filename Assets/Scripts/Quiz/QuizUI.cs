using System;
using System.Collections.Generic;
using BioDoku.Audio;
using BioDoku.UI;
using BioDoku.View;
using UnityEngine;
using UnityEngine.UI;

namespace BioDoku.Quiz
{
    /// <summary>
    /// Popup de quiz : question + 4 reponses + compteur + bouton suivant.
    /// A la fin : score, pourcentage, bonnes/mauvaises reponses.
    /// Resultat persiste via QuizManager. Gere par PopupManager.
    /// </summary>
    public sealed class QuizUI : MonoBehaviour
    {
        private GameObject _panel;
        private RectTransform _root;

        private Text _titleText;
        private Text _counterText;
        private RectTransform _progressFill;
        private Text _questionText;
        private RectTransform _selectBox;
        private readonly Button[] _diffButtons = new Button[4];
        private readonly Text[] _diffLabels = new Text[4];
        private readonly Button[] _answerButtons = new Button[4];
        private readonly Text[] _answerLabels = new Text[4];
        private RectTransform _answersBox;
        private Button _nextButton;
        private Text _nextLabel;

        private RectTransform _resultsBox;
        private Text _resultTitle;
        private Text _resultScore;
        private Text _resultRp;
        private Text _resultDetail;
        private Button _finishButton;

        private QuizData _quiz;
        private QuizManager _manager;
        private Action _onClosed;
        private List<QuizQuestion> _questions;
        private int _difficulty = -1;
        private int _index;
        private int _score;
        private int _correctCount;
        private int _wrongCount;
        private bool _locked;
        private bool _closing;

        public void Initialize(RectTransform root)
        {
            _root = root;
            _panel = BuildPanel(root);
            _panel.SetActive(false);
        }

        /// <summary>Ouvre le quiz pour la fiche donnee. onClosed a la fermeture.</summary>
        public void Show(QuizData quiz, QuizManager manager, Action onClosed = null)
        {
            if (quiz == null || quiz.questions == null || quiz.questions.Count == 0)
            {
                onClosed?.Invoke();
                return;
            }
            _quiz = quiz;
            _manager = manager;
            _onClosed = onClosed;
            _difficulty = -1;
            _questions = null;
            _index = 0;
            _score = 0;
            _correctCount = 0;
            _wrongCount = 0;
            _locked = false;

            _titleText.text = "QUIZ — " + (quiz.title ?? "CODEX").ToUpperInvariant();
            _resultsBox.gameObject.SetActive(false);
            _answersBox.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(false);
            _questionText.text = string.Empty;
            _counterText.text = string.Empty;

            // Etape 1 : choix de la difficulte (questions filtrees par niveau).
            for (int d = 0; d < _diffButtons.Length; d++)
            {
                int count = 0;
                if (quiz.questions != null)
                    foreach (var q in quiz.questions)
                        if (q != null && (int)q.difficulty == d) count++;
                _diffLabels[d].text = $"{DiffNames[d]} — {count} question{(count > 1 ? "s" : string.Empty)}";
                _diffButtons[d].interactable = count > 0;
            }
            _selectBox.gameObject.SetActive(true);

            _panel.SetActive(true);
        }

        /// <summary>Le joueur choisit sa difficulte : ne garde que ses questions.</summary>
        private void OnDifficulty(int d)
        {
            if (_quiz == null || _quiz.questions == null) return;
            var filtered = new List<QuizQuestion>();
            foreach (var q in _quiz.questions)
                if (q != null && (int)q.difficulty == d) filtered.Add(q);
            if (filtered.Count == 0) return;

            _questions = filtered;
            _difficulty = d;
            _index = 0;
            _score = 0;
            _correctCount = 0;
            _wrongCount = 0;
            _locked = false;

            _selectBox.gameObject.SetActive(false);
            _answersBox.gameObject.SetActive(true);
            RenderQuestion();
        }

        // ---------------------------------------------------------------
        // Rendu
        // ---------------------------------------------------------------

        private void RenderQuestion()
        {
            var q = _questions[_index];
            _locked = false;
            _counterText.text = $"Question {_index + 1} / {_questions.Count}";
            SetProgress((float)_index / _questions.Count);
            _questionText.text = q.question ?? string.Empty;
            _nextButton.gameObject.SetActive(false);

            for (int i = 0; i < _answerButtons.Length; i++)
            {
                bool has = q.answers != null && i < q.answers.Length && !string.IsNullOrEmpty(q.answers[i]);
                _answerButtons[i].gameObject.SetActive(has);
                if (!has) continue;

                _answerLabels[i].text = $"{(char)('A' + i)})  {q.answers[i]}";
                ResetAnswerStyle(i);
                _answerButtons[i].interactable = true;
            }
        }

        private void OnAnswer(int choice)
        {
            if (_locked) return;
            _locked = true;
            var q = _questions[_index];
            bool good = choice == q.correctIndex;

            for (int i = 0; i < _answerButtons.Length; i++)
            {
                if (!_answerButtons[i].gameObject.activeSelf) continue;
                _answerButtons[i].interactable = false;
                if (i == q.correctIndex) TintAnswer(i, AnswerGood);
                else if (i == choice) TintAnswer(i, AnswerBad);
                else FadeAnswer(i);
            }

            if (good)
            {
                _score++;
                _correctCount++;
                AudioManager.Instance?.Play(SfxId.RewardSmall);
            }
            else
            {
                _wrongCount++;
            }

            _nextLabel.text = _index + 1 >= _questions.Count ? "RÉSULTATS" : "QUESTION SUIVANTE";
            SetProgress((float)(_index + 1) / _questions.Count);
            _nextButton.gameObject.SetActive(true);
        }

        private void OnNext()
        {
            _index++;
            if (_index >= _questions.Count) Finish();
            else RenderQuestion();
        }

        private void Finish()
        {
            int total = _questions.Count;
            int percent = total > 0 ? Mathf.RoundToInt(_score * 100f / total) : 0;
            int gained = _manager != null
                ? _manager.RecordResult($"{_quiz.entryId}:{_difficulty}", _score, total) : 0;
            int best = _manager != null
                ? _manager.BestPercentForQuiz($"{_quiz.entryId}:{_difficulty}") : percent;
            AudioManager.Instance?.Play(SfxId.RewardSmall);

            _counterText.text = string.Empty;
            _questionText.text = string.Empty;
            _answersBox.gameObject.SetActive(false);
            _nextButton.gameObject.SetActive(false);
            _resultsBox.gameObject.SetActive(true);

            _resultTitle.text = "QUIZ TERMINÉ";
            _resultScore.text = $"{_score} / {total}   —   {percent} %";
            _resultRp.text = gained > 0 ? $"+{gained} RP" : "RP : 0";
            _resultRp.color = gained > 0 ? GoldC : Txt2;
            int energyGain = _manager != null ? _manager.LastQuizEnergyGain : 0;
            _resultDetail.text = $"Bonnes réponses : {_correctCount}\n" +
                $"Mauvaises réponses : {_wrongCount}\n" +
                $"Meilleur score : {best} %" +
                (energyGain > 0 ? "\n⚗ Énergie récupérée grâce au Quiz : +1" : string.Empty);
        }

        // ---------------------------------------------------------------
        // Styles
        // ---------------------------------------------------------------

        private static readonly string[] DiffNames = { "Facile", "Moyen", "Difficile", "Expert" };

        private static Color AnswerGood => WithAlpha(Ok, 0.55f);
        private static Color AnswerBad => WithAlpha(Danger, 0.55f);
        private static Color AnswerNormal => WithAlpha(PanelC, 0.85f);
        private static Color AnswerDim => WithAlpha(PanelC, 0.35f);

        private static Color PanelC
        {
            get
            {
                var t = UITheme.Instance;
                return t != null ? t.panelBackground : new Color(0.05f, 0.1f, 0.2f);
            }
        }
        private static Color Ok => UITheme.Instance != null ? UITheme.Instance.accent : new Color(0f, 1f, 0.63f);
        private static Color Danger => UITheme.Instance != null ? UITheme.Instance.danger : new Color(1f, 0.36f, 0.48f);
        private static Color TxtP => UITheme.Instance != null ? UITheme.Instance.textPrimary : new Color(0.91f, 0.96f, 1f);
        private static Color Txt2 => UITheme.Instance != null ? UITheme.Instance.textSecondary : new Color(0.56f, 0.64f, 0.78f);
        private static Color GoldC => UITheme.Instance != null ? UITheme.Instance.gold : new Color(1f, 0.79f, 0.3f);

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        private void TintAnswer(int i, Color c)
        {
            var img = _answerButtons[i].GetComponent<Image>();
            if (img != null) img.color = c;
        }

        private void FadeAnswer(int i)
        {
            var img = _answerButtons[i].GetComponent<Image>();
            if (img != null) img.color = AnswerDim;
        }

        private void ResetAnswerStyle(int i)
        {
            TintAnswer(i, AnswerNormal);
        }

        // ---------------------------------------------------------------
        // Construction du panneau
        // ---------------------------------------------------------------

        private GameObject BuildPanel(RectTransform root)
        {
            var go = new GameObject("QuizPopup", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = UiFactory.CreateImage(rt, "Dim", new Color(0f, 0.01f, 0.03f, 0.72f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = Vector2.zero;
            dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;

            // Panneau : ~56 % x ~66 % de l'ecran, centre.
            var panel = UiFactory.CreateRect("Panel", rt);
            panel.anchorMin = new Vector2(0.22f, 0.17f);
            panel.anchorMax = new Vector2(0.78f, 0.83f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = WithAlpha(PanelC, 0.97f);

            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.padding = new RectOffset(36, 36, 22, 22);

            // Titre + compteur
            _titleText = UiFactory.CreateText(panel, "Title", string.Empty, 26,
                TextAnchor.MiddleCenter, GoldC, title: true);
            LE(_titleText.gameObject, h: 36f);

            _counterText = UiFactory.CreateText(panel, "Counter", string.Empty, 18,
                TextAnchor.MiddleCenter, Txt2);
            LE(_counterText.gameObject, h: 26f);

            // Barre de progression du quiz.
            var track = UiFactory.CreateRect("ProgressTrack", panel);
            LE(track.gameObject, h: 10f);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = WithAlpha(PanelC, 0.8f);

            _progressFill = UiFactory.CreateRect("ProgressFill", track);
            _progressFill.anchorMin = Vector2.zero;
            _progressFill.anchorMax = new Vector2(0.001f, 1f);
            _progressFill.offsetMin = new Vector2(2f, 2f);
            _progressFill.offsetMax = new Vector2(-2f, -2f);
            var fillImg = _progressFill.gameObject.AddComponent<Image>();
            fillImg.color = GoldC;
            SetProgress(0f);

            // Etape 1 : choix de la difficulte.
            _selectBox = UiFactory.CreateRect("SelectBox", panel);
            LE(_selectBox.gameObject, fh: 1f);
            var slg = _selectBox.gameObject.AddComponent<VerticalLayoutGroup>();
            slg.spacing = 12f;
            slg.childAlignment = TextAnchor.MiddleCenter;
            slg.childForceExpandWidth = true;
            slg.childForceExpandHeight = false;
            slg.childControlWidth = true;
            slg.childControlHeight = true;

            var diffHint = UiFactory.CreateText(_selectBox, "DiffHint",
                "Choisissez votre niveau de difficulté", 19, TextAnchor.MiddleCenter, Txt2);
            LE(diffHint.gameObject, h: 30f);

            for (int d = 0; d < _diffButtons.Length; d++)
            {
                int captured = d;
                _diffButtons[d] = UiFactory.CreateButton(_selectBox, $"Diff_{d}", string.Empty,
                    () => OnDifficulty(captured), new Vector2(0f, 58f), 21,
                    UI.UITheme.ButtonRole.Secondary);
                LE(_diffButtons[d].gameObject, h: 58f);
                _diffLabels[d] = _diffButtons[d].GetComponentInChildren<Text>();
            }

            // Question
            _questionText = UiFactory.CreateText(panel, "Question", string.Empty, 21,
                TextAnchor.MiddleCenter, TxtP);
            _questionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _questionText.verticalOverflow = VerticalWrapMode.Overflow;
            LE(_questionText.gameObject, fh: 1f);

            // Reponses (4 boutons)
            _answersBox = UiFactory.CreateRect("Answers", panel);
            LE(_answersBox.gameObject, fh: 1.4f);
            var alg = _answersBox.gameObject.AddComponent<VerticalLayoutGroup>();
            alg.spacing = 10f;
            alg.childAlignment = TextAnchor.UpperCenter;
            alg.childForceExpandWidth = true;
            alg.childForceExpandHeight = false;
            alg.childControlWidth = true;
            alg.childControlHeight = true;

            for (int i = 0; i < _answerButtons.Length; i++)
            {
                int captured = i;
                _answerButtons[i] = UiFactory.CreateButton(_answersBox, $"Answer_{i}", string.Empty,
                    () => OnAnswer(captured), new Vector2(0f, 56f), 20,
                    UI.UITheme.ButtonRole.Secondary);
                LE(_answerButtons[i].gameObject, h: 56f);
                _answerLabels[i] = _answerButtons[i].GetComponentInChildren<Text>();
                _answerLabels[i].alignment = TextAnchor.MiddleLeft;
                var lrt = _answerLabels[i].rectTransform;
                lrt.offsetMin = new Vector2(18f, 0f);
                lrt.offsetMax = new Vector2(-18f, 0f);
            }

            // Bouton suivant / resultats
            _nextButton = UiFactory.CreateButton(panel, "NextButton", "QUESTION SUIVANTE",
                OnNext, new Vector2(0f, 58f), 22, UI.UITheme.ButtonRole.Primary);
            LE(_nextButton.gameObject, h: 58f);
            _nextLabel = _nextButton.GetComponentInChildren<Text>();

            // Boite resultats (masquee)
            _resultsBox = UiFactory.CreateRect("Results", panel);
            LE(_resultsBox.gameObject, fh: 1f);
            var rvt = _resultsBox.gameObject.AddComponent<VerticalLayoutGroup>();
            rvt.spacing = 14f;
            rvt.childAlignment = TextAnchor.MiddleCenter;
            rvt.childForceExpandWidth = true;
            rvt.childForceExpandHeight = false;
            rvt.childControlWidth = true;
            rvt.childControlHeight = true;

            _resultTitle = UiFactory.CreateText(_resultsBox, "ResultTitle", "QUIZ TERMINÉ", 30,
                TextAnchor.MiddleCenter, GoldC, title: true);
            LE(_resultTitle.gameObject, h: 44f);

            _resultScore = UiFactory.CreateText(_resultsBox, "ResultScore", string.Empty, 34,
                TextAnchor.MiddleCenter, TxtP, title: true);
            LE(_resultScore.gameObject, h: 48f);

            _resultRp = UiFactory.CreateText(_resultsBox, "ResultRp", string.Empty, 26,
                TextAnchor.MiddleCenter, GoldC, title: true);
            LE(_resultRp.gameObject, h: 38f);

            _resultDetail = UiFactory.CreateText(_resultsBox, "ResultDetail", string.Empty, 19,
                TextAnchor.MiddleCenter, Txt2);
            LE(_resultDetail.gameObject, h: 90f);

            _finishButton = UiFactory.CreateButton(_resultsBox, "FinishButton", "TERMINER",
                Close, new Vector2(0f, 58f), 22, UI.UITheme.ButtonRole.Primary);
            LE(_finishButton.gameObject, h: 58f);

            _resultsBox.gameObject.SetActive(false);
            _selectBox.gameObject.SetActive(false);
            _answersBox.gameObject.SetActive(false);

            // Bouton X : coin superieur droit du panneau (anchors relatifs -> responsive).
            var closeX = UiFactory.CreateButton(rt, "CloseX", "×", Close,
                new Vector2(44f, 44f), 24, UI.UITheme.ButtonRole.Secondary);
            var xrt = (RectTransform)closeX.transform;
            xrt.anchorMin = new Vector2(0.78f, 0.83f);
            xrt.anchorMax = new Vector2(0.78f, 0.83f);
            xrt.pivot = new Vector2(1f, 1f);
            xrt.anchoredPosition = new Vector2(-14f, -14f);
            xrt.sizeDelta = new Vector2(44f, 44f);
            var xLabel = closeX.GetComponentInChildren<Text>();
            if (xLabel != null) xLabel.fontStyle = FontStyle.Bold;

            // Bouton retour : bas de la popup, alternative au X (annule le quiz).
            var back = UiFactory.CreateButton(rt, "BackButton", "< RETOUR", Close,
                new Vector2(220f, 46f), 18, UI.UITheme.ButtonRole.Secondary);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 20f);
            brt.sizeDelta = new Vector2(220f, 46f);

            return go;
        }

        /// <summary>Touche Echap (PC) : ferme la popup comme le bouton X.</summary>
        private void Update()
        {
            if (_closing || _panel == null || !_panel.activeSelf) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void Close()
        {
            if (_closing) return;
            _closing = true;
            StartCoroutine(CloseRoutine());
        }

        /// <summary>Fade out leger puis fermeture reelle (retour a la fiche Codex).</summary>
        private System.Collections.IEnumerator CloseRoutine()
        {
            var rt = _panel.GetComponent<RectTransform>();
            yield return UI.UIAnim.FadeOut(rt);
            _panel.SetActive(false);
            _closing = false;
            _onClosed?.Invoke();
        }

        /// <summary>Met a jour la largeur de la barre de progression (0-1).</summary>
        private void SetProgress(float frac)
        {
            if (_progressFill == null) return;
            _progressFill.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
        }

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
    }
}
