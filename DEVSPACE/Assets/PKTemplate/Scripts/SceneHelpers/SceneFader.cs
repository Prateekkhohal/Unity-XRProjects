using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class SceneFader : MonoBehaviour
{
    [SerializeField] GameObject m_FadeCanvas;
    [SerializeField] CanvasGroup m_Panel;
    [SerializeField, Min(0f)] float m_FadeDuration = 1f;
    [SerializeField] LeanTweenType m_Ease = LeanTweenType.easeInOutSine;
    [SerializeField] bool m_FadeFromBlackOnStart = true;

    public UnityEvent onFadedToBlack = new UnityEvent();
    public UnityEvent onFadedFromBlack = new UnityEvent();

    // Fires just before the next scene activates.
    public static event Action<string> SceneClosing;

    bool m_Closing;

    void Awake()
    {
        if (!m_FadeFromBlackOnStart)
            return;
        m_FadeCanvas.SetActive(true);
        m_Panel.alpha = 1f;
    }

    IEnumerator Start()
    {
        if (!m_FadeFromBlackOnStart)
            yield break;
        yield return null; // skip the long first frame after a scene load so the fade doesn't jump
        yield return FadeFromBlack(m_FadeDuration);
    }

    public void CloseScene(string sceneName, bool asyncLoad = true)
    {
        if (m_Closing)
            return;
        StartCoroutine(CloseSceneRoutine(sceneName, asyncLoad));
    }

    public IEnumerator FadeToBlack(float duration = 1f)
    {
        m_FadeCanvas.SetActive(true);
        yield return FadeTo(1f, duration);
        onFadedToBlack.Invoke();
    }

    public IEnumerator FadeFromBlack(float duration = 1f)
    {
        m_FadeCanvas.SetActive(true);
        yield return FadeTo(0f, duration);
        m_FadeCanvas.SetActive(false);
        onFadedFromBlack.Invoke();
    }

    IEnumerator CloseSceneRoutine(string sceneName, bool asyncLoad)
    {
        m_Closing = true;

        if (!asyncLoad)
        {
            yield return FadeToBlack(m_FadeDuration);
            SceneClosing?.Invoke(sceneName);
            SceneManager.LoadScene(sceneName);
            yield break;
        }

        var load = SceneManager.LoadSceneAsync(sceneName);
        if (load == null)
        {
            Debug.LogError($"[SceneFader] '{sceneName}' is not in the build scene list.");
            m_Closing = false;
            yield break;
        }
        load.allowSceneActivation = false;
        yield return FadeToBlack(m_FadeDuration);
        SceneClosing?.Invoke(sceneName);
        load.allowSceneActivation = true;
    }

    IEnumerator FadeTo(float target, float duration)
    {
        LeanTween.cancel(m_Panel.gameObject);
        LeanTween.alphaCanvas(m_Panel, target, duration).setEase(m_Ease).setIgnoreTimeScale(true);
        yield return new WaitForSecondsRealtime(duration);
        m_Panel.alpha = target;
    }
}
