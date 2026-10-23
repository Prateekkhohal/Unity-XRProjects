using System.Collections.Generic;
using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>Stable string id for anything a procedure step can reference.
    /// Procedures (ScriptableObject or AI-generated JSON) only talk in ids, never in object references.</summary>
    [DisallowMultipleComponent]
    public class TrainingId : MonoBehaviour
    {
        [SerializeField] string id;
        [SerializeField] string displayName;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? Id : displayName;

        public void Configure(string newId, string newDisplayName)
        {
            id = newId;
            displayName = newDisplayName;
        }

        void OnEnable() => TrainingRegistry.Register(this);
        void OnDisable() => TrainingRegistry.Unregister(this);
    }

    public static class TrainingRegistry
    {
        static readonly Dictionary<string, TrainingId> s_Map = new Dictionary<string, TrainingId>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Map.Clear();

        public static IEnumerable<TrainingId> All => s_Map.Values;

        public static void Register(TrainingId t)
        {
            if (t == null) return;
            if (s_Map.TryGetValue(t.Id, out var existing) && existing != null && existing != t)
                Debug.LogWarning($"[Training] Duplicate TrainingId '{t.Id}' on '{t.name}' and '{existing.name}'. Ids must be unique.", t);
            s_Map[t.Id] = t;
        }

        public static void Unregister(TrainingId t)
        {
            if (t == null) return;
            if (s_Map.TryGetValue(t.Id, out var existing) && existing == t)
                s_Map.Remove(t.Id);
        }

        public static bool TryGet(string id, out TrainingId t)
        {
            t = null;
            if (string.IsNullOrEmpty(id)) return false;
            return s_Map.TryGetValue(id, out t) && t != null;
        }

        public static bool TryGet<T>(string id, out T component) where T : Component
        {
            component = null;
            if (!TryGet(id, out TrainingId t)) return false;
            component = t.GetComponent<T>();
            if (component == null) component = t.GetComponentInChildren<T>(true);
            return component != null;
        }

        public static Transform GetTransform(string id)
        {
            return TryGet(id, out TrainingId t) ? t.transform : null;
        }

        public static string GetDisplayName(string id)
        {
            return TryGet(id, out TrainingId t) ? t.DisplayName : id;
        }
    }

    public static class TrainingIdExtensions
    {
        public static string GetTrainingId(this Component c)
        {
            if (c == null) return null;
            var t = c.GetComponentInParent<TrainingId>();
            return t != null ? t.Id : c.name;
        }
    }
}
