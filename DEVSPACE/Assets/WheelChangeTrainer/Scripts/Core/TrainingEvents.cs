using System;
using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>Everything that happens in a training session flows through this bus.
    /// Interactables raise events; TrainingManager scores them; TelemetryClient ships them.</summary>
    public enum TrainingEventType
    {
        SessionStarted,
        SessionCompleted,
        StepStarted,
        StepCompleted,
        Grabbed,
        Released,
        Placed,               // sourceId = part, targetId = socket
        Removed,              // sourceId = part, targetId = socket
        FastenerStateChanged, // sourceId = fastener, targetId = tool ("hand" for bare hands), value = (int)FastenerState
        FastenerTorqueChanged,// sourceId = fastener, targetId = tool, value = torque (Nm)
        ToolEngaged,          // sourceId = tool, targetId = fastener
        ToolDisengaged,
        TorqueClick,          // sourceId = torque wrench, targetId = fastener, value = torque
        ButtonPressed,
        Inspected,            // message = finding text
        ActuatorChanged,      // value = normalized 0..1
        Gesture,              // sourceId = hand, message = gesture name
        Mistake,              // value = penalty
        Notice,               // message = info for the trainee
        HintUsed
    }

    public enum MistakeType
    {
        None,
        WrongOrder,
        WrongTool,
        OverTorque,
        PatternViolation,
        DroppedPart,
        SafetyViolation,
        WrongPart
    }

    [Serializable]
    public struct TrainingEvent
    {
        public TrainingEventType type;
        public string sourceId;
        public string targetId;
        public float value;
        public MistakeType mistake;
        public string message;
        public float time;
    }

    public static class TrainingEvents
    {
        public static event Action<TrainingEvent> OnEvent;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => OnEvent = null;

        public static void Raise(TrainingEventType type, string sourceId, string targetId = null, float value = 0f, string message = null)
        {
            Dispatch(new TrainingEvent
            {
                type = type,
                sourceId = sourceId,
                targetId = targetId,
                value = value,
                message = message,
                time = Time.time
            });
        }

        public static void RaiseMistake(MistakeType mistake, string sourceId, string message, float penalty = 10f, string targetId = null)
        {
            Dispatch(new TrainingEvent
            {
                type = TrainingEventType.Mistake,
                mistake = mistake,
                sourceId = sourceId,
                targetId = targetId,
                value = penalty,
                message = message,
                time = Time.time
            });
        }

        public static void RaiseNotice(string sourceId, string message)
        {
            Raise(TrainingEventType.Notice, sourceId, null, 0f, message);
        }

        static void Dispatch(TrainingEvent e)
        {
            var handlers = OnEvent;
            if (handlers == null) return;
            // Isolate listeners so one bad subscriber can't break the whole session.
            foreach (Action<TrainingEvent> h in handlers.GetInvocationList())
            {
                try { h(e); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }
    }
}
