using UnityEngine;

/// <summary>
/// ゲームのスコアおよびハイスコアの保存・読み込みを管理する静的クラスです。
/// </summary>
public static class ScoreManager
{
    private const string HighScoreKey = "ReactionGame_HighScore";

    /// <summary>
    /// 現在のプレイで獲得した合計スコア
    /// </summary>
    public static int CurrentScore { get; set; }

    /// <summary>
    /// PlayerPrefs に保存されている過去の最高スコア
    /// </summary>
    public static int HighScore
    {
        get => PlayerPrefs.GetInt(HighScoreKey, 0);
        private set
        {
            PlayerPrefs.SetInt(HighScoreKey, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// 現在のスコアをゼロにリセットします。
    /// </summary>
    public static void ResetScore()
    {
        CurrentScore = 0;
    }

    /// <summary>
    /// スコアを加算します。
    /// </summary>
    /// <param name="score">加算するスコア</param>
    public static void AddScore(int score)
    {
        CurrentScore += score;
    }

    /// <summary>
    /// 現在のスコアがハイスコアを更新しているか判定し、更新していれば保存します。
    /// </summary>
    /// <returns>ハイスコアが更新された場合は true、それ以外は false</returns>
    public static bool CheckAndSaveHighScore()
    {
        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;
            return true;
        }
        return false;
    }

    /// <summary>
    /// デバッグ用に保存されているハイスコアを完全にリセットします。
    /// </summary>
    public static void ResetHighScore()
    {
        PlayerPrefs.DeleteKey(HighScoreKey);
        PlayerPrefs.Save();
    }
}
