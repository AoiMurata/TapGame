using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Antigravity.UIEffects
{
    /// <summary>
    /// UI Canvasの最背面に、ランダムな色（シアン・マゼンタ・イエロー等）と速度で
    /// 優雅に浮遊し回転する2Dネオンパーティクル背景を描画するエフェクトスクリプトです。
    /// </summary>
    public class NeonBackgroundEffect : MonoBehaviour
    {
        [Header("パーティクル設定")]
        public Sprite particleSprite;
        public int particleCount = 20;
        public float minSpeed = 10f;
        public float maxSpeed = 35f;
        public float minSize = 15f;
        public float maxSize = 45f;

        private struct ParticleData
        {
            public RectTransform rectTransform;
            public Image image;
            public Vector2 direction;
            public float speed;
            public float rotSpeed;
        }

        private List<ParticleData> particles = new List<ParticleData>();
        private RectTransform parentRect;

        private void Start()
        {
            parentRect = GetComponent<RectTransform>();
            if (parentRect == null) return;

            // 背景イメージ自体の色を暗く（サイバーネイビー）に設定
            Image bgImage = GetComponent<Image>();
            if (bgImage != null)
            {
                bgImage.color = new Color(0.04f, 0.04f, 0.08f, 1f); // ディープネイビー
            }

            // ネオンカラーのパレット (シアン、ピンク、イエロー、グリーン、パープル)
            Color[] neonPalette = new Color[] {
                new Color(0f, 0.9f, 1f, 0.3f),     // ネオンシアン
                new Color(1f, 0f, 0.75f, 0.3f),    // ネオンピンク
                new Color(1f, 0.9f, 0f, 0.25f),    // ネオンイエロー
                new Color(0.2f, 1f, 0.2f, 0.3f),   // ネオングリーン
                new Color(0.7f, 0f, 1f, 0.25f)     // ネオンパープル
            };

            for (int i = 0; i < particleCount; i++)
            {
                GameObject pObj = new GameObject("NeonParticle_" + i, typeof(RectTransform), typeof(Image));
                pObj.transform.SetParent(transform, false);

                RectTransform pRect = pObj.GetComponent<RectTransform>();
                Image pImg = pObj.GetComponent<Image>();

                pImg.sprite = particleSprite;
                pImg.color = neonPalette[Random.Range(0, neonPalette.Length)];

                // ランダムな位置・サイズを設定
                float size = Random.Range(minSize, maxSize);
                pRect.sizeDelta = new Vector2(size, size);
                
                // 画面内のランダム座標
                Vector2 parentSize = parentRect.rect.size;
                pRect.anchoredPosition = new Vector2(
                    Random.Range(-parentSize.x / 2f, parentSize.x / 2f),
                    Random.Range(-parentSize.y / 2f, parentSize.y / 2f)
                );

                ParticleData pData = new ParticleData
                {
                    rectTransform = pRect,
                    image = pImg,
                    direction = Random.insideUnitCircle.normalized,
                    speed = Random.Range(minSpeed, maxSpeed),
                    rotSpeed = Random.Range(-40f, 40f)
                };

                particles.Add(pData);
            }
        }

        private void Update()
        {
            if (parentRect == null) return;
            Vector2 parentSize = parentRect.rect.size;

            float dt = Time.deltaTime;

            for (int i = 0; i < particles.Count; i++)
            {
                ParticleData p = particles[i];
                if (p.rectTransform == null) continue;

                // 1. 移動
                p.rectTransform.anchoredPosition += p.direction * p.speed * dt;

                // 2. 回転
                p.rectTransform.Rotate(0f, 0f, p.rotSpeed * dt);

                // 3. 画面外境界ループ処理 (画面端からはみ出たら反対側へループ)
                Vector2 pos = p.rectTransform.anchoredPosition;
                float halfW = parentSize.x / 2f + 50f;
                float halfH = parentSize.y / 2f + 50f;

                if (pos.x < -halfW) pos.x = halfW;
                if (pos.x > halfW) pos.x = -halfW;
                if (pos.y < -halfH) pos.y = halfH;
                if (pos.y > halfH) pos.y = -halfH;

                p.rectTransform.anchoredPosition = pos;
            }
        }
    }
}
