using System.Collections;
using UnityEngine;

// 00_Lobby: Ravi's welcome, then Easy / Medium / Hard start the training with that difficulty.
public class LobbyMenu : MonoBehaviour
{
    [SerializeField] VirtualTrainer m_Trainer;
    [SerializeField] SceneFader m_Fader;
    [SerializeField] string m_FirstScene = "01_MakeSafe";
    [SerializeField] DifficultySettings m_Easy;
    [SerializeField] DifficultySettings m_Medium;
    [SerializeField] DifficultySettings m_Hard;
    [SerializeField] TrainerLine m_Welcome = new TrainerLine();
    [SerializeField] TrainerLine m_EasyLine = new TrainerLine();
    [SerializeField] TrainerLine m_MediumLine = new TrainerLine();
    [SerializeField] TrainerLine m_HardLine = new TrainerLine();
    [SerializeField, Min(0f)] float m_WelcomeDelay = 1.5f;

    bool m_Starting;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(m_WelcomeDelay);
        m_Trainer.Speak(m_Welcome);
    }

    public void StartEasy() => Begin(m_Easy, m_EasyLine);
    public void StartMedium() => Begin(m_Medium, m_MediumLine);
    public void StartHard() => Begin(m_Hard, m_HardLine);

    void Begin(DifficultySettings settings, TrainerLine line)
    {
        if (m_Starting)
            return;
        m_Starting = true;
        TrainingSession.Begin(settings);
        m_Trainer.Speak(line);
        StartCoroutine(Load(line.clip != null ? line.clip.length : 1.5f));
    }

    IEnumerator Load(float delay)
    {
        yield return new WaitForSeconds(delay);
        m_Fader.CloseScene(m_FirstScene);
    }
}
