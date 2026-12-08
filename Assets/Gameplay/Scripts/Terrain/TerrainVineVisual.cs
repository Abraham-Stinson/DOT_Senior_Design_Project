using System;
using UnityEngine;

namespace PirateGame.Gameplay.Terrain
{
    [RequireComponent(typeof(DestructibleTerrain))]
    public sealed class TerrainVineVisual : MonoBehaviour
    {
        [Serializable]
        private struct Vine
        {
            public Vector2 start, end;
            [Min(.05f)] public float sag;
            public float bend;
        }

        [SerializeField] Vine[] vines = Array.Empty<Vine>();
        [SerializeField] Color rootColor = new(.24f, .39f, .125f, .96f);
        [SerializeField] Color tipColor = new(.37f, .48f, .18f, .94f);
        [SerializeField, Range(.02f, .09f)] float width = .048f;

        DestructibleTerrain terrain;
        LineRenderer[] lines;
        Material material;

        void Start()
        {
            terrain = GetComponent<DestructibleTerrain>();
            if (terrain.UsesArtwork) return;
            lines = new LineRenderer[vines.Length];
            material = new Material(Shader.Find("Sprites/Default"));
            var surface = GetComponent<SpriteRenderer>();
            for (int i = 0; i < lines.Length; i++)
            {
                var strand = new GameObject("Terrain vine").AddComponent<LineRenderer>();
                strand.transform.SetParent(transform, false);
                strand.useWorldSpace = false;
                strand.sortingLayerID = surface.sortingLayerID;
                strand.sortingOrder = surface.sortingOrder + 1;
                strand.sharedMaterial = material;
                strand.startColor = rootColor;
                strand.endColor = tipColor;
                strand.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.25f,.86f),
                    new Keyframe(.75f,.71f), new Keyframe(1,.53f));
                strand.widthMultiplier = width;
                strand.numCapVertices = 4;
                strand.numCornerVertices = 2;
                const int segments = 24;
                strand.positionCount = segments + 1;
                for (int node = 0; node <= segments; node++)
                {
                    float t = (float)node / segments;
                    float parabola = 4 * t * (1 - t);
                    Vector2 p = Vector2.Lerp(vines[i].start, vines[i].end, t);
                    p.x += vines[i].bend * Mathf.Sin(2 * Mathf.PI * t);
                    p.y -= vines[i].sag * parabola;
                    strand.SetPosition(node, p);
                }
                lines[i] = strand;
            }
            terrain.TerrainChanged += Refresh;
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < lines.Length; i++)
            {
                int first = ComponentAt(vines[i].start);
                bool rooted = first > 0 && first == ComponentAt(vines[i].end);
                for (int node = 1; rooted && node + 1 < lines[i].positionCount; node++)
                {
                    Vector2 cell = (Vector2)lines[i].GetPosition(node) * terrain.Mask.Resolution;
                    rooted = !terrain.Mask.WasRemoved(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
                }
                lines[i].enabled = rooted;
            }
        }

        int ComponentAt(Vector2 local)
        {
            Vector2 cell = local * terrain.Mask.Resolution;
            return terrain.Topology.GetComponentId(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
        }

        void OnDestroy()
        {
            if (terrain) terrain.TerrainChanged -= Refresh;
            Destroy(material);
        }
    }
}
