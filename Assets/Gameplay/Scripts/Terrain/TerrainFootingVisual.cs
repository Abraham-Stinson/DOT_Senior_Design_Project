using UnityEngine;
using PirateGame.Gameplay.Buildings;

namespace PirateGame.Gameplay.Terrain
{
    // The support footprint stays authoritative. This optional shoe fills the small
    // slope gap under the narrower visible base while the host says it is grounded.
    public sealed class TerrainFootingVisual : MonoBehaviour
    {
        [SerializeField, Min(.01f)] float visibleHalfWidth = .2f;
        [SerializeField, Range(.02f, .5f)] float maximumDepth = .46f;

        const int Samples = 5;
        readonly Vector3[] shadowVertices = new Vector3[Samples * 2];
        readonly Vector3[] vertices = new Vector3[Samples * 2];
        static readonly int[] Triangles =
        {
            0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5,
            4, 5, 6, 6, 5, 7, 6, 7, 8, 8, 7, 9
        };

        DestructibleTerrain[] fields;
        DestructibleTerrain source;
        BuildingActor actor;
        BuildingSupport support;
        BuildingFootprint footprint;
        Mesh mesh, shadowMesh;
        MeshRenderer visual, shadow;
        Vector3 sampledPosition;
        int sampledRevision = -1;

        internal void Bind(DestructibleTerrain field, DestructibleTerrain[] terrains)
        {
            source = field;
            fields = terrains;
            actor = GetComponent<BuildingActor>();
            support = GetComponent<BuildingSupport>();
            footprint = GetComponent<BuildingFootprint>();
        }

        void LateUpdate()
        {
            if (!actor || !footprint || (support ? support.Phase : actor.Phase) != BuildingPhase.Grounded)
            {
                if (visual) visual.enabled = false;
                if (shadow) shadow.enabled = false;
                sampledRevision = -1;
                return;
            }

            float foot = transform.position.y - footprint.HalfSize.y;
            if (!source)
            {
                // Guest replicas derive the local art from the presented pose and journalled terrain.
                if (fields == null) return;
                foreach (var field in fields)
                {
                    if (!field || !field.SurfaceAppearance ||
                        !TerrainLandingUtility.TryFindFloor(field, transform.position.x - footprint.HalfSize.x,
                            transform.position.x + footprint.HalfSize.x, foot + .003f, foot - .003f, out _))
                        continue;
                    source = field;
                    break;
                }
            }
            if (!source || !source.SurfaceAppearance) return;

            if (sampledRevision == source.Topology.Revision && sampledPosition == transform.position) return;
            sampledRevision = source.Topology.Revision;
            sampledPosition = transform.position;
            bool hasSlope = false;
            bool grounded = TerrainLandingUtility.TryFindFloor(source, transform.position.x - footprint.HalfSize.x,
                transform.position.x + footprint.HalfSize.x, foot + .003f, foot - .003f, out var contact) &&
                SampleSlope(foot, contact, out hasSlope);
            if (grounded)
            {
                if (!shadow) shadow = CreateVisual("Ground contact shadow", false, out shadowMesh);
                shadowMesh.vertices = shadowVertices;
                shadowMesh.RecalculateBounds();
                if (hasSlope)
                {
                    if (!visual) visual = CreateVisual("Slope footing", true, out mesh);
                    mesh.vertices = vertices;
                    mesh.RecalculateBounds();
                }
            }
            if (shadow) shadow.enabled = grounded;
            if (visual) visual.enabled = grounded && hasSlope;
        }

        bool SampleSlope(float foot, TerrainLandingUtility.FloorHit contact, out bool hasSlope)
        {
            hasSlope = false;
            float pixel = 1f / TerrainMask.PixelsPerUnit;
            float deepest = 0;
            int component = 0;
            float previousY = 0;
            for (int i = 0; i < Samples; i++)
            {
                float x = transform.position.x + Mathf.Lerp(-visibleHalfWidth, visibleHalfWidth, (float)i / (Samples - 1));
                int column = Mathf.FloorToInt((x - source.transform.position.x) / pixel);
                float center = source.transform.position.x + (column + .5f) * pixel;
                if (!TerrainLandingUtility.TryFindFloor(source, center - pixel * .25f, center + pixel * .25f,
                    foot + .003f, foot - maximumDepth, out var floor)) return false;
                int next = source.Topology.GetComponentId(column, floor.Row);
                if (next == 0 || (component != 0 && next != component)) return false;
                if (i > 0 && Mathf.Abs(previousY - floor.WorldY) > .16f) return false;
                previousY = floor.WorldY;
                component = next;
                deepest = Mathf.Max(deepest, foot - floor.WorldY);

                float inward = .038f * (1 - 2f * i / (Samples - 1));
                vertices[i * 2] = Local(x, foot + .018f);
                vertices[i * 2 + 1] = Local(x + inward, floor.WorldY - .012f);
                shadowVertices[i * 2] = Local(x, floor.WorldY - .005f);
                shadowVertices[i * 2 + 1] = Local(x, floor.WorldY - .07f);
            }
            hasSlope = deepest > pixel;
            for (int x = contact.FirstX; x <= contact.LastX; x++)
                if (source.Topology.GetComponentId(x, contact.Row) == component) return true;
            return false;
        }

        Vector3 Local(float x, float y) => transform.InverseTransformPoint(new Vector3(x, y, transform.position.z));

        MeshRenderer CreateVisual(string name, bool wood, out Mesh targetMesh)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            targetMesh = new Mesh { name = name };
            targetMesh.MarkDynamic();
            targetMesh.vertices = wood ? vertices : shadowVertices;
            targetMesh.triangles = Triangles;
            var uv = new Vector2[Samples * 2];
            for (int i = 0; i < Samples; i++)
            {
                float x = (float)i / (Samples - 1);
                uv[i * 2] = new Vector2(x, wood ? 1f : -2f);
                uv[i * 2 + 1] = new Vector2(x, wood ? 0f : -1f);
            }
            targetMesh.uv = uv;
            root.AddComponent<MeshFilter>().sharedMesh = targetMesh;
            var renderer = root.AddComponent<MeshRenderer>();
            var terrain = source.GetComponent<SpriteRenderer>();
            renderer.sharedMaterial = source.SurfaceAppearance.ContactMaterial;
            renderer.sortingLayerID = terrain.sortingLayerID;
            renderer.sortingOrder = terrain.sortingOrder + (wood ? 2 : 1);
            return renderer;
        }

        void OnDestroy()
        {
            Destroy(mesh);
            Destroy(shadowMesh);
        }
    }
}
