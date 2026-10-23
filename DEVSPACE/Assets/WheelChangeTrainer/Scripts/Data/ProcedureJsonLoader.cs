using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace WheelChangeTrainer
{
    /// <summary>Loads procedures from JSON (StreamingAssets, a URL, or a string).
    /// This is the hook for AI-authored procedures: an agent reads a service manual and emits this JSON.</summary>
    public static class ProcedureJsonLoader
    {
        [Serializable]
        class StepDto
        {
            public string stepId;
            public string title;
            public string instruction;
            public string hint;
            public string completion;
            public string[] targetIds;
            public string socketId;
            public string requiredToolId;
            public float requiredValue;
            public float tolerance;
            public bool comparisonLessOrEqual;
            public bool enforcePattern;
            public float timeLimitSeconds;
            public int maxScore = 100;
            public string[] highlightIds;
        }

        [Serializable]
        class ProcedureDto
        {
            public string procedureId;
            public string title;
            public string description;
            public bool strictOrder = true;
            public StepDto[] steps;
        }

        public static ProcedureDefinition FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Procedure JSON is empty.");
            var dto = JsonUtility.FromJson<ProcedureDto>(json);
            if (dto == null || dto.steps == null || dto.steps.Length == 0)
                throw new FormatException("Procedure JSON has no steps.");

            var def = ScriptableObject.CreateInstance<ProcedureDefinition>();
            def.name = dto.procedureId;
            def.procedureId = dto.procedureId;
            def.title = dto.title;
            def.description = dto.description;
            def.strictOrder = dto.strictOrder;
            def.steps = new List<StepDefinition>();

            for (int i = 0; i < dto.steps.Length; i++)
            {
                var s = dto.steps[i];
                if (!Enum.TryParse(s.completion, true, out StepCompletion completion))
                {
                    Debug.LogWarning($"[Training] Step '{s.stepId}' has unknown completion '{s.completion}'. Using Manual.");
                    completion = StepCompletion.Manual;
                }

                def.steps.Add(new StepDefinition
                {
                    stepId = string.IsNullOrEmpty(s.stepId) ? $"step_{i + 1}" : s.stepId,
                    title = s.title,
                    instruction = s.instruction,
                    hint = s.hint,
                    completion = completion,
                    targetIds = s.targetIds ?? Array.Empty<string>(),
                    socketId = s.socketId,
                    requiredToolId = s.requiredToolId,
                    requiredValue = s.requiredValue,
                    tolerance = s.tolerance,
                    comparisonLessOrEqual = s.comparisonLessOrEqual,
                    enforcePattern = s.enforcePattern,
                    timeLimitSeconds = s.timeLimitSeconds,
                    maxScore = s.maxScore <= 0 ? 100 : s.maxScore,
                    highlightIds = s.highlightIds ?? Array.Empty<string>()
                });
            }
            return def;
        }

        public static string ToJson(ProcedureDefinition def, bool pretty = true)
        {
            var dto = new ProcedureDto
            {
                procedureId = def.procedureId,
                title = def.title,
                description = def.description,
                strictOrder = def.strictOrder,
                steps = new StepDto[def.steps.Count]
            };
            for (int i = 0; i < def.steps.Count; i++)
            {
                var s = def.steps[i];
                dto.steps[i] = new StepDto
                {
                    stepId = s.stepId,
                    title = s.title,
                    instruction = s.instruction,
                    hint = s.hint,
                    completion = s.completion.ToString(),
                    targetIds = s.targetIds,
                    socketId = s.socketId,
                    requiredToolId = s.requiredToolId,
                    requiredValue = s.requiredValue,
                    tolerance = s.tolerance,
                    comparisonLessOrEqual = s.comparisonLessOrEqual,
                    enforcePattern = s.enforcePattern,
                    timeLimitSeconds = s.timeLimitSeconds,
                    maxScore = s.maxScore,
                    highlightIds = s.highlightIds
                };
            }
            return JsonUtility.ToJson(dto, pretty);
        }

        public static IEnumerator LoadFromStreamingAssets(string relativePath, Action<ProcedureDefinition> onLoaded, Action<string> onError)
        {
            string path = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!path.Contains("://")) path = "file://" + path; // Android paths already contain jar:file://
            return LoadFromUrl(path, onLoaded, onError);
        }

        public static IEnumerator LoadFromUrl(string url, Action<ProcedureDefinition> onLoaded, Action<string> onError)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke($"{url}: {req.error}");
                    yield break;
                }

                ProcedureDefinition def = null;
                string error = null;
                try { def = FromJson(req.downloadHandler.text); }
                catch (Exception ex) { error = ex.Message; }

                if (def != null) onLoaded?.Invoke(def);
                else onError?.Invoke(error);
            }
        }
    }
}
