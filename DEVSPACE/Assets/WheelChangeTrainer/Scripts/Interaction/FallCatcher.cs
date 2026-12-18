using UnityEngine;

// A trigger below the floor (and round the bay): any loose part that reaches it, dropped through the floor or thrown away, goes back to its start.
[RequireComponent(typeof(Collider))]
public class FallCatcher : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        var part = other.GetComponentInParent<ReturnToStart>();
        if (part != null)
            part.Return();
    }
}
