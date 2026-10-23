using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

// Tells controller vs tracked hand per interactor, from where it sits under the rig's hand/controller roots.
public class XRInputSources : MonoBehaviour
{
    [SerializeField] XRInputModalityManager m_Modality;

    public static XRInputSources Instance { get; private set; }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public XRInputDevice DeviceOf(Transform interactor)
    {
        if (IsUnder(interactor, m_Modality.leftHand) || IsUnder(interactor, m_Modality.rightHand))
            return XRInputDevice.TrackedHand;
        if (IsUnder(interactor, m_Modality.leftController) || IsUnder(interactor, m_Modality.rightController))
            return XRInputDevice.Controller;
        return XRInputDevice.Unknown;
    }

    static bool IsUnder(Transform t, GameObject root) => root != null && t.IsChildOf(root.transform);
}
