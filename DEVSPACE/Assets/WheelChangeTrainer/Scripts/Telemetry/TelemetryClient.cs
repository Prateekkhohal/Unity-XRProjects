using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace WheelChangeTrainer
{
    /// <summary>Batches every training event and the final result to a backend (trainer dashboard / LMS),
    /// and always keeps a local JSON copy on the headset. Works offline: server is optional.</summary>
    public class TelemetryClient : MonoBehaviour
    {
        [SerializeField] BrandingConfig config;
        [SerializeField] bool sendToServer = true;
        [SerializeField] float flushInterval = 5f;
        [SerializeField] bool saveLocalCopy = true;
        [SerializeField] bool logToConsole;

        [Serializable]
        class EventBatch
        {
            public string sessionId;
            public string deviceId;
            public string organisationId;
            public string traineeId;
            public List<TrainingEvent> events = new List<TrainingEvent>();
        }

        readonly List<TrainingEvent> m_Buffer = new List<TrainingEvent>();
        string m_SessionId = "idle";
        float m_NextFlush;
        TrainingManager m_Manager;

        public string LocalFolder => Path.Combine(Application.persistentDataPath, "sessions");

        void OnEnable() => TrainingEvents.OnEvent += OnEvent;
        void OnDisable() => TrainingEvents.OnEvent -= OnEvent;

        void Start()
        {
            m_Manager = TrainingManager.Instance;
            if (m_Manager != null)
            {
                m_Manager.SessionCompleted += OnSessionCompleted;
                if (config == null) config = m_Manager.Branding;
            }
        }

        void OnDestroy()
        {
            if (m_Manager != null) m_Manager.SessionCompleted -= OnSessionCompleted;
        }

        void OnEvent(TrainingEvent e)
        {
            if (e.type == TrainingEventType.SessionStarted && m_Manager != null) m_SessionId = m_Manager.SessionId;
            if (m_SessionId == "idle") return;
            m_Buffer.Add(e);
            if (logToConsole) Debug.Log($"[Telemetry] {e.type} {e.sourceId} -> {e.targetId} {e.value:0.##} {e.message}");
        }

        void Update()
        {
            if (Time.time >= m_NextFlush)
            {
                m_NextFlush = Time.time + flushInterval;
                Flush();
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Flush();
        }

        public void Flush()
        {
            if (m_Buffer.Count == 0) return;

            if (!ServerEnabled)
            {
                m_Buffer.Clear();
                return;
            }

            var batch = new EventBatch
            {
                sessionId = m_SessionId,
                deviceId = SystemInfo.deviceUniqueIdentifier,
                organisationId = config.organisationId,
                traineeId = m_Manager != null ? m_Manager.TraineeId : "",
                events = new List<TrainingEvent>(m_Buffer)
            };
            m_Buffer.Clear();
            StartCoroutine(Post(Url("events"), JsonUtility.ToJson(batch)));
        }

        void OnSessionCompleted(SessionResult result)
        {
            Flush();
            string json = JsonUtility.ToJson(result, true);

            if (saveLocalCopy)
            {
                try
                {
                    Directory.CreateDirectory(LocalFolder);
                    string path = Path.Combine(LocalFolder, $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{result.sessionId}.json");
                    File.WriteAllText(path, json);
                    if (logToConsole) Debug.Log($"[Telemetry] Saved {path}");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Telemetry] Local save failed: {ex.Message}");
                }
            }

            if (ServerEnabled) StartCoroutine(Post(Url("sessions"), json));
        }

        bool ServerEnabled => sendToServer && config != null && !string.IsNullOrEmpty(config.telemetryEndpoint);

        string Url(string route) => config.telemetryEndpoint.TrimEnd('/') + "/" + route;

        IEnumerator Post(string url, string json)
        {
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(config.apiKey)) req.SetRequestHeader("Authorization", "Bearer " + config.apiKey);
                req.timeout = 10;

                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                    Debug.LogWarning($"[Telemetry] POST {url} failed: {req.error}");
            }
        }
    }
}
