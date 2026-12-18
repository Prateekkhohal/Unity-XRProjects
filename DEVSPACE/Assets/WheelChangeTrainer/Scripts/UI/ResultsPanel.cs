using System.Collections;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

// 04_Results: a glanceable debrief. One verdict, three tiles (Safety / Order / Technique), the top two things to fix
// with why and how, and a Details page (every mistake, all five nuts, time per step). Practice (Easy) is never a fail.
public class ResultsPanel : MonoBehaviour
{
    [SerializeField] VirtualTrainer m_Trainer;
    [SerializeField] SceneFader m_Fader;
    [SerializeField] DifficultySettings m_DefaultSettings;
    [SerializeField] TMP_Text m_Headline;
    [SerializeField] TMP_Text m_Score;
    [SerializeField] TMP_Text[] m_Tiles;
    [SerializeField] TMP_Text m_TopMistakes;
    [SerializeField, Tooltip("Under the tiles: what went right.")] TMP_Text m_DoneWell;
    [SerializeField] GameObject m_Summary;
    [SerializeField] GameObject m_Details;
    [SerializeField] TMP_Text m_DetailsButtonLabel;
    [SerializeField] TMP_Text m_AllMistakes;
    [SerializeField] TMP_Text m_Nuts;
    [SerializeField] TMP_Text m_Steps;
    [SerializeField] TrainerLine m_PassLine = new TrainerLine();
    [SerializeField] TrainerLine m_NotesLine = new TrainerLine();
    [SerializeField] TrainerLine m_FailLine = new TrainerLine();
    [SerializeField] string m_FirstScene = "01_MakeSafe";
    [SerializeField] string m_LobbyScene = "00_Lobby";

    static readonly Color k_Good = new Color(0.45f, 0.9f, 0.5f);
    static readonly Color k_Bad = new Color(1f, 0.5f, 0.4f);

    IEnumerator Start()
    {
        if (!TrainingSession.Started)
            TrainingSession.Begin(m_DefaultSettings);
        TrainingSession.Finish();
        var settings = TrainingSession.Settings;
        var practice = !settings.Scored;
        var pass = TrainingSession.Passed;
        var mistakes = TrainingSession.Mistakes;
        var t = TrainingSession.Duration;

        m_Headline.text = practice ? "Practice run complete" : pass ? "PASSED" : "NOT YET";
        m_Headline.color = practice || pass ? k_Good : k_Bad;
        m_Score.text = practice ? $"{settings.Title}  ·  {(int)t / 60}m {(int)t % 60:00}s" : $"{TrainingSession.Score}<size=60%> / 100   ·   {settings.Title}  ·  {(int)t / 60}m {(int)t % 60:00}s</size>";

        Tile(0, "SAFETY", mistakes.Count(m => m.Category == MistakeCategory.Safety));
        Tile(1, "ORDER", mistakes.Count(m => m.Category == MistakeCategory.Order));
        Tile(2, "TECHNIQUE", mistakes.Count(m => m.Category == MistakeCategory.Technique || m.Category == MistakeCategory.Tool));

        var sb = new StringBuilder();
        if (mistakes.Count == 0)
            sb.Append("<color=#73E680>Nothing to fix. That was textbook.</color>");
        // repeats of one mistake are one lesson
        var groups = mistakes.GroupBy(m => m.Type).OrderBy(g => g.First().Category).ToList();
        foreach (var g in groups.Take(2))
        {
            var m = g.First();
            var times = g.Count() > 1 ? $"  ×{g.Count()}" : "";
            sb.Append($"<color=#FF8066><b>{m.Title}{times}</b></color>\n<size=85%>{m.Why}\n<color=#4FD8FF>Next time:</color> {m.Fix}</size>\n\n");
        }
        if (groups.Count > 2)
            sb.Append($"<size=80%><color=#8A9099>+{groups.Count - 2} more in Details</color></size>\n\n");
        m_TopMistakes.text = sb.ToString();
        sb.Clear();
        DoneWell(sb, mistakes);
        m_DoneWell.text = sb.ToString();

        sb.Clear();
        foreach (var m in mistakes)
            sb.AppendLine($"<color=#FF8066>{m.Title}</color>  <size=80%><color=#8A9099>{Pretty(m.Step)} at {(int)m.Time / 60}:{(int)m.Time % 60:00}</color></size>");
        m_AllMistakes.text = mistakes.Count == 0 ? "<color=#73E680>No mistakes.</color>" : sb.ToString();

        sb.Clear();
        if (TrainingSession.Nuts.Count == 0)
            sb.Append("<color=#8A9099>The wheel nuts were not torqued.</color>");
        foreach (var n in TrainingSession.Nuts.OrderBy(n => n.Stud))
        {
            var ok = n.TorqueNm >= TrainingSession.NutSpecMin && n.TorqueNm <= TrainingSession.NutOverTorque;
            sb.AppendLine($"Nut {n.Stud}   <color={(ok ? "#73E680" : "#FF8066")}>{n.TorqueNm:F0} Nm</color>   <size=80%><color=#8A9099>tightened #{n.TorqueOrder}</color></size>");
        }
        m_Nuts.text = sb.ToString();

        sb.Clear();
        foreach (var s in TrainingSession.Steps.Where(s => s.End >= 0f))
            sb.AppendLine($"{s.Title}<pos=78%>{s.End - s.Start:F0}s{(s.Hints > 0 ? $" <color=#FFC726>·{s.Hints} hint</color>" : "")}");
        m_Steps.text = sb.Length == 0 ? "<color=#8A9099>No steps finished.</color>" : sb.ToString();

        ShowDetails(false);
        yield return new WaitForSeconds(1.5f);
        m_Trainer.Speak(mistakes.Count == 0 ? m_PassLine : pass || practice ? m_NotesLine : m_FailLine);
    }

    // Specific credit for what went right, so a good run reads as more than an empty list.
    static void DoneWell(StringBuilder sb, System.Collections.Generic.IReadOnlyList<TrainingSession.Mistake> mistakes)
    {
        var good = new System.Collections.Generic.List<string>();
        if (!mistakes.Any(m => m.Category == MistakeCategory.Safety))
            good.Add("Car made safe before any lifting");
        var nuts = TrainingSession.Nuts;
        if (nuts.Count == 5 && nuts.All(n => n.TorqueNm >= TrainingSession.NutSpecMin && n.TorqueNm <= TrainingSession.NutOverTorque))
            good.Add("All five nuts torqued to spec");
        if (nuts.Count == 5 && !mistakes.Any(m => m.Type == MistakeType.StarPattern))
            good.Add("Tightened in a star pattern");
        if (TrainingSession.Steps.All(s => s.Hints == 0))
            good.Add("No hints needed");
        if (good.Count == 0)
            return;
        sb.Append("<color=#4FD8FF>DONE WELL</color>\n");
        foreach (var g in good)
            sb.Append($"<color=#73E680>+</color>  {g}\n");
    }

    void Tile(int i, string name, int count) =>
        m_Tiles[i].text = $"<size=45%>{name}</size>\n{(count == 0 ? "<color=#73E680>✓</color>" : $"<color=#FF8066>{count} to fix</color>")}";

    static string Pretty(TrainingStep step) => System.Text.RegularExpressions.Regex.Replace(step.ToString(), "(?<!^)([A-Z])", " $1");

    public void ToggleDetails() => ShowDetails(!m_Details.activeSelf);

    void ShowDetails(bool on)
    {
        m_Details.SetActive(on);
        m_Summary.SetActive(!on);
        m_DetailsButtonLabel.text = on ? "SUMMARY" : "DETAILS";
    }

    public void Retry()
    {
        TrainingSession.Begin(TrainingSession.Settings);
        m_Fader.CloseScene(m_FirstScene);
    }

    public void MainMenu() => m_Fader.CloseScene(m_LobbyScene);
}
