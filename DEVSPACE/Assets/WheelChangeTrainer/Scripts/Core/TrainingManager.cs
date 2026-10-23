using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace WheelChangeTrainer
{
    public enum TrainingMode { Guided, Assessment }

    /// <summary>Runs a procedure: step state machine, completion checks, ordering rules,
    /// star-pattern checks, required tools, mistakes, hints, scoring and guidance highlights.</summary>
    [DefaultExecutionOrder(-50)]
    public class TrainingManager : MonoBehaviour
    {
        public static TrainingManager Instance { get; private set; }

        [Header("Content")]
        [SerializeField] ProcedureDefinition procedure;
        [Tooltip("Optional JSON in StreamingAssets that overrides the asset, e.g. procedures/wheel_change.json")]
        [SerializeField] string procedureJsonFile;
        [SerializeField] BrandingConfig branding;

        [Header("Session")]
        [SerializeField] TrainingMode defaultMode = TrainingMode.Guided;
        [SerializeField] bool autoStart;
        [SerializeField] string traineeId = "trainee-001";
        [SerializeField, Range(0f, 100f)] float passPercent = 70f;
        [SerializeField] float stepAdvanceDelay = 0.75f;

        [Header("Guidance & scoring")]
        [SerializeField] float autoHintDelay = 25f;
        [SerializeField] float hintPenalty = 5f;
        [SerializeField] float timeOverrunPenaltyPerSecond = 0.5f;
        [SerializeField] HintArrow hintArrow;

        [Header("Events")]
        public UnityEvent onSessionStarted = new UnityEvent();
        public UnityEvent onSessionCompleted = new UnityEvent();

        public event Action<StepDefinition, int, int> StepChanged;
        public event Action<string> HintShown;
        public event Action<string, MistakeType> MistakeMade;
        public event Action<string> NoticeShown;
        public event Action<float, float> ScoreChanged;
        public event Action SessionStarted;
        public event Action<SessionResult> SessionCompleted;

        public ProcedureDefinition Procedure => procedure;
        public BrandingConfig Branding => branding;
        public TrainingMode Mode { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsComplete { get; private set; }
        public int CurrentIndex { get; private set; } = -1;
        public StepDefinition CurrentStep { get; private set; }
        public string SessionId { get; private set; } = "";
        public string TraineeId => traineeId;
        public SessionResult Result => m_Result;
        public float ElapsedTime => IsRunning ? Time.time - m_SessionStart : m_FinalTime;

        public const string HandToolId = "hand";

        SessionResult m_Result;
        StepResult m_Step;
        float m_SessionStart, m_StepStart, m_FinalTime;
        bool m_Advancing, m_HintShown;

        readonly HashSet<string> m_Flags = new HashSet<string>();
        readonly HashSet<string> m_MistakeKeys = new HashSet<string>();
        readonly List<string> m_PatternOrder = new List<string>();
        readonly List<Highlightable> m_Highlighted = new List<Highlightable>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Training] Second TrainingManager destroyed.");
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Mode = defaultMode;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnEnable() => TrainingEvents.OnEvent += HandleEvent;
        void OnDisable() => TrainingEvents.OnEvent -= HandleEvent;

        IEnumerator Start()
        {
            if (!string.IsNullOrEmpty(procedureJsonFile))
            {
                yield return ProcedureJsonLoader.LoadFromStreamingAssets(procedureJsonFile,
                    p => procedure = p,
                    err => Debug.LogWarning($"[Training] JSON procedure not loaded ({err}). Using asset."));
            }

            if (procedure == null || procedure.steps.Count == 0)
            {
                Debug.LogError("[Training] No procedure assigned.", this);
                yield break;
            }

            if (hintArrow) hintArrow.Hide();
            if (autoStart) StartSession(defaultMode);
        }

        // ---------------------------------------------------------------- public API (bind to buttons)

        public void StartGuided() => StartSession(TrainingMode.Guided);
        public void StartAssessment() => StartSession(TrainingMode.Assessment);

        public void StartSession(TrainingMode mode)
        {
            if (IsRunning || IsComplete || procedure == null || procedure.steps.Count == 0) return;

            Mode = mode;
            IsRunning = true;
            SessionId = Guid.NewGuid().ToString("N");
            m_SessionStart = Time.time;
            m_Result = new SessionResult
            {
                sessionId = SessionId,
                procedureId = procedure.procedureId,
                procedureTitle = procedure.title,
                traineeId = traineeId,
                mode = mode.ToString(),
                deviceModel = SystemInfo.deviceModel,
                startedAtUtc = DateTime.UtcNow.ToString("o"),
                maxScore = procedure.MaxScore
            };

            TrainingEvents.Raise(TrainingEventType.SessionStarted, procedure.procedureId, traineeId, 0f, mode.ToString());
            SessionStarted?.Invoke();
            onSessionStarted?.Invoke();
            ScoreChanged?.Invoke(0f, m_Result.maxScore);
            BeginStep(0);
        }

        public void RestartSession()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void RequestHint()
        {
            if (!IsRunning || CurrentStep == null) return;
            ShowHint(true);
        }

        public void CompleteCurrentStep()
        {
            if (IsRunning && !m_Advancing) CompleteStep();
        }

        public void SetTraineeId(string id)
        {
            if (!string.IsNullOrEmpty(id)) traineeId = id;
        }

        public void SetProcedure(ProcedureDefinition newProcedure)
        {
            if (IsRunning) { Debug.LogWarning("[Training] Can't swap procedure mid-session."); return; }
            procedure = newProcedure;
        }

        // ---------------------------------------------------------------- loop

        void Update()
        {
            if (!IsRunning || CurrentStep == null) return;

            if (!m_HintShown && Mode == TrainingMode.Guided && autoHintDelay > 0f && Time.time - m_StepStart > autoHintDelay)
                ShowHint(false);

            // Poll too: some state (actuators, physics) changes without a discrete event.
            if (!m_Advancing && Time.frameCount % 6 == 0 && IsStepSatisfied(CurrentStep))
                CompleteStep();

            UpdateArrow();
        }

        void BeginStep(int index)
        {
            ClearHighlights();
            m_Flags.Clear();
            m_MistakeKeys.Clear();
            m_PatternOrder.Clear();
            m_HintShown = false;
            m_Advancing = false;

            CurrentIndex = index;
            CurrentStep = procedure.steps[index];
            m_StepStart = Time.time;
            m_Step = new StepResult
            {
                stepId = CurrentStep.stepId,
                title = CurrentStep.title,
                maxScore = CurrentStep.maxScore
            };

            if (Mode == TrainingMode.Guided) ApplyHighlights(CurrentStep);
            StepChanged?.Invoke(CurrentStep, index, procedure.steps.Count);
            TrainingEvents.Raise(TrainingEventType.StepStarted, CurrentStep.stepId, null, index, CurrentStep.title);

            if (IsStepSatisfied(CurrentStep)) CompleteStep();
        }

        void CompleteStep()
        {
            if (m_Advancing) return;
            m_Advancing = true;
            StartCoroutine(CompleteRoutine());
        }

        IEnumerator CompleteRoutine()
        {
            var step = CurrentStep;
            m_Step.durationSeconds = Time.time - m_StepStart;

            if (step.timeLimitSeconds > 0f && m_Step.durationSeconds > step.timeLimitSeconds)
            {
                float overrun = (m_Step.durationSeconds - step.timeLimitSeconds) * timeOverrunPenaltyPerSecond;
                m_Step.penalty += Mathf.Min(step.maxScore * 0.3f, overrun);
            }

            m_Step.score = Mathf.Max(0f, step.maxScore - m_Step.penalty);
            m_Result.steps.Add(m_Step);
            m_Result.score += m_Step.score;

            ClearHighlights();
            if (hintArrow) hintArrow.Hide();

            ScoreChanged?.Invoke(m_Result.score, m_Result.maxScore);
            TrainingEvents.Raise(TrainingEventType.StepCompleted, step.stepId, null, m_Step.score, step.title);
            FeedbackManager.Play2D(FeedbackSound.StepComplete);

            yield return new WaitForSeconds(stepAdvanceDelay);

            if (CurrentIndex + 1 < procedure.steps.Count) BeginStep(CurrentIndex + 1);
            else FinishSession();
        }

        void FinishSession()
        {
            IsRunning = false;
            IsComplete = true;
            CurrentStep = null;
            m_FinalTime = Time.time - m_SessionStart;

            m_Result.durationSeconds = m_FinalTime;
            m_Result.percent = m_Result.maxScore > 0f ? 100f * m_Result.score / m_Result.maxScore : 0f;
            m_Result.passed = m_Result.percent >= passPercent;

            if (hintArrow) hintArrow.Hide();
            FeedbackManager.Play2D(m_Result.passed ? FeedbackSound.Success : FeedbackSound.Error);
            TrainingEvents.Raise(TrainingEventType.SessionCompleted, procedure.procedureId, traineeId, m_Result.percent, m_Result.passed ? "passed" : "failed");
            SessionCompleted?.Invoke(m_Result);
            onSessionCompleted?.Invoke();
        }

        // ---------------------------------------------------------------- events

        void HandleEvent(TrainingEvent e)
        {
            if (!IsRunning || CurrentStep == null) return;
            var step = CurrentStep;

            switch (e.type)
            {
                case TrainingEventType.Mistake:
                    RegisterMistake(e.mistake, e.message, e.value, $"{e.mistake}:{e.sourceId}:{e.targetId}");
                    return;

                case TrainingEventType.Notice:
                    NoticeShown?.Invoke(e.message);
                    return;

                case TrainingEventType.ButtonPressed:
                case TrainingEventType.Inspected:
                case TrainingEventType.Grabbed:
                    m_Flags.Add(Key(e.type, e.sourceId));
                    if (e.type == TrainingEventType.Inspected && !string.IsNullOrEmpty(e.message))
                        NoticeShown?.Invoke(e.message);
                    break;

                case TrainingEventType.Gesture:
                    m_Flags.Add(Key(e.type, e.message));
                    break;

                case TrainingEventType.FastenerTorqueChanged:
                    CheckTorqueEvent(step, e);
                    break;
            }

            if (m_Advancing) return;

            CheckOutOfOrder(e);

            if (IsStepSatisfied(step)) CompleteStep();
        }

        void CheckTorqueEvent(StepDefinition step, TrainingEvent e)
        {
            if (step.completion != StepCompletion.TightenFasteners) return;
            if (!Contains(step.targetIds, e.sourceId)) return;

            string tool = e.targetId;
            bool hasRequiredTool = !string.IsNullOrEmpty(step.requiredToolId);

            if (hasRequiredTool && tool != step.requiredToolId && tool != HandToolId)
            {
                RegisterMistake(MistakeType.WrongTool,
                    $"Use the {TrainingRegistry.GetDisplayName(step.requiredToolId)} for this step.",
                    5f, $"tool:{tool}");
            }

            float threshold = step.requiredValue - step.tolerance;
            if (e.value < threshold) return;

            if (!hasRequiredTool || tool == step.requiredToolId)
                m_Flags.Add(Key(TrainingEventType.FastenerTorqueChanged, e.sourceId));

            if (m_PatternOrder.Contains(e.sourceId)) return;
            m_PatternOrder.Add(e.sourceId);

            if (step.enforcePattern && !PatternIsValid(step.targetIds, m_PatternOrder))
            {
                RegisterMistake(MistakeType.PatternViolation,
                    "Wrong sequence. Tighten in a star (criss-cross) pattern.",
                    15f, "pattern");
            }
        }

        static bool PatternIsValid(string[] pattern, List<string> order)
        {
            int n = pattern.Length;
            if (n < 3 || order.Count < 2) return true;
            int first = Array.IndexOf(pattern, order[0]);
            if (first < 0) return true;

            bool forward = true, backward = true;
            for (int k = 1; k < order.Count; k++)
            {
                if (order[k] != pattern[(first + k) % n]) forward = false;
                if (order[k] != pattern[((first - k) % n + n) % n]) backward = false;
            }
            return forward || backward;
        }

        void CheckOutOfOrder(TrainingEvent e)
        {
            if (!procedure.strictOrder) return;

            bool stateChanging =
                e.type == TrainingEventType.Placed ||
                e.type == TrainingEventType.Removed ||
                e.type == TrainingEventType.FastenerStateChanged;
            if (!stateChanging) return;

            string id = e.sourceId;
            if (string.IsNullOrEmpty(id)) return;
            if (Contains(CurrentStep.targetIds, id) || CurrentStep.socketId == id) return;

            for (int i = CurrentIndex + 1; i < procedure.steps.Count; i++)
            {
                var future = procedure.steps[i];
                if (future.completion == StepCompletion.GrabPart || future.completion == StepCompletion.Inspect) continue;
                if (Contains(future.targetIds, id))
                {
                    RegisterMistake(MistakeType.WrongOrder,
                        $"Out of order: finish \"{CurrentStep.title}\" first.",
                        10f, $"order:{id}");
                    return;
                }
            }
        }

        void RegisterMistake(MistakeType type, string message, float penalty, string dedupeKey)
        {
            if (!IsRunning || m_Step == null) return;
            if (!m_MistakeKeys.Add(dedupeKey)) return;

            m_Step.mistakes++;
            m_Step.penalty += penalty;
            m_Result.mistakes.Add(new MistakeRecord
            {
                stepId = CurrentStep != null ? CurrentStep.stepId : "",
                type = type.ToString(),
                message = message,
                atSeconds = Time.time - m_SessionStart
            });

            MistakeMade?.Invoke(message, type);
            FeedbackManager.Play2D(FeedbackSound.Error);
        }

        void ShowHint(bool requested)
        {
            m_HintShown = true;
            var step = CurrentStep;
            if (step == null) return;

            if (requested)
            {
                m_Step.hints++;
                m_Step.penalty += hintPenalty;
                TrainingEvents.Raise(TrainingEventType.HintUsed, step.stepId);
            }

            string hint = string.IsNullOrEmpty(step.hint) ? step.instruction : step.hint;
            HintShown?.Invoke(hint);

            // Assessment mode: a requested hint also reveals the target for this step only.
            if (requested && Mode == TrainingMode.Assessment) ApplyHighlights(step);
        }

        // ---------------------------------------------------------------- completion rules

        public bool IsStepSatisfied(StepDefinition s)
        {
            if (s == null) return false;
            var ids = s.targetIds ?? Array.Empty<string>();

            switch (s.completion)
            {
                case StepCompletion.PressButton:
                    return AnyFlag(TrainingEventType.ButtonPressed, ids);

                case StepCompletion.GrabPart:
                    foreach (var id in ids)
                    {
                        if (m_Flags.Contains(Key(TrainingEventType.Grabbed, id))) return true;
                        if (TrainingRegistry.TryGet(id, out UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable g) && IsHeldByHand(g)) return true;
                    }
                    return false;

                case StepCompletion.Inspect:
                    if (ids.Length == 0) return false;
                    foreach (var id in ids)
                    {
                        bool done = m_Flags.Contains(Key(TrainingEventType.Inspected, id)) ||
                                    (TrainingRegistry.TryGet(id, out Inspectable ins) && ins.IsInspected);
                        if (!done) return false;
                    }
                    return true;

                case StepCompletion.PlacePart:
                    if (ids.Length == 0) return false;
                    foreach (var id in ids)
                    {
                        if (!TrainingRegistry.TryGet(id, out PartInteractable p)) return false;
                        if (p.CurrentSocket == null) return false;
                        if (!string.IsNullOrEmpty(s.socketId) && p.CurrentSocketId != s.socketId) return false;
                    }
                    return true;

                case StepCompletion.RemovePart:
                    if (ids.Length == 0) return false;
                    foreach (var id in ids)
                    {
                        if (!TrainingRegistry.TryGet(id, out PartInteractable p)) return false;
                        if (string.IsNullOrEmpty(s.socketId) ? p.CurrentSocket != null : p.CurrentSocketId == s.socketId) return false;
                    }
                    return true;

                case StepCompletion.LoosenFasteners:
                case StepCompletion.RemoveFasteners:
                case StepCompletion.ThreadFasteners:
                case StepCompletion.TightenFasteners:
                    if (ids.Length == 0) return false;
                    foreach (var id in ids)
                    {
                        if (!TrainingRegistry.TryGet(id, out Fastener f)) return false;
                        if (!FastenerDone(s, f)) return false;
                    }
                    return true;

                case StepCompletion.ActuatorValue:
                    if (ids.Length == 0 || !TrainingRegistry.TryGet(ids[0], out ActuatorBase a)) return false;
                    return s.comparisonLessOrEqual
                        ? a.Value <= s.requiredValue + s.tolerance
                        : a.Value >= s.requiredValue - s.tolerance;

                case StepCompletion.Gesture:
                    return ids.Length > 0 && m_Flags.Contains(Key(TrainingEventType.Gesture, ids[0]));

                default:
                    return false;
            }
        }

        bool FastenerDone(StepDefinition s, Fastener f)
        {
            switch (s.completion)
            {
                case StepCompletion.LoosenFasteners: return f.State == FastenerState.Threaded || f.State == FastenerState.Detached;
                case StepCompletion.RemoveFasteners: return f.State == FastenerState.Detached;
                case StepCompletion.ThreadFasteners: return f.State != FastenerState.Detached;
                case StepCompletion.TightenFasteners:
                    if (f.State == FastenerState.Detached) return false;
                    if (f.Torque < s.requiredValue - s.tolerance) return false;
                    if (!string.IsNullOrEmpty(s.requiredToolId))
                        return m_Flags.Contains(Key(TrainingEventType.FastenerTorqueChanged, f.Id));
                    return true;
                default: return false;
            }
        }

        // ---------------------------------------------------------------- guidance

        void ApplyHighlights(StepDefinition s)
        {
            ClearHighlights();
            var color = branding ? branding.accentColor : new Color(1f, 0.74f, 0.1f);
            var ids = new List<string>();

            if (s.highlightIds != null && s.highlightIds.Length > 0) ids.AddRange(s.highlightIds);
            else
            {
                if (s.targetIds != null) ids.AddRange(s.targetIds);
                if (!string.IsNullOrEmpty(s.socketId)) ids.Add(s.socketId);
                if (!string.IsNullOrEmpty(s.requiredToolId)) ids.Add(s.requiredToolId);
            }

            foreach (var id in ids)
            {
                if (TrainingRegistry.TryGet(id, out Highlightable h))
                {
                    h.SetHighlight(true, color);
                    m_Highlighted.Add(h);
                }
            }
        }

        void ClearHighlights()
        {
            foreach (var h in m_Highlighted) if (h) h.SetHighlight(false, Color.clear);
            m_Highlighted.Clear();
        }

        void UpdateArrow()
        {
            if (!hintArrow) return;
            if (m_Advancing || Mode != TrainingMode.Guided)
            {
                hintArrow.Hide();
                return;
            }
            hintArrow.Show(ResolveArrowTarget(CurrentStep));
        }

        Transform ResolveArrowTarget(StepDefinition s)
        {
            var ids = s.targetIds ?? Array.Empty<string>();

            switch (s.completion)
            {
                case StepCompletion.PlacePart:
                    foreach (var id in ids)
                    {
                        if (!TrainingRegistry.TryGet(id, out PartInteractable p)) continue;
                        bool placed = p.CurrentSocket != null && (string.IsNullOrEmpty(s.socketId) || p.CurrentSocketId == s.socketId);
                        if (placed) continue;
                        if (IsHeldByHand(p) && !string.IsNullOrEmpty(s.socketId)) return TrainingRegistry.GetTransform(s.socketId);
                        return p.transform;
                    }
                    break;

                case StepCompletion.LoosenFasteners:
                case StepCompletion.RemoveFasteners:
                case StepCompletion.ThreadFasteners:
                case StepCompletion.TightenFasteners:
                    if (!string.IsNullOrEmpty(s.requiredToolId) &&
                        TrainingRegistry.TryGet(s.requiredToolId, out WrenchTool tool) && !IsHeldByHand(tool) && tool.Engaged == null)
                        return tool.transform;
                    foreach (var id in ids)
                        if (TrainingRegistry.TryGet(id, out Fastener f) && !FastenerDone(s, f))
                            return f.transform;
                    break;

                case StepCompletion.Inspect:
                    foreach (var id in ids)
                        if (TrainingRegistry.TryGet(id, out Inspectable ins) && !ins.IsInspected)
                            return ins.transform;
                    break;
            }

            return ids.Length > 0 ? TrainingRegistry.GetTransform(ids[0]) : null;
        }

        static bool IsHeldByHand(UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable interactable)
        {
            if (interactable == null || !interactable.isSelected) return false;
            foreach (var i in interactable.interactorsSelecting)
                if (!(i is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor)) return true;
            return false;
        }

        // ---------------------------------------------------------------- helpers

        static string Key(TrainingEventType type, string id) => $"{type}:{id}";

        bool AnyFlag(TrainingEventType type, string[] ids)
        {
            foreach (var id in ids) if (m_Flags.Contains(Key(type, id))) return true;
            return false;
        }

        static bool Contains(string[] arr, string id)
        {
            if (arr == null || string.IsNullOrEmpty(id)) return false;
            foreach (var a in arr) if (a == id) return true;
            return false;
        }
    }
}
