using TMPro;
using UnityEngine;

// Shows what each side holds and the last grab/release; updates only on GrabManager events.
public class GrabInfoDisplay : MonoBehaviour
{
    [SerializeField] TMP_Text m_Text;

    string m_Last = "Nothing grabbed yet";

    void OnEnable()
    {
        GrabManager.Grabbed += OnGrabbed;
        GrabManager.Released += OnReleased;
        Refresh();
    }

    void OnDisable()
    {
        GrabManager.Grabbed -= OnGrabbed;
        GrabManager.Released -= OnReleased;
    }

    void OnGrabbed(InteractorInfo by, GameObject target)
    {
        var other = by.IsLeft ? XRInputSource.Right : XRInputSource.Left;
        var twoHanded = GrabManager.Instance.IsHeld(target, other);
        m_Last = $"Grabbed <b>{target.name}</b> with <b>{by.Source}</b> ({by.Kind})" + (twoHanded ? " - two-handed" : "");
        Refresh();
    }

    void OnReleased(InteractorInfo by, GameObject target)
    {
        var stillHeld = GrabManager.Instance.IsHeld(target);
        m_Last = $"Released <b>{target.name}</b> from <b>{by.Source}</b>" + (stillHeld ? " - still held by the other hand" : "");
        Refresh();
    }

    void Refresh()
    {
        var manager = GrabManager.Instance;
        m_Text.text = $"Left: {Describe(manager, XRInputSource.Left)}\nRight: {Describe(manager, XRInputSource.Right)}\n\n{m_Last}";
    }

    static string Describe(GrabManager manager, XRInputSource side)
    {
        var held = manager != null ? manager.HeldBy(side) : null;
        if (held == null)
            return "-";
        var device = manager.IsHeld(held, side & XRInputSource.Controllers) ? "controller" : "hand";
        return $"{held.name} ({device})";
    }
}
