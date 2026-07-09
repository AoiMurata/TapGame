using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gameシーンのタイマー、スコア、ターゲット出現サイクルを統括するマネージャークラスです。
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("ゲーム設定")]
    [SerializeField] private float gameDuration = 30f;        // 制限時間（30秒）
    [SerializeField] private float minSpawnDelay = 0.5f;     // ターゲット出現の最短待機時間
    [SerializeField] private float maxSpawnDelay = 2.0f;     // ターゲット出現の最長待機時間

    [Header("コンポーネント参照")]
    [SerializeField] private TargetController targetController; // 画面中央のターゲット

    [Header("UI 参照")]
    [SerializeField] private Image baseBackground;  // 濃い緑のベース背景イメージ
    [SerializeField] private Image timerBackground; // タイマー表示用背景イメージ (Filled)
    [SerializeField] private Text scoreText;       // スコア表示テキスト

    // 連続パーフェクト状態の管理
    private int consecutivePerfectCount = 0;
    private bool isFeverMode = false;

    // 通常状態の色彩定義
    private readonly Color normalTimerColor = new Color(0.35f, 0.75f, 0.35f, 1f); // 明るい緑
    private readonly Color normalBaseColor = new Color(0.05f, 0.35f, 0.05f, 1f);  // 濃い緑
    private readonly Color normalTargetColor = new Color(0.9f, 0.25f, 0.25f, 1f);  // 通常球 (赤)

    // フィーバー状態（3連Perfect）の色彩定義 (ネオンパープル＆ゴールドターゲット)
    private readonly Color feverTimerColor = new Color(0.75f, 0.25f, 0.9f, 1f);   // ネオンパープル
    private readonly Color feverBaseColor = new Color(0.2f, 0.05f, 0.35f, 1f);     // ディープパープル
    private readonly Color feverTargetColor = new Color(1f, 0.85f, 0f, 1f);        // フィーバー球 (ゴールド)

    private float timeRemaining;
    private bool isPlaying = false;
    private bool hasTappedCurrentTarget = false;
    private bool isFeverActivationShaking = false; // 突入時激しい揺れフラグ

    private void Start()
    {
        // 1. フィーバー状態の初期化と通常色適用
        consecutivePerfectCount = 0;
        ResetFeverMode();

        // 2. スコアのリセットとUI表示の初期化
        ScoreManager.ResetScore();
        UpdateScoreUI();

        // 3. タイマーの初期化
        timeRemaining = gameDuration;
        UpdateTimerUI();

        // 4. ターゲットの初期設定
        if (targetController != null)
        {
            targetController.Init(OnTargetTapped);
        }
        else
        {
            Debug.LogError("GameManager: TargetController が設定されていません。インスペクターから紐付けてください。");
        }

        // 5. ゲームループの開始
        isPlaying = true;
        StartCoroutine(GameLoop());
    }

    private void Update()
    {
        if (!isPlaying) return;

        // 残り時間のカウントダウン
        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            isPlaying = false;
            EndGame();
        }
        UpdateTimerUI();

        // フィーバー継続中の躍動揺れエフェクト
        ApplyFeverContinuousShake();
    }

    /// <summary>
    /// ターゲットを待機 -> 出現 -> タップ待機 の順でサイクルさせるゲームループ
    /// </summary>
    private IEnumerator GameLoop()
    {
        while (isPlaying)
        {
            // 前のターゲットがタップされて消滅した後、ランダムな時間待機する
            float delay = Random.Range(minSpawnDelay, maxSpawnDelay);
            yield return new WaitForSeconds(delay);

            if (!isPlaying) yield break;

            // ターゲットを出現させる
            hasTappedCurrentTarget = false;
            if (targetController != null)
            {
                targetController.SetColor(isFeverMode ? feverTargetColor : normalTargetColor);
            }
            targetController.Spawn();

            // ターゲットがタップされるか、ゲームが終了するまで待機
            while (!hasTappedCurrentTarget && isPlaying)
            {
                yield return null;
            }
        }
    }

    /// <summary>
    /// ターゲットがタップされた際に TargetController から呼ばれるコールバック
    /// </summary>
    /// <param name="score">獲得スコア</param>
    private void OnTargetTapped(int score)
    {
        if (!isPlaying) return;

        // スコア加算とUI更新
        ScoreManager.AddScore(score);
        UpdateScoreUI();

        // タップ検出フラグを立てて、ゲームループを次に進める
        hasTappedCurrentTarget = true;

        // パーフェクトコンボ判定 (スコア950以上がパーフェクト)
        if (score >= 950)
        {
            consecutivePerfectCount++;
            
            // 3連続パーフェクトでフィーバーモード発動
            if (consecutivePerfectCount == 3)
            {
                TriggerFeverMode();
            }
        }
        else
        {
            // パーフェクトが途切れたらフィーバー解除
            if (isFeverMode)
            {
                ResetFeverMode();
            }
            consecutivePerfectCount = 0;
        }
    }

    /// <summary>
    /// 3連Perfect時にゲーム全体を揺らし、背景と球の色を豪華に変更します
    /// </summary>
    private void TriggerFeverMode()
    {
        isFeverMode = true;

        // 1. フィーバー覚醒時の激しい画面揺れ (0.35秒間)
        StartCoroutine(DoFeverActivationShake());

        // 2. 背景色の変更 (ネオンパープル＆ディープパープル)
        if (timerBackground != null) timerBackground.color = feverTimerColor;
        if (baseBackground != null) baseBackground.color = feverBaseColor;

        // 3. 中心の球の色を変更
        if (targetController != null)
        {
            targetController.SetColor(feverTargetColor);
        }

        // 4. サウンドの変更 (BGM再生を1.3倍速にし、突入SEを再生)
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayFeverActivation();
            SoundManager.Instance.SetBgmSpeed(1.3f);
        }
    }

    /// <summary>
    /// フィーバー状態を解除して元の色彩に戻します
    /// </summary>
    private void ResetFeverMode()
    {
        isFeverMode = false;

        // 通常色（緑系＆通常ターゲット赤）に戻す
        if (timerBackground != null) timerBackground.color = normalTimerColor;
        if (baseBackground != null) baseBackground.color = normalBaseColor;

        if (targetController != null)
        {
            targetController.SetColor(normalTargetColor);
        }

        // サウンドを通常速度に戻す
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetBgmSpeed(1.0f);
        }
    }

    /// <summary>
    /// フィーバー時の画面揺れアニメーション
    /// </summary>
    private IEnumerator DoFeverActivationShake()
    {
        if (timerBackground == null || timerBackground.canvas == null) yield break;

        RectTransform canvasRect = timerBackground.canvas.GetComponent<RectTransform>();
        if (canvasRect == null) yield break;

        isFeverActivationShaking = true;
        Vector2 originalPos = canvasRect.anchoredPosition;
        float duration = 0.35f;
        float magnitude = 28f; // かなり大きな揺れ
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damper = 1f - (elapsed / duration);
            float x = Random.Range(-1f, 1f) * magnitude * damper;
            float y = Random.Range(-1f, 1f) * magnitude * damper;

            canvasRect.anchoredPosition = originalPos + new Vector2(x, y);
            yield return null;
        }

        canvasRect.anchoredPosition = originalPos;
        isFeverActivationShaking = false;
    }

    /// <summary>
    /// フィーバー中の継続的な「躍動感のある微振動」エフェクト
    /// </summary>
    private void ApplyFeverContinuousShake()
    {
        if (timerBackground == null || timerBackground.canvas == null) return;
        RectTransform canvasRect = timerBackground.canvas.GetComponent<RectTransform>();
        if (canvasRect == null) return;

        if (isFeverMode)
        {
            // 突入時等の激しいシェイクが行われていない間、躍動感のある小刻みな揺れを常時掛ける
            if (!isFeverActivationShaking)
            {
                float time = Time.time * 15f; // 15Hz (小刻みに振動)
                float offsetX = Mathf.Sin(time) * 3.0f + Mathf.Cos(time * 0.7f) * 1.5f;
                float offsetY = Mathf.Cos(time * 1.2f) * 3.0f + Mathf.Sin(time * 0.5f) * 1.5f;
                canvasRect.anchoredPosition = new Vector2(offsetX, offsetY);
            }
        }
        else
        {
            // 通常時は元の位置（中心）に戻す
            if (!isFeverActivationShaking && canvasRect.anchoredPosition != Vector2.zero)
            {
                canvasRect.anchoredPosition = Vector2.MoveTowards(canvasRect.anchoredPosition, Vector2.zero, Time.deltaTime * 60f);
            }
        }
    }

    /// <summary>
    /// 30秒経過によるゲーム終了処理
    /// </summary>
    private void EndGame()
    {
        // ハイスコアのチェックと保存
        ScoreManager.CheckAndSaveHighScore();

        // フェード演出付きで Result シーンへ遷移
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionToScene("Result");
        }
        else
        {
            Debug.LogWarning("SceneTransitionManager.Instance が見つかりません。直接シーンをロードします。");
            UnityEngine.SceneManagement.SceneManager.LoadScene("Result");
        }
    }

    private void UpdateTimerUI()
    {
        if (timerBackground != null)
        {
            // 残り時間の割合を計算（開始時 1.0 -> 終了時 0.0）
            float remainingRatio = timeRemaining / gameDuration;
            
            // RectTransform の Yアンカーの最大値を更新することで、
            // スプライトの有無に関わらず100%確実に上から下に向かって縮むプログレスバーを表現します
            timerBackground.rectTransform.anchorMax = new Vector2(1f, remainingRatio);
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = string.Format("SCORE: {0:N0}", ScoreManager.CurrentScore);
        }
    }
}
