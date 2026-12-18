using System;
using UnityEngine;

// What each mistake is, why it matters and how to do it right, plus what Ravi says when it happens.
[CreateAssetMenu(menuName = "AutoXR Training/Mistake Catalog")]
public class MistakeCatalog : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [SerializeField] MistakeType m_Type;
        [SerializeField] MistakeCategory m_Category;
        [SerializeField] string m_Title;
        [SerializeField, TextArea] string m_Why;
        [SerializeField, TextArea] string m_Fix;
        [SerializeField] TrainerLine m_Line = new TrainerLine();

        public MistakeType Type => m_Type;
        public MistakeCategory Category => m_Category;
        public string Title => m_Title;
        public string Why => m_Why;
        public string Fix => m_Fix;
        public TrainerLine Line => m_Line;
    }

    [SerializeField] Entry[] m_Entries = Array.Empty<Entry>();

    public Entry Get(MistakeType type) => Array.Find(m_Entries, e => e.Type == type);
}
