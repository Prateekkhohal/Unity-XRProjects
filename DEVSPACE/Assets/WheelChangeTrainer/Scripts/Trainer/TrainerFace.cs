using System.Collections;
using UnityEngine;

// Ravi's face on the model's ARKit/viseme blendshapes: the mouth follows the loudness of his voice (cycling visemes so
// it doesn't just flap), he blinks every few seconds and smiles on the friendly gestures. Started by VirtualTrainer.
public class TrainerFace : MonoBehaviour
{
    [SerializeField, Tooltip("Meshes carrying the blendshapes (head, lower teeth, eyelashes); missing shapes are skipped.")] SkinnedMeshRenderer[] m_Faces;
    [SerializeField] AudioSource m_Voice;
    [SerializeField, Tooltip("Visemes cycled while talking, one per syllable.")] string[] m_Visemes = { "aa", "E", "oh", "ih", "ou" };
    [SerializeField, Min(0f), Tooltip("Voice RMS that opens the mouth fully.")] float m_LoudRms = 0.12f;
    [SerializeField, Range(0f, 100f)] float m_MaxOpen = 75f;
    [SerializeField, Range(0f, 100f)] float m_IdleSmile = 12f;
    [SerializeField, Range(0f, 100f)] float m_HappySmile = 65f;
    [SerializeField] Vector2 m_BlinkEvery = new Vector2(2.5f, 5.5f);
    [SerializeField, Min(0.01f)] float m_BlinkTime = 0.12f;

    readonly float[] m_Samples = new float[256];
    int[][][] m_Viseme;
    int[][] m_Blink;
    int[][] m_Smile;
    int[][] m_Brow;
    Coroutine m_Talk;
    float m_SmileWeight;

    void Awake()
    {
        m_Viseme = new int[m_Visemes.Length][][];
        for (var v = 0; v < m_Visemes.Length; v++)
            m_Viseme[v] = Indices(m_Visemes[v]);
        m_Blink = Indices("eyeBlinkLeft", "eyeBlinkRight");
        m_Smile = Indices("mouthSmileLeft", "mouthSmileRight");
        m_Brow = Indices("browInnerUp");
    }

    void OnEnable()
    {
        StartCoroutine(BlinkLoop());
        SetSmile(m_IdleSmile, 0f);
    }

    // Per face, the index of each named shape (-1 when that face hasn't got it); all named shapes share one weight.
    int[][] Indices(params string[] names)
    {
        var result = new int[m_Faces.Length * names.Length][];
        for (var f = 0; f < m_Faces.Length; f++)
            for (var n = 0; n < names.Length; n++)
                result[f * names.Length + n] = new[] { f, m_Faces[f].sharedMesh.GetBlendShapeIndex(names[n]) };
        return result;
    }

    void Set(int[][] shape, float weight)
    {
        foreach (var s in shape)
            if (s[1] >= 0)
                m_Faces[s[0]].SetBlendShapeWeight(s[1], weight);
    }

    public void Speak(float seconds, TrainerGesture gesture)
    {
        if (m_Talk != null)
            StopCoroutine(m_Talk);
        m_Talk = StartCoroutine(Talk(seconds));
        var happy = gesture == TrainerGesture.ThumbsUp || gesture == TrainerGesture.Wave || gesture == TrainerGesture.Nod;
        SetSmile(happy ? m_HappySmile : gesture == TrainerGesture.Shake ? 0f : m_IdleSmile, 0.4f);
    }

    void SetSmile(float weight, float time)
    {
        LeanTween.cancel(gameObject);
        LeanTween.value(gameObject, m_SmileWeight, weight, time).setOnUpdate(w =>
        {
            m_SmileWeight = w;
            Set(m_Smile, w);
        });
    }

    IEnumerator Talk(float seconds)
    {
        var end = Time.time + seconds;
        var open = 0f;
        var viseme = 0;
        var wasLoud = false;
        while (Time.time < end)
        {
            m_Voice.GetOutputData(m_Samples, 0);
            var sum = 0f;
            foreach (var s in m_Samples)
                sum += s * s;
            var level = Mathf.Clamp01(Mathf.Sqrt(sum / m_Samples.Length) / m_LoudRms);
            // a new syllable (quiet to loud) moves on to the next mouth shape
            var loud = level > 0.35f;
            if (loud && !wasLoud)
            {
                Set(m_Viseme[viseme], 0f);
                viseme = (viseme + 1) % m_Viseme.Length;
            }
            wasLoud = loud;
            open = Mathf.Lerp(open, level * m_MaxOpen, 1f - Mathf.Exp(-25f * Time.deltaTime));
            Set(m_Viseme[viseme], open);
            Set(m_Brow, level * 25f);
            yield return null;
        }
        foreach (var v in m_Viseme)
            Set(v, 0f);
        Set(m_Brow, 0f);
        SetSmile(m_IdleSmile, 0.6f);
        m_Talk = null;
    }

    IEnumerator BlinkLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(m_BlinkEvery.x, m_BlinkEvery.y));
            for (var t = 0f; t < 1f; t += Time.deltaTime / m_BlinkTime)
            {
                Set(m_Blink, Mathf.Sin(t * Mathf.PI) * 100f);
                yield return null;
            }
            Set(m_Blink, 0f);
        }
    }
}
