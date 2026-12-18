using UnityEngine;

// Sound of a part hitting something: a light or heavy clip by impact speed, louder for harder hits, with a short gap so
// a part settling on the floor doesn't chatter.
public class ImpactSound : MonoBehaviour
{
    [SerializeField] AudioSource m_Audio;
    [SerializeField] AudioClip[] m_Light;
    [SerializeField] AudioClip[] m_Heavy;
    [SerializeField, Tooltip("Slower contacts (m/s) are silent.")] float m_MinSpeed = 0.3f;
    [SerializeField, Tooltip("From this speed (m/s) the heavy clips play.")] float m_HeavySpeed = 1.6f;
    [SerializeField, Tooltip("Speed (m/s) that plays at full volume.")] float m_FullSpeed = 3f;
    [SerializeField, Min(0f)] float m_Gap = 0.1f;

    float m_Last = -1f;

    void OnCollisionEnter(Collision collision)
    {
        var speed = collision.relativeVelocity.magnitude;
        if (speed < m_MinSpeed || Time.time - m_Last < m_Gap)
            return;
        var clips = speed >= m_HeavySpeed && m_Heavy.Length > 0 ? m_Heavy : m_Light;
        if (clips.Length == 0)
            return;
        m_Last = Time.time;
        m_Audio.pitch = Random.Range(0.92f, 1.08f);
        m_Audio.PlayOneShot(clips[Random.Range(0, clips.Length)], Mathf.Clamp(speed / m_FullSpeed, 0.15f, 1f));
    }
}
