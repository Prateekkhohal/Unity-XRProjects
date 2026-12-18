using UnityEngine;

// The front-left hub. Studs, nut seats and the mounted wheel turn with it. With the tyre on the ground it cannot
// turn; with the car in the air only the drivetrain (in Park) holds it, so a hard pull on a wrench turns the
// whole wheel instead of the nut.
public class WheelHub : MonoBehaviour
{
    [SerializeField] Transform m_Hub;
    [SerializeField] FloorJack m_Jack;
    [SerializeField] float m_AirHoldTorque = 40f;

    public Vector3 Axis => m_Hub.up;
    public Vector3 Center => m_Hub.position;
    public bool InAir => m_Jack != null && m_Jack.TyreClear;
    public float HoldTorque => InAir ? m_AirHoldTorque : float.PositiveInfinity;

    // d > 0 turns it the tightening way (clockwise seen from outside = positive about the outward axis).
    public void Rotate(float d) => m_Hub.RotateAround(m_Hub.position, Axis, d);
}
