using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// One per chapter scene: runs its steps in order, records timings and mistakes, and loads the next scene when done.
public class ChapterFlow : MonoBehaviour
{
    [Serializable]
    public class StepDefinition
    {
        public TrainingStep step;
        public string title;
        [Tooltip("Short imperative for the hand popup, e.g. \"Pull the handbrake up\".")] public string action;
        [TextArea] public string instruction;
        [Tooltip("One plain sentence on why this step matters, shown under the action.")] public string why;
        public TrainerLine intro = new TrainerLine();
        public TrainerLine hint = new TrainerLine();
        [Tooltip("Parts that glow for this step.")] public Highlightable[] highlights = Array.Empty<Highlightable>();
        [Tooltip("Animated arrows showing the motion for this step.")] public MotionHint[] motions = Array.Empty<MotionHint>();
    }

    [SerializeField] string m_ChapterTitle;
    [SerializeField] StepDefinition[] m_Steps = Array.Empty<StepDefinition>();
    [SerializeField] SceneFader m_Fader;
    [SerializeField] string m_NextScene;
    [SerializeField, Tooltip("Shown on the chapter-complete card, e.g. \"Remove the wheel\".")] string m_NextChapterTitle;
    [SerializeField, Min(0f)] float m_ChapterCardTime = 4f;
    [SerializeField, Tooltip("Used when the scene is played directly, without the lobby.")] DifficultySettings m_DefaultSettings;
    [SerializeField] MistakeCatalog m_Catalog;
    [SerializeField, Min(0f)] float m_StartDelay = 1.5f;
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_StepCompleteClip;
    [SerializeField] AudioClip m_MistakeClip;

    public event Action<StepDefinition, int, int> StepStarted;
    public event Action<StepDefinition> StepCompleted;
    public event Action<StepDefinition> HintShown;
    public event Action<TrainerLine> TrainerSpeak;
    public event Action<MistakeCatalog.Entry> MistakeMade;
    public event Action ChapterCompleted;

    readonly HashSet<TrainingStep> m_DoneEarly = new HashSet<TrainingStep>();
    int m_Index = -1;
    Coroutine m_IdleHint;

    public string ChapterTitle => m_ChapterTitle;
    public string NextChapterTitle => m_NextChapterTitle;
    public float ChapterStartTime { get; private set; }
    public DifficultySettings Settings => TrainingSession.Settings;
    public StepDefinition Current => m_Index >= 0 && m_Index < m_Steps.Length ? m_Steps[m_Index] : null;
    public int StepIndex => m_Index;
    public int StepCount => m_Steps.Length;
    public bool IsCurrent(TrainingStep step) => Current != null && Current.step == step;
    public bool Contains(TrainingStep step) => IndexOf(step) >= 0;
    public bool IsDone(TrainingStep step) => m_DoneEarly.Contains(step) || IndexOf(step) < m_Index;

    void Awake()
    {
        if (!TrainingSession.Started)
            TrainingSession.Begin(m_DefaultSettings);
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(m_StartDelay);
        m_Index = 0;
        EnterStep();
    }

    public void Complete(TrainingStep step)
    {
        if (IsCurrent(step))
        {
            Advance();
            return;
        }
        var index = IndexOf(step);
        if (index > m_Index && m_DoneEarly.Add(step) && m_Index >= 0)
            Mistake(Current.step, MistakeType.OutOfOrder);
    }

    public void Mistake(TrainingStep step, MistakeType type)
    {
        var entry = m_Catalog.Get(type);
        if (entry == null)
        {
            Debug.LogWarning($"[Training] No catalog entry for {type}");
            return;
        }
        TrainingSession.RecordMistake(step, entry);
        Play(m_MistakeClip);
        MistakeMade?.Invoke(entry);
        TrainerSpeak?.Invoke(entry.Line);
    }

    public void RequestHint()
    {
        if (Current == null)
            return;
        TrainingSession.RecordHint(Current.step);
        ShowHint();
    }

    void Advance()
    {
        var done = Current;
        StopIdleHint();
        TrainingSession.StepCompleted(done.step);
        Debug.Log($"[Training] Step done: {done.step}");
        Play(m_StepCompleteClip);
        StepCompleted?.Invoke(done);
        m_Index++;
        if (Current == null)
        {
            StartCoroutine(FinishChapter());
            return;
        }
        EnterStep();
    }

    void EnterStep()
    {
        if (m_Index == 0)
            ChapterStartTime = Time.time;
        TrainingSession.StepStarted(Current.step, Current.title);
        StepStarted?.Invoke(Current, m_Index, m_Steps.Length);
        if (Settings.TrainerIntroductions)
            TrainerSpeak?.Invoke(Current.intro);
        if (m_DoneEarly.Remove(Current.step))
        {
            Advance();
            return;
        }
        if (Settings.Mode != TrainingMode.Hard)
            m_IdleHint = StartCoroutine(IdleHint());
    }

    // Easy and Medium nudge a trainee who has been stuck for a while; Hard never helps unasked.
    IEnumerator IdleHint()
    {
        var wait = new WaitForSeconds(Settings.IdleHintDelay);
        while (true)
        {
            yield return wait;
            // a nudge is visual only (glow, arrows, written instruction); the voice is on the Replay button
            ShowHint(false);
        }
    }

    void StopIdleHint()
    {
        if (m_IdleHint != null)
            StopCoroutine(m_IdleHint);
        m_IdleHint = null;
    }

    void ShowHint(bool voice = true)
    {
        HintShown?.Invoke(Current);
        if (voice)
            TrainerSpeak?.Invoke(Current.hint.IsEmpty ? Current.intro : Current.hint);
    }

    // Free: hear the current step's narration again.
    public void ReplayNarration()
    {
        if (Current != null)
            TrainerSpeak?.Invoke(Current.intro);
    }

    IEnumerator FinishChapter()
    {
        ChapterCompleted?.Invoke();
        yield return new WaitForSeconds(m_ChapterCardTime);
        m_Fader.CloseScene(m_NextScene);
    }

    int IndexOf(TrainingStep step) => Array.FindIndex(m_Steps, s => s.step == step);

    void Play(AudioClip clip)
    {
        if (clip != null)
            m_Audio.PlayOneShot(clip);
    }
}
