using System;
using System.Collections.Generic;

namespace WheelChangeTrainer
{
    [Serializable]
    public class StepResult
    {
        public string stepId;
        public string title;
        public float durationSeconds;
        public int maxScore;
        public float penalty;
        public float score;
        public int mistakes;
        public int hints;
    }

    [Serializable]
    public class MistakeRecord
    {
        public string stepId;
        public string type;
        public string message;
        public float atSeconds;
    }

    [Serializable]
    public class SessionResult
    {
        public string sessionId;
        public string procedureId;
        public string procedureTitle;
        public string traineeId;
        public string mode;
        public string deviceModel;
        public string startedAtUtc;
        public float durationSeconds;
        public float score;
        public float maxScore;
        public float percent;
        public bool passed;
        public List<StepResult> steps = new List<StepResult>();
        public List<MistakeRecord> mistakes = new List<MistakeRecord>();
    }
}
