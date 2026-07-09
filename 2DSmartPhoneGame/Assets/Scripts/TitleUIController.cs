using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TitleシーンのUIインタラクションを制御するスクリプトです。
/// </summary>
public class TitleUIController : MonoBehaviour
{
    [Header("UI 参照")]
    [SerializeField] private Text highScoreText;  // ハイスコア表示用テキスト
    [SerializeField] private GameObject rulePanel; // ルール説明パネル

    private void Start()
    {
        UpdateHighScoreText();
        
        // 初期状態はルール非表示
        if (rulePanel != null)
        {
            rulePanel.SetActive(false);
        }
    }

    /// <summary>
    /// スタートボタンが押された際に実行し、Gameシーンへフェード遷移します。
    /// </summary>
    public void StartGame()
    {
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionToScene("Game");
        }
        else
        {
            Debug.LogWarning("SceneTransitionManager が見つかりません。直接 Game シーンをロードします。");
            UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
        }
    }

    /// <summary>
    /// ルール説明パネルを表示します
    /// </summary>
    public void ShowRule()
    {
        if (rulePanel != null)
        {
            rulePanel.SetActive(true);
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayNormalTap();
            }
        }
    }

    /// <summary>
    /// ルール説明パネルを非表示にします
    /// </summary>
    public void HideRule()
    {
        if (rulePanel != null)
        {
            rulePanel.SetActive(false);
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayNormalTap();
            }
        }
    }

    /// <summary>
    /// デバッグ用にハイスコアをリセットします。
    /// </summary>
    public void ResetHighScore()
    {
        ScoreManager.ResetHighScore();
        UpdateHighScoreText();
        Debug.Log("High Score Reset on Title!");
    }

    private void UpdateHighScoreText()
    {
        if (highScoreText != null)
        {
            highScoreText.text = string.Format("HIGH SCORE: {0:N0}", ScoreManager.HighScore);
        }
    }
}
