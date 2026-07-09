using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UIEffects
{
    /// <summary>
    /// ボタンのアイドル状態にネオンパルスと微細なサイズ変動を与え、
    /// 目立つように装飾するエフェクトスクリプトです。
    /// </summary>
    public class ButtonJuiceEffect : MonoBehaviour
    {
        public float pulseSpeed = 2.5f;
        public float pulseScale = 1.03f;
        
        private RectTransform rectTransform;
        private Image buttonImage;
        private Color originalColor;
        private Vector3 originalScale;

        private void Start()
        {
            rectTransform = GetComponent<RectTransform>();
            buttonImage = GetComponent<Image>();
            
            if (rectTransform != null)
            {
                originalScale = rectTransform.localScale;
            }
            if (buttonImage != null)
            {
                originalColor = buttonImage.color;
            }
        }

        private void Update()
        {
            float time = Time.time;
            float pulse = Mathf.PingPong(time * pulseSpeed, 1.0f);

            // 1. 拡大パルス
            if (rectTransform != null)
            {
                float targetScale = Mathf.Lerp(1.0f, pulseScale, pulse);
                rectTransform.localScale = originalScale * targetScale;
            }

            // 2. ネオン明滅効果 (ボタン背景の透明度を揺らす)
            if (buttonImage != null)
            {
                float alpha = Mathf.Lerp(0.8f, 1.0f, pulse);
                buttonImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            }
        }
    }
}
