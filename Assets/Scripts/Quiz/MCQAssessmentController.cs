using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ElectroLab.Quiz
{
    [Serializable]
    public class MCQQuestion
    {
        [TextArea(2, 4)]
        public string questionText;
        public string[] options = new string[4];
        [Range(0, 3)]
        public int correctOptionIndex;
        [TextArea(2, 4)]
        public string explanation;

        public MCQQuestion() { }

        public MCQQuestion(string qText, string optA, string optB, string optC, string optD, int correctIdx, string expl)
        {
            questionText = qText;
            options = new string[] { optA, optB, optC, optD };
            correctOptionIndex = correctIdx;
            explanation = expl;
        }
    }

    /// <summary>
    /// Interactive world-space Multiple Choice Question assessment controller for ElectroLab.
    /// Supports VR Ray Interactor selection via TrackedDeviceGraphicRaycaster and desktop mouse clicks.
    /// </summary>
    public class MCQAssessmentController : MonoBehaviour
    {
        [Header("Assessment Information")]
        [SerializeField] private string assessmentTitle = "PN & ZENER DIODE KNOWLEDGE ASSESSMENT";
        [SerializeField] private string assessmentSubtitle = "Laboratory Knowledge Evaluation";
        [TextArea(2, 4)]
        [SerializeField] private string experimentOverview = "";
        [TextArea(3, 6)]
        [SerializeField] private string topicsCovered = "";

        [Header("Question Bank")]
        [SerializeField] private List<MCQQuestion> questionList = new List<MCQQuestion>();

        [Header("UI Panels")]
        [SerializeField] private GameObject panelIntro;
        [SerializeField] private GameObject panelQuestion;
        [SerializeField] private GameObject panelResult;

        [Header("Intro Screen Elements")]
        [SerializeField] private TextMeshProUGUI textIntroTitle;
        [SerializeField] private TextMeshProUGUI textIntroSubtitle;
        [SerializeField] private TextMeshProUGUI textIntroOverview;
        [SerializeField] private TextMeshProUGUI textIntroTopics;
        [SerializeField] private TextMeshProUGUI textIntroMeta;
        [SerializeField] private Button btnStartQuiz;

        [Header("Question Screen Elements")]
        [SerializeField] private TextMeshProUGUI textStationHeader;
        [SerializeField] private TextMeshProUGUI textProgress;
        [SerializeField] private TextMeshProUGUI textQuestion;
        [SerializeField] private Button[] optionButtons = new Button[4];
        [SerializeField] private TextMeshProUGUI[] optionTexts = new TextMeshProUGUI[4];
        [SerializeField] private Image[] optionBackgrounds = new Image[4];

        [Header("Feedback Card Elements")]
        [SerializeField] private GameObject feedbackCard;
        [SerializeField] private TextMeshProUGUI textFeedbackBanner;
        [SerializeField] private TextMeshProUGUI textExplanation;
        [SerializeField] private Button btnNextQuestion;
        [SerializeField] private TextMeshProUGUI textNextButtonLabel;

        [Header("Result Screen Elements")]
        [SerializeField] private TextMeshProUGUI textResultTitle;
        [SerializeField] private TextMeshProUGUI textScoreValue;
        [SerializeField] private TextMeshProUGUI textScorePercentage;
        [SerializeField] private TextMeshProUGUI textFeedbackSummary;
        [SerializeField] private Button btnRetryQuiz;

        [Header("Color Palette")]
        [SerializeField] private Color colorNormalOption = new Color(0.08f, 0.18f, 0.32f, 0.95f);
        [SerializeField] private Color colorCorrectOption = new Color(0.12f, 0.65f, 0.28f, 1.0f);
        [SerializeField] private Color colorIncorrectOption = new Color(0.80f, 0.16f, 0.16f, 1.0f);
        [SerializeField] private Color colorHighlightCorrect = new Color(0.12f, 0.58f, 0.25f, 0.90f);
        [SerializeField] private Color colorBannerCorrect = new Color(0.15f, 0.90f, 0.38f, 1.0f);
        [SerializeField] private Color colorBannerIncorrect = new Color(1.0f, 0.28f, 0.28f, 1.0f);

        private int currentQuestionIndex = 0;
        private int correctAnswersCount = 0;
        private bool hasAnsweredCurrent = false;

        public int CurrentQuestionIndex => currentQuestionIndex;
        public int TotalQuestions => questionList.Count;
        public int Score => correctAnswersCount;

        private void Awake()
        {
            WireButtons();
        }

        private void Start()
        {
            ShowIntroScreen();
        }

        public void Configure(string title, string subtitle, string overview, string topics, List<MCQQuestion> questions)
        {
            assessmentTitle = title;
            assessmentSubtitle = subtitle;
            experimentOverview = overview;
            topicsCovered = topics;
            questionList = questions != null ? new List<MCQQuestion>(questions) : new List<MCQQuestion>();
            UpdateIntroText();
        }

        private void WireButtons()
        {
            if (btnStartQuiz != null)
            {
                btnStartQuiz.onClick.RemoveListener(OnStartQuizClicked);
                btnStartQuiz.onClick.AddListener(OnStartQuizClicked);
            }

            if (btnNextQuestion != null)
            {
                btnNextQuestion.onClick.RemoveListener(OnNextQuestionClicked);
                btnNextQuestion.onClick.AddListener(OnNextQuestionClicked);
            }

            if (btnRetryQuiz != null)
            {
                btnRetryQuiz.onClick.RemoveListener(OnRetryQuizClicked);
                btnRetryQuiz.onClick.AddListener(OnRetryQuizClicked);
            }

            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                if (optionButtons[i] != null)
                {
                    optionButtons[i].onClick.RemoveAllListeners();
                    optionButtons[i].onClick.AddListener(() => OnOptionSelected(index));
                }
            }
        }

        public void ShowIntroScreen()
        {
            if (panelIntro != null) panelIntro.SetActive(true);
            if (panelQuestion != null) panelQuestion.SetActive(false);
            if (panelResult != null) panelResult.SetActive(false);

            UpdateIntroText();
        }

        private void UpdateIntroText()
        {
            if (textIntroTitle != null) textIntroTitle.text = assessmentTitle;
            if (textIntroSubtitle != null) textIntroSubtitle.text = assessmentSubtitle;
            if (textIntroOverview != null) textIntroOverview.text = experimentOverview;
            if (textIntroTopics != null) textIntroTopics.text = topicsCovered;
            if (textIntroMeta != null)
            {
                textIntroMeta.text = string.Format(
                    "<b>Assessment Format:</b>  {0} Technical Questions   •   4 Options (A, B, C, D)   •   <b>80% Mastery Benchmark</b>",
                    questionList.Count);
            }
        }

        public void OnStartQuizClicked()
        {
            currentQuestionIndex = 0;
            correctAnswersCount = 0;
            hasAnsweredCurrent = false;

            if (panelIntro != null) panelIntro.SetActive(false);
            if (panelQuestion != null) panelQuestion.SetActive(true);
            if (panelResult != null) panelResult.SetActive(false);

            DisplayCurrentQuestion();
        }

        private void DisplayCurrentQuestion()
        {
            if (questionList == null || questionList.Count == 0 || currentQuestionIndex >= questionList.Count)
            {
                ShowResultScreen();
                return;
            }

            hasAnsweredCurrent = false;
            MCQQuestion q = questionList[currentQuestionIndex];

            if (textStationHeader != null) textStationHeader.text = assessmentTitle;
            if (textProgress != null)
                textProgress.text = string.Format("QUESTION {0} OF {1}", currentQuestionIndex + 1, questionList.Count);

            if (textQuestion != null) textQuestion.text = q.questionText;

            string[] prefixes = new string[] { "A)  ", "B)  ", "C)  ", "D)  " };
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (i < q.options.Length)
                {
                    if (optionButtons[i] != null)
                    {
                        optionButtons[i].gameObject.SetActive(true);
                        optionButtons[i].interactable = true;
                    }
                    if (optionTexts[i] != null)
                    {
                        optionTexts[i].text = prefixes[i] + q.options[i];
                    }
                    if (optionBackgrounds[i] != null)
                    {
                        optionBackgrounds[i].color = colorNormalOption;
                    }
                }
                else
                {
                    if (optionButtons[i] != null) optionButtons[i].gameObject.SetActive(false);
                }
            }

            if (feedbackCard != null) feedbackCard.SetActive(false);
        }

        public void OnOptionSelected(int selectedIndex)
        {
            if (hasAnsweredCurrent) return;
            hasAnsweredCurrent = true;

            MCQQuestion q = questionList[currentQuestionIndex];
            bool isCorrect = (selectedIndex == q.correctOptionIndex);

            if (isCorrect)
            {
                correctAnswersCount++;
                if (selectedIndex >= 0 && selectedIndex < optionBackgrounds.Length && optionBackgrounds[selectedIndex] != null)
                {
                    optionBackgrounds[selectedIndex].color = colorCorrectOption;
                }
            }
            else
            {
                if (selectedIndex >= 0 && selectedIndex < optionBackgrounds.Length && optionBackgrounds[selectedIndex] != null)
                {
                    optionBackgrounds[selectedIndex].color = colorIncorrectOption;
                }

                // Highlight correct option in green
                if (q.correctOptionIndex >= 0 && q.correctOptionIndex < optionBackgrounds.Length && optionBackgrounds[q.correctOptionIndex] != null)
                {
                    optionBackgrounds[q.correctOptionIndex].color = colorHighlightCorrect;
                }
            }

            // Lock option buttons for current question
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null) optionButtons[i].interactable = false;
            }

            // Show feedback card
            if (feedbackCard != null)
            {
                feedbackCard.SetActive(true);

                if (textFeedbackBanner != null)
                {
                    textFeedbackBanner.text = isCorrect ? "[CORRECT]  Well Done!" : "[INCORRECT]  Review the Concept:";
                    textFeedbackBanner.color = isCorrect ? colorBannerCorrect : colorBannerIncorrect;
                }

                if (textExplanation != null)
                {
                    textExplanation.text = q.explanation;
                }

                if (textNextButtonLabel != null)
                {
                    textNextButtonLabel.text = (currentQuestionIndex + 1 < questionList.Count) ? "NEXT QUESTION" : "VIEW RESULTS";
                }
            }
        }

        public void OnNextQuestionClicked()
        {
            currentQuestionIndex++;
            if (currentQuestionIndex < questionList.Count)
            {
                DisplayCurrentQuestion();
            }
            else
            {
                ShowResultScreen();
            }
        }

        public void ShowResultScreen()
        {
            if (panelIntro != null) panelIntro.SetActive(false);
            if (panelQuestion != null) panelQuestion.SetActive(false);
            if (panelResult != null) panelResult.SetActive(true);

            int total = questionList.Count;
            float percent = total > 0 ? ((float)correctAnswersCount / total) * 100.0f : 0f;

            if (textResultTitle != null) textResultTitle.text = assessmentTitle + " RESULTS";
            if (textScoreValue != null) textScoreValue.text = string.Format("{0} / {1}", correctAnswersCount, total);
            if (textScorePercentage != null) textScorePercentage.text = string.Format("{0:F0}% SCORE", percent);

            if (textFeedbackSummary != null)
            {
                if (percent >= 80f)
                {
                    textFeedbackSummary.text = "OUTSTANDING MASTERY!\nYou have demonstrated comprehensive theoretical and practical understanding of this experiment's principles and telemetry.";
                    textFeedbackSummary.color = colorBannerCorrect;
                }
                else if (percent >= 60f)
                {
                    textFeedbackSummary.text = "GOOD PROGRESS!\nYou understand the core concepts well. Review the live display curves and circuit meters to achieve full 80%+ mastery.";
                    textFeedbackSummary.color = new Color(1.0f, 0.85f, 0.2f, 1.0f);
                }
                else
                {
                    textFeedbackSummary.text = "PRACTICE RECOMMENDED\nObserve the live experiment display curves and meter readouts during circuit operation, then retry the assessment.";
                    textFeedbackSummary.color = colorBannerIncorrect;
                }
            }
        }

        public void OnRetryQuizClicked()
        {
            OnStartQuizClicked();
        }
    }
}
