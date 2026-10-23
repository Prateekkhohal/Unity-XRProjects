using System.Text;
using TMPro;
using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>End-of-session debrief: score, pass/fail, per-step breakdown and every mistake.</summary>
    public class ResultsPanel : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text headlineText;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text stepsText;
        [SerializeField] TMP_Text mistakesText;

        TrainingManager m_Manager;

        void Start()
        {
            if (root) root.SetActive(false);
            m_Manager = TrainingManager.Instance;
            if (m_Manager != null) m_Manager.SessionCompleted += Show;
        }

        void OnDestroy()
        {
            if (m_Manager != null) m_Manager.SessionCompleted -= Show;
        }

        public void Show(SessionResult r)
        {
            if (root) root.SetActive(true);
            var b = m_Manager != null ? m_Manager.Branding : null;

            if (headlineText)
            {
                headlineText.text = r.passed ? "PASSED" : "NOT YET COMPETENT";
                if (b) headlineText.color = r.passed ? b.successColor : b.errorColor;
            }

            if (scoreText)
            {
                int s = Mathf.FloorToInt(r.durationSeconds);
                scoreText.text = $"{r.percent:0}%   ({r.score:0} / {r.maxScore:0})\n{r.mode} mode  |  {s / 60:00}:{s % 60:00}  |  {r.mistakes.Count} mistakes";
            }

            if (stepsText)
            {
                var sb = new StringBuilder();
                foreach (var st in r.steps)
                {
                    sb.Append(st.score >= st.maxScore ? "<color=#4CD07D>OK</color>  " : "<color=#F2B01E>--</color>  ");
                    sb.Append(st.title);
                    sb.Append($"  <alpha=#88>{st.score:0}/{st.maxScore}  {st.durationSeconds:0}s");
                    if (st.hints > 0) sb.Append($"  hints {st.hints}");
                    sb.AppendLine("<alpha=#FF>");
                }
                stepsText.text = sb.ToString();
            }

            if (mistakesText)
            {
                if (r.mistakes.Count == 0) mistakesText.text = "No mistakes. Clean run.";
                else
                {
                    var sb = new StringBuilder("<b>Mistakes</b>\n");
                    foreach (var m in r.mistakes) sb.AppendLine($"- [{m.type}] {m.message}");
                    mistakesText.text = sb.ToString();
                }
            }
        }

        public void Hide()
        {
            if (root) root.SetActive(false);
        }
    }
}
