using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheelChangeTrainer
{
    public enum StepCompletion
    {
        PressButton,      // any targetId pressed
        Inspect,          // every targetId inspected (point / dwell / touch)
        GrabPart,         // any targetId grabbed by a hand
        PlacePart,        // every targetId sitting in socketId (or any socket if empty)
        RemovePart,       // every targetId out of socketId (or out of any socket if empty)
        LoosenFasteners,  // every fastener broken loose (Threaded or Detached)
        RemoveFasteners,  // every fastener Detached
        ThreadFasteners,  // every fastener started on its thread
        TightenFasteners, // every fastener torque >= requiredValue (optionally with requiredToolId)
        ActuatorValue,    // actuator normalized value >= requiredValue (or <= when comparisonLessOrEqual)
        Gesture,          // targetIds[0] = gesture name (Point, ThumbsUp, ...)
        Manual            // completed from code / UnityEvent: TrainingManager.CompleteCurrentStep()
    }

    [Serializable]
    public class StepDefinition
    {
        public string stepId = "step";
        public string title = "New step";
        [TextArea(2, 5)] public string instruction;
        [TextArea(1, 3)] public string hint;
        public StepCompletion completion = StepCompletion.Manual;

        [Tooltip("Ids (TrainingId) this step acts on. For star-pattern tightening, list fasteners in pattern order.")]
        public string[] targetIds = Array.Empty<string>();

        [Tooltip("PlacePart / RemovePart: the socket id.")]
        public string socketId;

        [Tooltip("Fastener steps: tool that must be used (e.g. torque_wrench). Empty = any tool.")]
        public string requiredToolId;

        [Tooltip("TightenFasteners: torque in Nm. ActuatorValue: normalized 0..1.")]
        public float requiredValue;
        public float tolerance;
        public bool comparisonLessOrEqual;

        [Tooltip("Fasteners must reach requiredValue in the order of targetIds (cyclic, either direction).")]
        public bool enforcePattern;

        [Tooltip("0 = no limit. Overrun costs points.")]
        public float timeLimitSeconds;
        public int maxScore = 100;

        [Tooltip("Extra ids to highlight. Empty = targetIds + socket + required tool.")]
        public string[] highlightIds = Array.Empty<string>();
    }

    [CreateAssetMenu(menuName = "Wheel Change Trainer/Procedure", fileName = "Procedure")]
    public class ProcedureDefinition : ScriptableObject
    {
        public string procedureId = "procedure";
        public string title = "Procedure";
        [TextArea(2, 6)] public string description;
        public bool strictOrder = true;
        public List<StepDefinition> steps = new List<StepDefinition>();

        public int MaxScore
        {
            get
            {
                int total = 0;
                foreach (var s in steps) total += s.maxScore;
                return total;
            }
        }
    }
}
