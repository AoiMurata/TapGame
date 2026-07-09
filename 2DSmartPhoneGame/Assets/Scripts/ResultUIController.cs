using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ResultシーンのUIインタラクションおよびスコア表示を制御するスクリプトです。
/// </summary>
public class ResultUIController : MonoBehaviour
{
    [Header("UI 参照")]
    [SerializeField] private Text resultScoreText; // 今回のスコア表示
    [SerializeField] private Text highScoreText;   // 過去最高スコア表示

    private void Start()
    {
        // 1. スコア情報の描画
        if (resultScoreText != null)
        {
            resultScoreText.text = string.Format("FINAL SCORE: {0:N0}", ScoreManager.CurrentScore);
        }

        if (highScoreText != null)
        {
            highScoreText.text = string.Format("HIGH SCORE: {0:N0}", ScoreManager.HighScore);
        }
    }

    /// <summary>
    /// リトライボタンが押された際に実行し、Gameシーンへフェード遷移します。
    /// </summary>
    public void RetryGame()
    {
        Transition("Game");
    }

    /// <summary>
    /// タイトルボタンが押された際に実行し、Titleシーンへフェード遷移します。
    /// </summary>
    public void BackToTitle()
    {
        Transition("Title");
    }

    /// <summary>
    /// デバッグ用にハイスコアをリセットします。
    /// </summary>
    public void ResetHighScore()
    {
        ScoreManager.ResetHighScore();
        if (highScoreText != null)
        {
            highScoreText.text = string.Format("HIGH SCORE: {0:N0}", ScoreManager.HighScore);
        }
        Debug.Log("High Score Reset on Result!");
    }

    private void Transition(string sceneName)
    {
        // SceneTransitionManager が存在する場合はフェード遷移を使用し、存在しない場合は直接シーンをロードします。
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionToScene(sceneName);
        }
        else
        {
            Debug.LogWarning("SceneTransitionManager が見つかりません。直接 " + sceneName + " シーンをロードします。");
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }
}
