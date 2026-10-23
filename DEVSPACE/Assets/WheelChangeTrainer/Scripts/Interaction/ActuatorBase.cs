using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>Anything with a normalized 0..1 state a step can test: jacks, lifts, valves, levers, presses.</summary>
    public abstract class ActuatorBase : MonoBehaviour
    {
        public abstract float Value { get; }
        public string ActuatorId => this.GetTrainingId();
    }
}
