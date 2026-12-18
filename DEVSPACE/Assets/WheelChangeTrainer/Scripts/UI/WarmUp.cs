using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Lobby warm-up for first-timers: grab the spanner (GRIP), press the red button (TRIGGER or fingertip), twist the
// knob (wrist). Each try ticks off on the board; when all three are done (or skipped) the mode buttons unlock.
public class WarmUp : MonoBehaviour
{
    [SerializeField] XRGrabInteractable m_GrabItem;
    [SerializeField] PushButton m_Button;
    [SerializeField] Knob m_Knob;
    [SerializeField] Button[] m_ModeButtons;
    [SerializeField] TMP_Text[] m_Checks;
    [SerializeField, Tooltip("Heading above the mode buttons; says why they are locked until the warm-up is done.")] TMP_Text m_ModeHeading;
    [SerializeField] string m_LockedHeading = "FINISH THE WARM-UP (OR SKIP IT) TO UNLOCK A MODE";
    [SerializeField] string m_UnlockedHeading = "NOW CHOOSE HOW MUCH HELP YOU WANT";
    [SerializeField] string[] m_CheckText = { "Pick up the spanner: squeeze GRIP", "Press the red button: TRIGGER or poke it", "Twist the knob: grab it and turn your wrist" };
    [SerializeField] VirtualTrainer m_Trainer;
    [SerializeField] TrainerLine m_ReadyLine = new TrainerLine();
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip m_TickClip;

    readonly bool[] m_Done = new bool[3];
    bool m_Unlocked;

    void OnEnable()
    {
        m_GrabItem.selectEntered.AddListener(OnGrabbed);
        m_Button.onPressed.AddListener(OnPressed);
        m_Knob.onValueChanged.AddListener(OnTwisted);
    }

    void OnDisable()
    {
        m_GrabItem.selectEntered.RemoveListener(OnGrabbed);
        m_Button.onPressed.RemoveListener(OnPressed);
        m_Knob.onValueChanged.RemoveListener(OnTwisted);
    }

    void Start()
    {
        for (var i = 0; i < m_Checks.Length; i++)
            m_Checks[i].text = $"<color=#8A9099>○</color>  {m_CheckText[i]}";
        foreach (var b in m_ModeButtons)
            b.interactable = false;
        m_ModeHeading.text = m_LockedHeading;
    }

    void OnGrabbed(SelectEnterEventArgs args) => Done(0);
    void OnPressed() => Done(1);

    void OnTwisted(float value)
    {
        if (value > 0.4f)
            Done(2);
    }

    void Done(int i)
    {
        if (m_Done[i])
            return;
        m_Done[i] = true;
        m_Checks[i].text = $"<color=#73E680>✓  {m_CheckText[i]}</color>";
        if (m_TickClip != null)
            m_Audio.PlayOneShot(m_TickClip);
        if (m_Done[0] && m_Done[1] && m_Done[2])
            Unlock();
    }

    public void Unlock()
    {
        if (m_Unlocked)
            return;
        m_Unlocked = true;
        foreach (var b in m_ModeButtons)
            b.interactable = true;
        m_ModeHeading.text = m_UnlockedHeading;
        m_Trainer.Speak(m_ReadyLine);
        Debug.Log("[Lobby] Warm-up done, modes unlocked");
    }
}
