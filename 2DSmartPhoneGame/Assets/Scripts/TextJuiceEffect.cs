using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UIEffects
{
    /// <summary>
    /// テキストを呼吸するようにスケール鼓動させ、サイン波で上下に浮遊させ、
    /// さらにカラーをネオン調の虹色（RGBサイクル）で滑らかに回転させるスクリプトです。
    /// </summary>
    public class TextJuiceEffect : MonoBehaviour
    {
        [Header("浮遊アニメーション (サイン波)")]
        public bool enableFloat = true;
        public float floatAmplitude = 8f;  // 上下揺れ幅
        public float floatSpeed = 2f;      // 浮遊速度

        [Header("呼吸パルス (鼓動)")]
        public bool enablePulse = true;
        public float pulseAmplitude = 0.05f; // 拡大縮小幅
        public float pulseSpeed = 1.5f;      // 鼓動速度

        [Header("ネオンレインボー (色相回転)")]
        public bool enableRainbow = true;
        public float rainbowSpeed = 0.5f;  // 色の切り替わり速度
        [Range(0f, 1f)] public float saturation = 0.85f;
        [Range(0f, 1f)] public float brightness = 1.0f;

        private RectTransform rectTransform;
        private Text uiText;
        private Vector2 originalPosition;
        private Vector3 originalScale;

        private void Start()
        {
            rectTransform = GetComponent<RectTransform>();
            uiText = GetComponent<Text>();
            
            if (rectTransform != null)
            {
                originalPosition = rectTransform.anchoredPosition;
                originalScale = rectTransform.localScale;
            }
        }

        private void Update()
        {
            float time = Time.time;

            // 1. 上下浮遊
            if (enableFloat && rectTransform != null)
            {
                float newY = originalPosition.y + Mathf.Sin(time * floatSpeed) * floatAmplitude;
                rectTransform.anchoredPosition = new Vector2(originalPosition.x, newY);
            }

            // 2. 呼吸パルス
            if (enablePulse && rectTransform != null)
            {
                float scaleOffset = 1f + Mathf.Sin(time * pulseSpeed) * pulseAmplitude;
                rectTransform.localScale = originalScale * scaleOffset;
            }

            // 3. ネオンレインボー色相シフト
            if (enableRainbow && uiText != null)
            {
                float hue = (time * rainbowSpeed) % 1.0f;
                uiText.color = Color.HSVToRGB(hue, saturation, brightness);
            }
        }
    }
}
