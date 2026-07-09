using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// フェードイン・フェードアウトを伴うシーン遷移を管理するシングルトンクラスです。
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("フェード設定")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 0.5f;

    private bool isTransitioning = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 起動時にフェード用の黒いパネルが表示されている状態から
            // 自動的にフェードイン（透明化）させます。
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 1f;
                StartCoroutine(Fade(0f));
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// フェードアウト -> シーンロード -> フェードイン の順でシーンを遷移します。
    /// </summary>
    /// <param name="sceneName">遷移先シーン名</param>
    public void TransitionToScene(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionSequence(sceneName));
    }

    private IEnumerator TransitionSequence(string sceneName)
    {
        isTransitioning = true;

        // フェードアウト（画面を暗くする）
        yield return StartCoroutine(Fade(1f));

        // シーンを非同期ロード
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // ロード完了後、フェードイン（画面を明るくする）
        yield return StartCoroutine(Fade(0f));

        isTransitioning = false;
    }

    private IEnumerator Fade(float targetAlpha)
    {
        if (fadeCanvasGroup == null)
        {
            Debug.LogWarning("SceneTransitionManager: fadeCanvasGroup が設定されていません。フェードをスキップします。");
            yield break;
        }

        fadeCanvasGroup.blocksRaycasts = true; // フェード演出中のタップ操作をブロック
        float startAlpha = fadeCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;              // yield retrun null; を使用して、次のフレームまで待機します。
        }

        fadeCanvasGroup.alpha = targetAlpha;
        // 画面が完全に黒くなっている（targetAlpha == 1f）時のみ、入力をブロックし続けます
        fadeCanvasGroup.blocksRaycasts = (targetAlpha == 1f);
    }
}
