using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public enum TrainingStep
{
    OpenDoor, GetIn, Hazards, Handbrake, GetOut, CloseDoor, Chock, Inspect,
    PickWrench, CrackNuts, PositionJack, RaiseCar, RemoveNuts, RemoveWheel,
    FitSpare, HandStartNuts, SnugNuts, LowerCar, TorqueNuts, StowTools
}

public enum MistakeType
{
    OutOfOrder, ChockWrongSide, WrongSocket, CrackedInAir, WrongJackPoint, ValveOpenPumping, LoweredTooFast,
    OneHandWheel, WheelLeftUpright, DroppedNut, CrossThreaded, StarPattern, WrongToolFinalTorque, OverTorque
}

public enum MistakeCategory { Safety, Order, Tool, Technique }
public enum TrainingMode { Easy, Medium, Hard }

// Carries mode, step timings, mistakes, hints and the wheel-nut result across the chapter scenes.
public static class TrainingSession
{
    public struct Mistake
    {
        public TrainingStep Step;
        public MistakeType Type;
        public MistakeCategory Category;
        public string Title;
        public string Why;
        public string Fix;
        public float Time;
    }

    public struct StepRecord
    {
        public TrainingStep Step;
        public string Title;
        public float Start;
        public float End;
        public int Hints;
    }

    public struct NutRecord
    {
        public int Stud;
        public float TorqueNm;
        public int SnugOrder;
        public int TorqueOrder;
    }

    static readonly List<Mistake> s_Mistakes = new List<Mistake>();
    static readonly List<StepRecord> s_Steps = new List<StepRecord>();
    static readonly List<NutRecord> s_Nuts = new List<NutRecord>();

    public static DifficultySettings Settings { get; private set; }
    public static TrainingMode Mode => Settings != null ? Settings.Mode : TrainingMode.Medium;
    public static bool Started { get; private set; }
    public static bool Finished { get; private set; }
    public static int HintsUsed { get; private set; }
    public static float StartTime { get; private set; }
    public static float EndTime { get; private set; }
    public static string ReportPath { get; private set; }
    public static IReadOnlyList<Mistake> Mistakes => s_Mistakes;
    public static IReadOnlyList<StepRecord> Steps => s_Steps;
    public static IReadOnlyList<NutRecord> Nuts => s_Nuts;

    public static event Action<Mistake> MistakeRecorded;
    public static event Action ScoreChanged;

    public static float Now => Time.time - StartTime;
    public static float Duration => (Finished ? EndTime : Time.time) - StartTime;
    public static bool HasSafetyMistake => s_Mistakes.Exists(m => m.Category == MistakeCategory.Safety);

    public static int Penalty(MistakeCategory category) => category == MistakeCategory.Safety ? 25 : 8;

    public static int Score
    {
        get
        {
            if (Settings != null && !Settings.Scored)
                return 100;
            var score = 100 - HintsUsed * (Settings != null ? Settings.HintCost : 5);
            foreach (var m in s_Mistakes)
                score -= Penalty(m.Category);
            return Mathf.Max(0, score);
        }
    }

    public static bool Passed => Score >= (Settings != null ? Settings.PassScore : 80) && !HasSafetyMistake;

    public static void Begin(DifficultySettings settings)
    {
        Settings = settings;
        s_Mistakes.Clear();
        s_Steps.Clear();
        s_Nuts.Clear();
        HintsUsed = 0;
        StartTime = Time.time;
        Started = true;
        Finished = false;
        ReportPath = null;
        Debug.Log($"[Training] Session started: {settings.Mode}");
    }

    public static void StepStarted(TrainingStep step, string title) =>
        s_Steps.Add(new StepRecord { Step = step, Title = title, Start = Now, End = -1f });

    public static void StepCompleted(TrainingStep step)
    {
        var i = s_Steps.FindLastIndex(s => s.Step == step);
        if (i < 0)
            return;
        var r = s_Steps[i];
        r.End = Now;
        s_Steps[i] = r;
    }

    public static void RecordMistake(TrainingStep step, MistakeCatalog.Entry entry)
    {
        var mistake = new Mistake { Step = step, Type = entry.Type, Category = entry.Category, Title = entry.Title, Why = entry.Why, Fix = entry.Fix, Time = Now };
        s_Mistakes.Add(mistake);
        Debug.Log($"[Training] Mistake ({entry.Category}) at {step}: {entry.Title}");
        MistakeRecorded?.Invoke(mistake);
        ScoreChanged?.Invoke();
    }

    public static void RecordHint(TrainingStep step)
    {
        HintsUsed++;
        var i = s_Steps.FindLastIndex(s => s.Step == step);
        if (i >= 0)
        {
            var r = s_Steps[i];
            r.Hints++;
            s_Steps[i] = r;
        }
        ScoreChanged?.Invoke();
    }

    // Final torque window the nuts were judged against (from the car's spec).
    public static float NutSpecMin { get; private set; } = 98f;
    public static float NutOverTorque { get; private set; } = 125f;

    public static void SetNutReport(IEnumerable<NutRecord> nuts, float specMin, float overTorque)
    {
        NutSpecMin = specMin;
        NutOverTorque = overTorque;
        s_Nuts.Clear();
        s_Nuts.AddRange(nuts);
    }

    public static void Finish()
    {
        if (Finished)
            return;
        Finished = true;
        EndTime = Time.time;
        SaveReport();
    }

    // Writes the session as JSON for the trainer dashboard.
    static void SaveReport()
    {
        var sb = new StringBuilder();
        sb.Append("{\"mode\":\"").Append(Mode).Append("\",\"score\":").Append(Score).Append(",\"passed\":").Append(Passed ? "true" : "false")
          .Append(",\"durationSec\":").Append(Duration.ToString("F1")).Append(",\"hints\":").Append(HintsUsed)
          .Append(",\"date\":\"").Append(DateTime.Now.ToString("s")).Append("\",\"steps\":[");
        for (var i = 0; i < s_Steps.Count; i++)
        {
            var s = s_Steps[i];
            sb.Append(i > 0 ? "," : "").Append("{\"step\":\"").Append(s.Step).Append("\",\"start\":").Append(s.Start.ToString("F1"))
              .Append(",\"end\":").Append(s.End.ToString("F1")).Append(",\"hints\":").Append(s.Hints).Append('}');
        }
        sb.Append("],\"mistakes\":[");
        for (var i = 0; i < s_Mistakes.Count; i++)
        {
            var m = s_Mistakes[i];
            sb.Append(i > 0 ? "," : "").Append("{\"step\":\"").Append(m.Step).Append("\",\"type\":\"").Append(m.Type).Append("\",\"category\":\"")
              .Append(m.Category).Append("\",\"time\":").Append(m.Time.ToString("F1")).Append('}');
        }
        sb.Append("],\"nuts\":[");
        for (var i = 0; i < s_Nuts.Count; i++)
        {
            var n = s_Nuts[i];
            sb.Append(i > 0 ? "," : "").Append("{\"stud\":").Append(n.Stud).Append(",\"torqueNm\":").Append(n.TorqueNm.ToString("F0"))
              .Append(",\"snugOrder\":").Append(n.SnugOrder).Append(",\"torqueOrder\":").Append(n.TorqueOrder).Append('}');
        }
        sb.Append("]}");
        try
        {
            var dir = Path.Combine(Application.persistentDataPath, "Reports");
            Directory.CreateDirectory(dir);
            ReportPath = Path.Combine(dir, $"wheel-change-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log($"[Training] Report saved: {ReportPath}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Training] Report not saved: {e.Message}");
        }
    }
}
