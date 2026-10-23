using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WheelChangeTrainer
{
    /// <summary>World-space HUD: branding, step x/n, instruction, hint, timer, score, alerts, progress.</summary>
    public class InstructionPanel : MonoBehaviour
    {
        [SerializeField] GameObject contentRoot;
        [SerializeField] TMP_Text headerText;
        [SerializeField] TMP_Text stepCounterText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text instructionText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] TMP_Text alertText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] Image panelBackground;
        [SerializeField] Image accentBar;
        [SerializeField] Image logoImage;
        [SerializeField] float alertDuration = 3.5f;
        [SerializeField] bool hideOnComplete = true;

        TrainingManager m_Manager;
        float m_AlertUntil;
        float m_ProgressWidth;
        Color m_Error = new Color(0.95f, 0.27f, 0.27f);
        Color m_Accent = new Color(1f, 0.74f, 0.1f);
        Color m_Success = new Color(0.2f, 0.8f, 0.4f);

        void Start()
        {
            m_Manager = TrainingManager.Instance;
            if (progressFill) m_ProgressWidth = progressFill.sizeDelta.x;

            if (m_Manager == null)
            {
                Debug.LogWarning("[Training] InstructionPanel found no TrainingManager.");
                return;
            }

            m_Manager.StepChanged += OnStep;
            m_Manager.HintShown += OnHint;
            m_Manager.MistakeMade += OnMistake;
            m_Manager.NoticeShown += OnNotice;
            m_Manager.ScoreChanged += OnScore;
            m_Manager.SessionStarted += OnSessionStarted;
            m_Manager.SessionCompleted += OnComplete;

            ApplyBranding(m_Manager.Branding);
            ShowIdle();
        }

        void OnDestroy()
        {
            if (m_Manager == null) return;
            m_Manager.StepChanged -= OnStep;
            m_Manager.HintShown -= OnHint;
            m_Manager.MistakeMade -= OnMistake;
            m_Manager.NoticeShown -= OnNotice;
            m_Manager.ScoreChanged -= OnScore;
            m_Manager.SessionStarted -= OnSessionStarted;
            m_Manager.SessionCompleted -= OnComplete;
        }

        void ApplyBranding(BrandingConfig b)
        {
            if (b == null) return;
            m_Error = b.errorColor;
            m_Accent = b.accentColor;
            m_Success = b.successColor;
            if (headerText) headerText.text = $"{b.companyName}  |  {b.productName}";
            if (panelBackground) panelBackground.color = b.panelColor;
            if (accentBar) accentBar.color = b.primaryColor;
            if (progressFill)
            {
                var img = progressFill.GetComponent<Image>();
                if (img) img.color = b.primaryColor;
            }
            if (logoImage)
            {
                logoImage.sprite = b.logo;
                logoImage.enabled = b.logo != null;
            }
            foreach (var t in new[] { stepCounterText, timerText, scoreText, titleText, instructionText })
                if (t) t.color = b.textColor;
            if (hintText) hintText.color = b.accentColor;
        }

        void ShowIdle()
        {
            var p = m_Manager.Procedure;
            Set(stepCounterText, "");
            Set(timerText, "");
            Set(scoreText, "");
            Set(titleText, p ? p.title : "Training");
            Set(instructionText, (p ? p.description + "\n\n" : "") + "Press GUIDED to learn, or ASSESSMENT to be scored without help.");
            Set(hintText, "");
            Set(alertText, "");
            SetProgress(0f);
        }

        void OnSessionStarted()
        {
            if (contentRoot) contentRoot.SetActive(true);
            Set(scoreText, $"{m_Manager.Mode}");
        }

        void OnStep(StepDefinition step, int index, int count)
        {
            Set(stepCounterText, $"Step {index + 1} / {count}");
            Set(titleText, step.title);
            Set(instructionText, step.instruction);
            Set(hintText, "");
            SetProgress(index / (float)count);
        }

        void OnHint(string hint) => Set(hintText, $"Hint: {hint}");

        void OnMistake(string message, MistakeType type) => ShowAlert($"<b>{Pretty(type)}</b>  {message}", m_Error);

        void OnNotice(string message) => ShowAlert(message, m_Accent);

        void OnScore(float score, float max)
        {
            Set(scoreText, $"{m_Manager.Mode}  |  {score:0} / {max:0}");
        }

        void OnComplete(SessionResult result)
        {
            SetProgress(1f);
            Set(titleText, result.passed ? "Procedure complete" : "Procedure complete - below pass mark");
            Set(instructionText, $"Score {result.percent:0}%  |  {result.mistakes.Count} mistakes  |  {FormatTime(result.durationSeconds)}");
            ShowAlert(result.passed ? "PASSED" : "NOT PASSED", result.passed ? m_Success : m_Error);
            if (hideOnComplete && contentRoot) contentRoot.SetActive(false);
        }

        void Update()
        {
            if (m_Manager != null && m_Manager.IsRunning)
                Set(timerText, FormatTime(m_Manager.ElapsedTime));

            if (alertText && alertText.text.Length > 0 && Time.time > m_AlertUntil)
            {
                var c = alertText.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 2f);
                alertText.color = c;
                if (c.a <= 0f) alertText.text = "";
            }
        }

        void ShowAlert(string message, Color color)
        {
            if (!alertText) return;
            alertText.text = message;
            alertText.color = color;
            m_AlertUntil = Time.time + alertDuration;
        }

        void SetProgress(float p)
        {
            if (!progressFill) return;
            var size = progressFill.sizeDelta;
            size.x = m_ProgressWidth * Mathf.Clamp01(p);
            progressFill.sizeDelta = size;
        }

        static void Set(TMP_Text t, string s)
        {
            if (t) t.text = s;
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60:00}:{s % 60:00}";
        }

        static string Pretty(MistakeType t)
        {
            switch (t)
            {
                case MistakeType.WrongOrder: return "Wrong order";
                case MistakeType.WrongTool: return "Wrong tool";
                case MistakeType.OverTorque: return "Over-torque";
                case MistakeType.PatternViolation: return "Pattern";
                case MistakeType.DroppedPart: return "Dropped";
                case MistakeType.SafetyViolation: return "Safety";
                case MistakeType.WrongPart: return "Wrong part";
                default: return "Mistake";
            }
        }
    }
}
