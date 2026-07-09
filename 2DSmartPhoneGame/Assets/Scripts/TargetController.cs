using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面中央に出現するターゲット（円）の演出とタップ検知、スコア計算を担当するスクリプトです。
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TargetController : MonoBehaviour
{
    [Header("演出設定")]
    [SerializeField] private float appearDuration = 0.15f;    // 出現アニメーションの時間
    [SerializeField] private float tapEffectDuration = 0.2f;    // タップ時の消滅アニメーションの時間

    private CanvasGroup canvasGroup;
    private Button button;
    
    private float spawnTime;
    private Action<int> onTapCallback;
    private bool isTapped = false;
    private Coroutine activeCoroutine;

    // 光沢エフェクト用変数
    private Image feverShineImg;
    private RectTransform feverShineRect;
    private bool isFeverActive = false;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        button = GetComponent<Button>();
        
        // 初期状態は非表示
        gameObject.SetActive(false);

        // ガラス光沢およびFever輝きレイヤーの作成
        CreateGlossEffects();
    }

    private void Update()
    {
        // フィーバー光沢のキラキラ脈動アニメーション
        if (isFeverActive && feverShineImg != null)
        {
            float time = Time.time;
            float alpha = Mathf.PingPong(time * 6.5f, 0.38f);
            feverShineImg.color = new Color(1f, 1f, 1f, alpha);
            
            float scale = 1f + Mathf.PingPong(time * 4f, 0.05f);
            feverShineRect.localScale = new Vector3(scale, scale, 1f);
        }

        // PCデバッグ用: マウスクリックでの入力検知 (EventSystemを介さない直接判定のバックアップ)
        if (gameObject.activeSelf && !isTapped && Input.GetMouseButtonDown(0))
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            if (RectTransformUtility.RectangleContainsScreenPoint(rectTransform, Input.mousePosition, null))
            {
                OnTap();
            }
        }
    }

    /// <summary>
    /// ターゲットを初期設定します。
    /// </summary>
    /// <param name="onTap">タップ成功時に呼び出され、計算されたスコアを渡すコールバック</param>
    public void Init(Action<int> onTap)
    {
        onTapCallback = onTap;
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnTap);
        }
    }

    /// <summary>
    /// ターゲットをアクティブにして、画面中央に出現させます。
    /// </summary>
    public void Spawn()
    {
        isTapped = false;
        gameObject.SetActive(true);
        if (button != null)
        {
            button.interactable = true;
        }

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }
        activeCoroutine = StartCoroutine(AppearSequence());
    }

    /// <summary>
    /// ターゲットがタップされた時の処理（UIボタンのOnClickイベントから呼び出されます）
    /// </summary>
    public void OnTap()
    {
        if (isTapped) return;
        isTapped = true;

        if (button != null)
        {
            button.interactable = false;
        }

        // タップされるまでの時間を測定
        float elapsed = Time.time - spawnTime;
        int score = CalculateScore(elapsed);

        // タップ成功時の派手なエフェクトを発生させる (スコアに応じたポップアップと画面揺れを追加)
        if (TapEffectManager.Instance != null)
        {
            RectTransform rect = GetComponent<RectTransform>();
            TapEffectManager.Instance.PlayTapEffect(rect.anchoredPosition, score);
        }

        // タップ成功時の効果音(SE)を再生
        if (SoundManager.Instance != null)
        {
            if (score >= 950)
            {
                SoundManager.Instance.PlayPerfectTap();
            }
            else
            {
                SoundManager.Instance.PlayNormalTap();
            }
        }

        // スコア加算処理をコールバック経由でGameManagerに通知
        onTapCallback?.Invoke(score);

        // タップ演出開始
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }
        activeCoroutine = StartCoroutine(TapSequence());
    }

    /// <summary>
    /// 出現からタップまでの時間に基づきスコアを算出します。
    /// </summary>
    private int CalculateScore(float elapsed)
    {
        // 0.2秒以内のタップは 1000点（人間の限界値付近）
        // それ以降は経過時間に応じて線形に減衰（1秒経過するごとに500点減点）
        // どんなに遅くても最低 100点 を与える
        if (elapsed <= 0.2f)
        {
            return 1000;
        }
        else
        {
            return Mathf.Max(100, Mathf.RoundToInt(1000 - (elapsed - 0.2f) * 500));
        }
    }

    /// <summary>
    /// スケールが 0 から 1 に大きくなる出現アニメーション
    /// </summary>
    private IEnumerator AppearSequence()
    {
        float elapsed = 0f;
        transform.localScale = Vector3.zero;
        canvasGroup.alpha = 1f;

        while (elapsed < appearDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / appearDuration;
            // イージング: 最初勢いよく大きくなって少し落ち着く挙動 (Sin関数で近似)
            float scale = Mathf.Sin(t * Mathf.PI * 0.5f);
            transform.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        transform.localScale = Vector3.one;
        spawnTime = Time.time; // スケールアップ完了（プレイヤーから完全に見える状態）を起点に時間計測開始
    }

    /// <summary>
    /// タップされた際、少し膨らみながら透明になって消えるアニメーション
    /// </summary>
    private IEnumerator TapSequence()
    {
        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = startScale * 1.3f; // 1.3倍に膨らむ

        while (elapsed < tapEffectDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / tapEffectDuration;
            
            transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// ターゲット（球）の色を動的に変更します
    /// </summary>
    public void SetColor(Color color)
    {
        Image img = GetComponent<Image>();
        if (img != null)
        {
            img.color = color;
        }

        // ゴールドカラー（フィーバー中）の場合は光沢演出をアクティブにする
        if (color.r > 0.8f && color.g > 0.7f && color.b < 0.4f)
        {
            isFeverActive = true;
        }
        else
        {
            isFeverActive = false;
            if (feverShineImg != null)
            {
                feverShineImg.color = new Color(1f, 1f, 1f, 0f);
            }
        }
    }

    /// <summary>
    /// ガラス光沢ハイライト、およびフィーバー時のキラキラ輝きレイヤーを作成します
    /// </summary>
    private void CreateGlossEffects()
    {
        Image parentImg = GetComponent<Image>();
        Sprite knobSprite = parentImg != null ? parentImg.sprite : null;

        // 1. ガラスハイライト (右上) の作成
        GameObject glossObj = new GameObject("GlossHighlight", typeof(RectTransform), typeof(Image));
        glossObj.transform.SetParent(transform, false);
        RectTransform glossRect = glossObj.GetComponent<RectTransform>();
        Image glossImg = glossObj.GetComponent<Image>();
        
        glossImg.sprite = knobSprite;
        glossImg.color = new Color(1f, 1f, 1f, 0.22f); // 半透明白のハイライト
        glossImg.raycastTarget = false;

        glossRect.anchorMin = new Vector2(0.5f, 0.5f);
        glossRect.anchorMax = new Vector2(0.5f, 0.5f);
        glossRect.pivot = new Vector2(0.5f, 0.5f);
        glossRect.anchoredPosition = new Vector2(51f, 51f); // 右上に配置
        glossRect.sizeDelta = new Vector2(101f, 101f);       // ガラス感のある小さなハイライト

        // 2. フィーバー時のキラキラ輝きレイヤーの作成
        GameObject feverShineObj = new GameObject("FeverShineLayer", typeof(RectTransform), typeof(Image));
        feverShineObj.transform.SetParent(transform, false);
        feverShineRect = feverShineObj.GetComponent<RectTransform>();
        feverShineImg = feverShineObj.GetComponent<Image>();

        feverShineImg.sprite = knobSprite;
        feverShineImg.color = new Color(1f, 1f, 1f, 0f); // 初期状態は完全に透明
        feverShineImg.raycastTarget = false;

        feverShineRect.anchorMin = new Vector2(0.5f, 0.5f);
        feverShineRect.anchorMax = new Vector2(0.5f, 0.5f);
        feverShineRect.pivot = new Vector2(0.5f, 0.5f);
        feverShineRect.anchoredPosition = Vector2.zero;
        feverShineRect.sizeDelta = new Vector2(331f, 331f); // ターゲットのサイズ(338)とほぼ同一
    }
}
