using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UIEffects
{
    /// <summary>
    /// ルール説明画面内の「動く判定・フィーバー図解」をリアルタイム制御するスクリプトです。
    /// </summary>
    public class RuleVisualAnimator : MonoBehaviour
    {
        [Header("タイミング図解の参照")]
        [SerializeField] private RectTransform timingRing; // 縮小リング
        [SerializeField] private Text timingResultText;   // 「PERFECT!」などのテキスト

        [Header("フィーバー図解の参照")]
        [SerializeField] private Image feverTarget;       // ゴールド球
        [SerializeField] private Image feverShine;        // キラキラ光沢
        [SerializeField] private RectTransform[] sparks;  // 周りのネオン火花

        private float timer = 0f;

        private void Update()
        {
            timer += Time.deltaTime;

            // 1. タイミング図解のアニメーション (2秒周期でループ)
            if (timingRing != null && timingResultText != null)
            {
                float cycle = (timer % 2.0f) / 2.0f; // 0.0 ~ 1.0

                if (cycle < 0.65f)
                {
                    // リングが外側から縮小してくるフェーズ
                    float t = cycle / 0.65f;
                    float scale = Mathf.Lerp(2.8f, 1.0f, t);
                    timingRing.localScale = new Vector3(scale, scale, 1f);
                    
                    // リングの不透明度を徐々に上げる
                    Image ringImg = timingRing.GetComponent<Image>();
                    if (ringImg != null) ringImg.color = new Color(1f, 1f, 1f, t * 0.8f);

                    timingResultText.text = "";
                }
                else if (cycle < 0.85f)
                {
                    // ぴったり重なった瞬間 (Perfect!)
                    timingRing.localScale = new Vector3(1.0f, 1.0f, 1f);
                    Image ringImg = timingRing.GetComponent<Image>();
                    if (ringImg != null) ringImg.color = new Color(1f, 0.85f, 0.1f, 1f); // 黄金色に輝く

                    timingResultText.text = "<color=#FFD700><b>PERFECT!</b></color>";
                }
                else
                {
                    // タップ成功後のフェードアウト
                    float t = (cycle - 0.85f) / 0.15f;
                    Image ringImg = timingRing.GetComponent<Image>();
                    if (ringImg != null) ringImg.color = new Color(1f, 0.85f, 0.1f, 1f - t);
                    timingResultText.text = "<color=#FFD700><b>PERFECT!</b></color>";
                }
            }

            // 2. フィーバー図解のキラキラアニメーション
            if (feverShine != null)
            {
                // アルファ値とスケールをゆらして極上の輝き感を与える
                float alpha = Mathf.PingPong(timer * 6f, 0.45f);
                feverShine.color = new Color(1f, 1f, 1f, alpha);

                float scale = 1f + Mathf.PingPong(timer * 5f, 0.05f);
                feverShine.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }

            // 周りの小さな火花 (sparks) を軌道上で優雅に浮遊回転させる
            if (sparks != null)
            {
                for (int i = 0; i < sparks.Length; i++)
                {
                    if (sparks[i] != null)
                    {
                        float angle = timer * (2.0f + i * 0.5f) + (i * 120f) * Mathf.Deg2Rad;
                        float radius = 28f + Mathf.Sin(timer * 4f + i) * 3f;
                        Vector2 offset = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                        sparks[i].anchoredPosition = offset;

                        // パルス点滅
                        Image sparkImg = sparks[i].GetComponent<Image>();
                        if (sparkImg != null)
                        {
                            sparkImg.color = new Color(1f, 0.85f, 0.1f, 0.4f + Mathf.PingPong(timer * 4f, 0.6f));
                        }
                    }
                }
            }
        }
    }
}
