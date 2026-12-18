using System.Collections;
using TMPro;
using UnityEngine;

// Ravi: speaks lines (voice + subtitle + gesture) and turns to face the player. Driven by ChapterFlow events.
public class VirtualTrainer : MonoBehaviour
{
    static readonly int k_Talking = Animator.StringToHash("Talking");

    [SerializeField] ChapterFlow m_Flow;
    [SerializeField] Animator m_Animator;
    [SerializeField] AudioSource m_Voice;
    [SerializeField, Tooltip("Optional: lip sync, blinks and expressions.")] TrainerFace m_Face;
    [SerializeField] GameObject m_SubtitlePanel;
    [SerializeField] TMP_Text m_Subtitle;
    [SerializeField] Transform m_Player;
    [SerializeField, Min(0f)] float m_TurnTime = 0.6f;

    Coroutine m_Speaking;

    void OnEnable()
    {
        if (m_Flow != null)
            m_Flow.TrainerSpeak += Speak;
    }

    void OnDisable()
    {
        if (m_Flow != null)
            m_Flow.TrainerSpeak -= Speak;
    }

    void Start() => m_SubtitlePanel.SetActive(false);

    public void Speak(TrainerLine line)
    {
        if (line == null || line.IsEmpty)
            return;
        if (m_Speaking != null)
            StopCoroutine(m_Speaking);
        m_Speaking = StartCoroutine(SpeakRoutine(line));
    }

    IEnumerator SpeakRoutine(TrainerLine line)
    {
        FacePlayer();
        m_Subtitle.text = line.text;
        m_SubtitlePanel.SetActive(true);
        m_Voice.Stop();
        if (line.clip != null)
            m_Voice.PlayOneShot(line.clip);
        m_Animator.SetBool(k_Talking, true);
        if (line.gesture != TrainerGesture.Talk)
            m_Animator.SetTrigger(line.gesture.ToString());
        var seconds = line.clip != null ? line.clip.length : 0f;
        if (m_Face != null)
            m_Face.Speak(seconds, line.gesture);
        yield return new WaitForSeconds(line.clip != null ? seconds + 0.3f : 3f);
        m_Animator.SetBool(k_Talking, false);
        m_SubtitlePanel.SetActive(false);
        m_Speaking = null;
    }

    void FacePlayer()
    {
        var to = m_Player.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f)
            return;
        LeanTween.cancel(gameObject);
        LeanTween.rotateY(gameObject, Quaternion.LookRotation(to).eulerAngles.y, m_TurnTime).setEaseInOutSine();
    }
}
