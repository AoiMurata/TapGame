using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ターゲットタップ時に、飛び散るネオン火花、衝撃波、スコアポップアップ、および画面の微振動（シェイク）に加え、
/// パーフェクト時に画面全体が黄金色に輝き、巨大衝撃波と黄金の星々が舞い散る全画面演出を行う極上のエフェクトマネージャーです。
/// </summary>
public class TapEffectManager : MonoBehaviour
{
    public static TapEffectManager Instance { get; private set; }

    [Header("エフェクト設定")]
    [SerializeField] private Transform canvasTransform; // エフェクトを配置するCanvasのTransform
    [SerializeField] private Sprite particleSprite;      // パーティクルに使用するスプライト (Knob等)

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 指定されたアンカー座標で超ド派手なタップエフェクト、スコアポップアップ、画面シェイク、およびパーフェクト全画面演出を再生します
    /// </summary>
    public void PlayTapEffect(Vector2 anchoredPosition, int score)
    {
        if (canvasTransform == null) return;

        // 1. 画面の微振動 (パーフェクト時はより激しく長く揺れる)
        bool isPerfect = score >= 950;
        float shakeIntensity = isPerfect ? 24f : (score >= 800 ? 12f : 6f);
        float shakeTime = isPerfect ? 0.28f : 0.12f;
        StartCoroutine(DoCanvasShake(shakeTime, shakeIntensity));

        // 2. パーフェクト全画面演出 (黄金フラッシュ、メガ衝撃波、降り注ぐ星)
        if (isPerfect)
        {
            StartCoroutine(PlayPerfectFullscreenEffect(anchoredPosition));
        }
        else
        {
            // 通常タップ時の波紋エフェクト
            StartCoroutine(SpawnRipple(anchoredPosition));
        }

        // 3. 飛び散るネオンパーティクル (空気抵抗でブレーキがかかる気持ちいい挙動。パーフェクト時は30個に大増量)
        int particleCount = isPerfect ? 30 : (score >= 800 ? 16 : 10);
        for (int i = 0; i < particleCount; i++)
        {
            StartCoroutine(SpawnParticle(anchoredPosition));
        }

        // 4. スコアポップアップ演出の発生
        StartCoroutine(SpawnScorePopup(anchoredPosition, score));
    }

    private IEnumerator DoCanvasShake(float duration, float magnitude)
    {
        RectTransform canvasRect = canvasTransform.GetComponent<RectTransform>();
        if (canvasRect == null) yield break;

        Vector2 originalPos = canvasRect.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damper = 1f - (elapsed / duration); // 終盤に向けて揺れを減衰
            float x = Random.Range(-1f, 1f) * magnitude * damper;
            float y = Random.Range(-1f, 1f) * magnitude * damper;

            canvasRect.anchoredPosition = originalPos + new Vector2(x, y);
            yield return null;
        }

        canvasRect.anchoredPosition = originalPos;
    }

    /// <summary>
    /// パーフェクト時限定の画面全体を巻き込む黄金の祝福演出
    /// </summary>
    private IEnumerator PlayPerfectFullscreenEffect(Vector2 tapPos)
    {
        // 1. 画面全体を覆う黄金のフラッシュ
        GameObject flashObj = new GameObject("PerfectFlash", typeof(Image));
        flashObj.transform.SetParent(canvasTransform, false);
        flashObj.transform.SetSiblingIndex(2); // 背景の直上

        Image flashImg = flashObj.GetComponent<Image>();
        flashImg.color = new Color(1f, 0.85f, 0f, 0.45f); // 眩しい黄金色の半透明

        RectTransform flashRect = flashObj.GetComponent<RectTransform>();
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.sizeDelta = Vector2.zero;
        flashRect.anchoredPosition = Vector2.zero;

        // 2. タップ位置から画面外へ広がる超巨大な黄金衝撃波リング
        StartCoroutine(SpawnMegaShockwave(tapPos));

        // 3. 画面全体にキラキラと降り注ぐ無数の黄金の星 (35個)
        for (int i = 0; i < 35; i++)
        {
            StartCoroutine(SpawnFullscreenStar());
        }

        // フラッシュを余韻を残しつつフェードアウト
        float duration = 0.5f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // イージングをかけてなめらかにフェード
            flashImg.color = new Color(1f, 0.85f, 0f, Mathf.Lerp(0.45f, 0f, t * t));
            yield return null;
        }

        Destroy(flashObj);
    }

    private IEnumerator SpawnMegaShockwave(Vector2 pos)
    {
        GameObject waveObj = new GameObject("MegaShockwave", typeof(Image));
        waveObj.transform.SetParent(canvasTransform, false);
        waveObj.transform.SetSiblingIndex(3);

        Image img = waveObj.GetComponent<Image>();
        img.sprite = particleSprite;
        img.color = new Color(1f, 0.9f, 0.2f, 0.75f); // 鮮やかな黄金

        RectTransform rect = waveObj.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(100f, 100f);

        float duration = 0.45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // 画面を完全に飲み込むスケール (1.0 -> 30.0)
            float scale = Mathf.Lerp(1.0f, 30.0f, Mathf.Sin(t * Mathf.PI * 0.5f));
            rect.localScale = new Vector3(scale, scale, 1f);

            img.color = new Color(1f, 0.9f, 0.2f, Mathf.Lerp(0.75f, 0f, t));
            yield return null;
        }

        Destroy(waveObj);
    }

    private IEnumerator SpawnFullscreenStar()
    {
        GameObject starObj = new GameObject("GoldStar", typeof(Image));
        starObj.transform.SetParent(canvasTransform, false);
        starObj.transform.SetSiblingIndex(5);

        Image img = starObj.GetComponent<Image>();
        img.sprite = particleSprite;
        
        // 眩しく輝くゴールド＆シャンパン系の色彩
        Color[] goldColors = new Color[] {
            new Color(1f, 0.85f, 0f, 1f),    // シャイニーゴールド
            new Color(1f, 0.96f, 0.4f, 1f),  // シャンパンイエロー
            new Color(1f, 1f, 1f, 1f),        // ホワイトフラッシュ
            new Color(1f, 0.65f, 0.05f, 1f)  // アンバーゴールド
        };
        img.color = goldColors[Random.Range(0, goldColors.Length)];

        RectTransform rect = starObj.GetComponent<RectTransform>();
        
        // 画面内のランダムな位置にばらまく
        // 縦画面（1080x1920想定）の広範囲に配置
        float startX = Random.Range(-480f, 480f);
        float startY = Random.Range(-900f, 900f);
        rect.anchoredPosition = new Vector2(startX, startY);

        float size = Random.Range(10f, 35f);
        rect.sizeDelta = new Vector2(size, size);

        // 重力落下と、風による緩やかな左右へのゆらぎ
        float fallSpeed = Random.Range(200f, 600f);
        float driftSpeed = Random.Range(-80f, 80f);
        float rotateSpeed = Random.Range(120f, 480f);

        float duration = Random.Range(0.6f, 1.3f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // 物理挙動の適用
            rect.anchoredPosition += new Vector2(driftSpeed * Time.deltaTime, -fallSpeed * Time.deltaTime);
            rect.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);

            // スケールを徐々に小さく
            float scale = Mathf.Lerp(1.3f, 0f, t);
            rect.localScale = new Vector3(scale, scale, 1f);

            // フェードアウト
            Color c = img.color;
            c.a = Mathf.Lerp(1f, 0f, t);
            img.color = c;

            yield return null;
        }

        Destroy(starObj);
    }

    private IEnumerator SpawnRipple(Vector2 pos)
    {
        GameObject rippleObj = new GameObject("RippleEffect", typeof(Image));
        rippleObj.transform.SetParent(canvasTransform, false);
        rippleObj.transform.SetSiblingIndex(2);

        Image img = rippleObj.GetComponent<Image>();
        img.sprite = particleSprite;
        img.color = new Color(1f, 1f, 1f, 0.8f);

        RectTransform rect = rippleObj.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(100f, 100f);

        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            float scale = Mathf.Lerp(1.0f, 4.2f, t * (2f - t));
            rect.localScale = new Vector3(scale, scale, 1f);

            img.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.8f, 0f, t));
            yield return null;
        }

        Destroy(rippleObj);
    }

    private IEnumerator SpawnParticle(Vector2 pos)
    {
        GameObject partObj = new GameObject("ParticleEffect", typeof(Image));
        partObj.transform.SetParent(canvasTransform, false);
        partObj.transform.SetSiblingIndex(4);

        Image img = partObj.GetComponent<Image>();
        img.sprite = particleSprite;
        
        Color[] colors = new Color[] {
            new Color(1f, 0.95f, 0.1f, 1f),
            new Color(1f, 0.4f, 0.05f, 1f),
            new Color(0.05f, 0.9f, 1f, 1f),
            new Color(1f, 0.1f, 0.6f, 1f),
            new Color(0.2f, 1f, 0.3f, 1f),
            new Color(0.8f, 0.2f, 1f, 1f)
        };
        img.color = colors[Random.Range(0, colors.Length)];

        RectTransform rect = partObj.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        
        float size = Random.Range(15f, 40f);
        rect.sizeDelta = new Vector2(size, size);

        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float speed = Random.Range(600f, 1400f);
        Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

        float duration = Random.Range(0.45f, 0.8f);
        float elapsed = 0f;
        float gravity = -1200f;
        float drag = 5.0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            velocity -= velocity * drag * Time.deltaTime;
            velocity.y += gravity * Time.deltaTime;
            rect.anchoredPosition += velocity * Time.deltaTime;

            rect.Rotate(0f, 0f, 500f * Time.deltaTime);

            float scale = Mathf.Lerp(1.3f, 0f, t);
            rect.localScale = new Vector3(scale, scale, 1f);

            Color c = img.color;
            c.a = Mathf.Lerp(1f, 0f, t);
            img.color = c;

            yield return null;
        }

        Destroy(partObj);
    }

    private IEnumerator SpawnScorePopup(Vector2 pos, int score)
    {
        GameObject textObj = new GameObject("ScorePopup", typeof(Text));
        textObj.transform.SetParent(canvasTransform, false);
        textObj.transform.SetSiblingIndex(6); // 最前面

        Text txt = textObj.GetComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 94;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;

        if (score >= 950)
        {
            txt.color = new Color(1f, 0.85f, 0f, 1f); // ゴールド
            txt.text = $"+{score}\nPERFECT!!!";
            txt.fontSize = 110;
        }
        else if (score >= 800)
        {
            txt.color = new Color(0.2f, 1f, 0.9f, 1f); // シアン
            txt.text = $"+{score}\nGREAT!";
            txt.fontSize = 91;
        }
        else if (score >= 500)
        {
            txt.color = new Color(0.3f, 1f, 0.3f, 1f); // グリーン
            txt.text = $"+{score}\nGOOD";
            txt.fontSize = 78;
        }
        else
        {
            txt.color = Color.white;
            txt.text = $"+{score}";
            txt.fontSize = 68;
        }

        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3f, -3f);

        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.anchoredPosition = pos + new Vector2(0f, 135f);
        rect.sizeDelta = new Vector2(845f, 338f);

        float duration = 0.65f;
        float elapsed = 0f;
        Vector2 startPos = rect.anchoredPosition;
        float jumpHeight = 253f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            float yOffset = Mathf.Sin(t * Mathf.PI) * jumpHeight;
            rect.anchoredPosition = startPos + new Vector2(0f, yOffset + (t * 101f));

            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * 12f);

            float scale = 1f;
            if (t < 0.15f)
            {
                scale = Mathf.Lerp(0f, 1.4f, t / 0.15f);
            }
            else if (t < 0.35f)
            {
                scale = Mathf.Lerp(1.4f, 1.0f, (t - 0.15f) / 0.2f);
            }
            rect.localScale = new Vector3(scale, scale, 1f);

            Color c = txt.color;
            c.a = Mathf.Lerp(1f, 0f, t);
            txt.color = c;

            outline.effectColor = new Color(0f, 0f, 0f, Mathf.Lerp(1f, 0f, t));

            yield return null;
        }

        Destroy(textObj);
    }
}
