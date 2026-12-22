using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay.Terrain
{
    internal sealed class TerrainImpactDebris : MonoBehaviour
    {
        const int Count = 8;
        static Sprite shard;
        readonly SpriteRenderer[] pieces = new SpriteRenderer[Count];
        readonly Vector2[] velocities = new Vector2[Count];
        readonly float[] lifetimes = new float[Count];
        float age;

        internal static void Spawn(Scene scene, Vector2 point, Vector2 outward, float radius)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var instance = new GameObject("Terrain impact debris");
            SceneManager.MoveGameObjectToScene(instance, scene);
            instance.transform.position = point;
            instance.AddComponent<TerrainImpactDebris>().Initialize(outward, radius);
        }

        void Initialize(Vector2 outward, float radius)
        {
            if (!shard)
            {
                var white = Texture2D.whiteTexture;
                shard = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                    Vector2.one * .5f, white.width, 0, SpriteMeshType.FullRect);
                float aspect = (float)white.height / white.width;
                shard.OverrideGeometry(new[] { new Vector2(.03f, aspect * .34f),
                    new Vector2(.26f, aspect * .91f), new Vector2(.83f, aspect * .75f),
                    new Vector2(.98f, aspect * .22f), new Vector2(.52f, aspect * .08f) },
                    new ushort[] { 0, 1, 2, 0, 2, 3, 0, 3, 4 });
            }

            outward = outward.sqrMagnitude > .00001f ? outward.normalized : Vector2.up;
            float scale = Mathf.Lerp(.85f, 1.35f, Mathf.InverseLerp(.3f, .6f, radius));
            var random = new System.Random();
            for (int i = 0; i < Count; i++)
            {
                var piece = new GameObject("Rock shard", typeof(SpriteRenderer));
                piece.transform.SetParent(transform, false);
                float size = (.075f + (float)random.NextDouble() * .095f) * scale;
                piece.transform.localScale = new Vector3(size, size * .8f, 1f);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, random.Next(360));
                var renderer = piece.GetComponent<SpriteRenderer>();
                renderer.sprite = shard;
                renderer.sortingOrder = 18;
                float soot = .085f + (float)random.NextDouble() * .11f;
                renderer.color = new Color(soot, soot * .92f, soot * .88f);
                pieces[i] = renderer;
                float angle = -82f + 164f * (i + (float)random.NextDouble()) / Count;
                var direction = (Vector2)(Quaternion.Euler(0, 0, angle) * outward);
                velocities[i] = direction * ((1.9f + (float)random.NextDouble() * 1.8f) * scale);
                lifetimes[i] = .34f + (float)random.NextDouble() * .23f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= .57f)
            {
                Destroy(gameObject);
                return;
            }
            for (int i = 0; i < Count; i++)
            {
                var piece = pieces[i];
                if (age >= lifetimes[i])
                {
                    piece.enabled = false;
                    continue;
                }
                velocities[i] += Vector2.down * (8f * dt);
                piece.transform.localPosition += (Vector3)(velocities[i] * dt);
                piece.transform.Rotate(0, 0, (i % 2 == 0 ? 480f : -530f) * dt);
                var color = piece.color;
                color.a = 1f - Mathf.InverseLerp(lifetimes[i] * .45f, lifetimes[i], age);
                piece.color = color;
            }
        }
    }
}
