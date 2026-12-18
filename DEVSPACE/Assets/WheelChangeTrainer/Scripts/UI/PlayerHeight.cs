using TMPro;
using UnityEngine;

// Kneel / stand: lowers the player's view (the rig's camera offset) to wheel height without crouching for real, for
// seated players and the desktop simulator; the same button stands them back up.
public class PlayerHeight : MonoBehaviour
{
    [SerializeField, Tooltip("The XR Origin's Camera Offset.")] Transform m_CameraOffset;
    [SerializeField] TMP_Text m_Label;
    [SerializeField] float m_KneelDrop = 0.6f;
    [SerializeField, Min(0.05f)] float m_Time = 0.3f;

    bool m_Kneeling;
    float m_StandY = float.NaN;

    public void Toggle() => SetKneeling(!m_Kneeling);

    // Work spots set this directly: kneel at the wheel, stand at the cart.
    public void SetKneeling(bool kneel)
    {
        if (kneel == m_Kneeling)
            return;
        // the standing height is taken once (the rig sets it at start), so repeated or interrupted moves never drift
        if (float.IsNaN(m_StandY))
            m_StandY = m_CameraOffset.localPosition.y;
        m_Kneeling = kneel;
        LeanTween.cancel(m_CameraOffset.gameObject);
        var y = m_Kneeling ? m_StandY - m_KneelDrop : m_StandY;
        LeanTween.moveLocalY(m_CameraOffset.gameObject, y, m_Time).setEaseInOutSine();
        m_Label.text = m_Kneeling ? "Stand" : "Kneel";
    }
}
