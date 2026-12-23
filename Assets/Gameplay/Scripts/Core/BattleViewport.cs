using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateGame.Gameplay
{
    [RequireComponent(typeof(Camera))]
    public sealed class BattleViewport : MonoBehaviour
    {
        internal enum Shake { None, Light, Medium, Strong }

        [System.Serializable]
        private struct Impulse
        {
            [Min(0)] public float amplitude;
            [Min(0)] public float duration;
            public Impulse(float amplitude, float duration) =>
                (this.amplitude, this.duration) = (amplitude, duration);
        }

        public const float Aspect = 16f / 9f;
        [SerializeField] RectTransform battleCanvas;
        [SerializeField] Impulse light = new(.0035f, .12f);
        [SerializeField] Impulse medium = new(.008f, .21f);
        [SerializeField] Impulse strong = new(.015f, .32f);
        [SerializeField] BattleEffects.Settings effects = new();
        internal Shake ActiveShake { get; private set; }
        internal BattleEffects Effects { get; private set; }
        Impulse impulse;
        float shakeStarted;
        Vector2 shakeFrom;
        bool projectionShifted;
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
            Effects = new BattleEffects(transform, effects);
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
            if (Time.time - shakeStarted >= impulse.duration) ActiveShake = Shake.None;
            Effects.Tick(Time.deltaTime);
        }

        void OnDestroy() => Effects?.Dispose();

        internal static void RequestShake(Scene scene, Shake shake)
        {
            var viewport = For(scene);
            if (!viewport) return;
            var next = shake == Shake.Strong ? viewport.strong :
                shake == Shake.Medium ? viewport.medium : viewport.light;
            viewport.PlayShake(shake, next);
        }

        internal static void RequestBuildingHitShake(Scene scene, float severity)
        {
            var viewport = For(scene);
            if (!viewport) return;
            var light = viewport.light;
            var medium = viewport.medium;
            viewport.PlayShake(Shake.Medium, new Impulse(
                Mathf.Lerp(light.amplitude * .40f, medium.amplitude, severity),
                Mathf.Lerp(light.duration * .70f, medium.duration, severity)));
        }

        private static BattleViewport For(Scene scene)
        {
            var camera = Camera.main;
            return camera && camera.gameObject.scene == scene && camera.TryGetComponent<BattleViewport>(out var viewport)
                ? viewport : null;
        }

        private void PlayShake(Shake shake, Impulse next)
        {
            float age = Time.time - shakeStarted;
            if (ActiveShake != Shake.None && age < impulse.duration)
            {
                // Nearby impacts compete for a single envelope. An active destruction keeps priority.
                if (shake < ActiveShake ||
                    next.amplitude <= ShakeOffset(Time.time).magnitude ||
                    age < .055f && next.amplitude <= impulse.amplitude)
                    return;
            }
            shakeFrom = ShakeOffset(Time.time);
            ActiveShake = shake;
            impulse = next;
            shakeStarted = Time.time;
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginRender;
            RenderPipelineManager.endCameraRendering += EndRender;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginRender;
            RenderPipelineManager.endCameraRendering -= EndRender;
            RestoreProjection();
            ActiveShake = Shake.None;
        }

        void BeginRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera != fieldCamera || ActiveShake == Shake.None || Time.timeScale == 0f) return;
            Vector2 offset = ShakeOffset(Time.time);
            if (offset == Vector2.zero) return;
            var projection = camera.projectionMatrix;
            // Offset the world render only. Screen-space overlay and camera transform stay in place.
            projection.m03 += offset.x;
            projection.m13 += offset.y;
            camera.projectionMatrix = projection;
            projectionShifted = true;
        }

        private Vector2 ShakeOffset(float now)
        {
            float age = now - shakeStarted;
            if (ActiveShake == Shake.None || age < 0f || age >= impulse.duration) return Vector2.zero;

            float attack = Mathf.Min(.018f, impulse.duration * .25f);
            float blend = Mathf.SmoothStep(0f, 1f, age / attack);
            float release = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(attack, impulse.duration, age));
            var direction = new Vector2(Mathf.Cos(62f * (age - attack)), Mathf.Sin(81f * age) * .52f);
            return Vector2.Lerp(shakeFrom, Vector2.ClampMagnitude(direction, 1f) * (impulse.amplitude * release), blend);
        }

        void EndRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera == fieldCamera) RestoreProjection();
        }

        void RestoreProjection()
        {
            if (!projectionShifted) return;
            if (fieldCamera) fieldCamera.ResetProjectionMatrix();
            projectionShifted = false;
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
