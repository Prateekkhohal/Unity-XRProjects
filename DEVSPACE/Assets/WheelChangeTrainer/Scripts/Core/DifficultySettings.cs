using UnityEngine;

// One asset per mode: how much guidance the trainee gets and how forgiving the physics is.
[CreateAssetMenu(menuName = "AutoXR Training/Difficulty Settings")]
public class DifficultySettings : ScriptableObject
{
    [SerializeField] TrainingMode m_Mode = TrainingMode.Medium;
    [SerializeField] string m_Title = "Medium";
    [SerializeField, TextArea] string m_Description;

    [Header("Guidance")]
    [SerializeField, Tooltip("Glow the part to use as soon as a step starts (otherwise only after a hint).")] bool m_HighlightAtStart = true;
    [SerializeField, Tooltip("Show the animated motion (pull, twist, pump) as soon as a step starts.")] bool m_MotionHintAtStart = true;
    [SerializeField] bool m_TrainerIntroductions = true;
    [SerializeField, Min(5f)] float m_IdleHintDelay = 20f;
    [SerializeField, Tooltip("Show the tightening order numbers on the wheel nuts.")] bool m_ShowNutOrder = true;

    [Header("Physics assists")]
    [SerializeField, Tooltip("Multiplies the force a hand can put through a tool. 1 = a real adult.")] float m_HandStrength = 1f;
    [SerializeField, Tooltip("How far off-axis a socket may be and still slide onto a nut (degrees).")] float m_AlignmentTolerance = 12f;
    [SerializeField, Tooltip("How close (m) a part must be to its mount to engage.")] float m_CaptureDistance = 0.012f;
    [SerializeField, Tooltip("Released parts near their target settle into place.")] float m_PlacementSnap;
    [SerializeField, Tooltip("A started nut runs itself down the thread to finger-tight.")] bool m_AutoRunNuts;
    [SerializeField, Tooltip("Holding the trigger turns a held wrench, nut or valve knob at full hand strength (desktop simulator, limited reach).")] bool m_TurnAssist;

    [Header("Scoring")]
    [SerializeField] bool m_Scored = true;
    [SerializeField] int m_HintCost = 5;
    [SerializeField] int m_PassScore = 80;

    public TrainingMode Mode => m_Mode;
    public string Title => m_Title;
    public string Description => m_Description;
    public bool HighlightAtStart => m_HighlightAtStart;
    public bool MotionHintAtStart => m_MotionHintAtStart;
    public bool TrainerIntroductions => m_TrainerIntroductions;
    public float IdleHintDelay => m_IdleHintDelay;
    public bool ShowNutOrder => m_ShowNutOrder;
    public float HandStrength => m_HandStrength;
    public float AlignmentTolerance => m_AlignmentTolerance;
    public float CaptureDistance => m_CaptureDistance;
    public float PlacementSnap => m_PlacementSnap;
    public bool AutoRunNuts => m_AutoRunNuts;
    public bool TurnAssist => m_TurnAssist;
    public bool Scored => m_Scored;
    public int HintCost => m_HintCost;
    public int PassScore => m_PassScore;
}
