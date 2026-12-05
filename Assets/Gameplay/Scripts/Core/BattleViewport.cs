using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.Gameplay
{
    [RequireComponent(typeof(Camera))]
    public sealed class BattleViewport : MonoBehaviour
    {
        public const float Aspect = 16f / 9f;
        [SerializeField] RectTransform battleCanvas;
        readonly RectTransform[] bars = new RectTransform[4];
        Camera fieldCamera;
        RectTransform content;
        int previousWidth, previousHeight;

        public static Rect Fit(int width, int height)
        {
            float ratio = (float)width / Mathf.Max(1,height) / Aspect;
            float w = Mathf.Min(1f,1f / Mathf.Max(.001f,ratio));
            float h = Mathf.Min(1f,ratio);
            return new Rect((1f - w) * .5f,(1f - h) * .5f,w,h);
        }

        void Awake()
        {
            fieldCamera = GetComponent<Camera>();
            if (battleCanvas)
            {
                int count = battleCanvas.childCount;
                content = new GameObject("Battle viewport content",typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(battleCanvas,false);
                for (int i = 0; i < count; i++) battleCanvas.GetChild(0).SetParent(content,false);
            }

            var barCanvas = new GameObject("Battle viewport bars",typeof(Canvas)).GetComponent<Canvas>();
            barCanvas.transform.SetParent(transform,false);
            barCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            barCanvas.sortingOrder = 1;
            for (int i = 0; i < bars.Length; i++)
            {
                var bar = new GameObject("Viewport border",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                bar.transform.SetParent(barCanvas.transform,false);
                bar.color = Color.black;
                bar.raycastTarget = false;
                bars[i] = bar.rectTransform;
            }
            Resize(Screen.width,Screen.height);
        }

        void LateUpdate()
        {
            if (Screen.width != previousWidth || Screen.height != previousHeight)
                Resize(Screen.width,Screen.height);
        }

        internal void Resize(int width, int height)
        {
            previousWidth = width;
            previousHeight = height;
            Rect area = Fit(width,height);
            fieldCamera.rect = area;
            fieldCamera.aspect = Aspect;
            if (content) Anchor(content,area.xMin,area.yMin,area.xMax,area.yMax);

            Anchor(bars[0],0,0,area.xMin,1);
            Anchor(bars[1],area.xMax,0,1,1);
            Anchor(bars[2],area.xMin,0,area.xMax,area.yMin);
            Anchor(bars[3],area.xMin,area.yMax,area.xMax,1);
            for (int i = 0; i < bars.Length; i++)
                bars[i].gameObject.SetActive(i < 2 ? area.width < 1f : area.height < 1f);
        }

        static void Anchor(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0,y0);
            rect.anchorMax = new Vector2(x1,y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
