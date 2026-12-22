using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI.Editor
{
    // Hand-authored vector layers in 1920 × 1080 design coordinates.
    internal static class CoveLayer
    {
        private static readonly List<Mesh> Meshes = new();

        internal static void Release()
        {
            foreach (var mesh in Meshes)
                if (mesh) UnityEngine.Object.DestroyImmediate(mesh);
            Meshes.Clear();
        }

        internal static RectTransform Build(Transform parent)
        {
            var root = new GameObject("Sunset Cove", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
            root.sizeDelta = new Vector2(1920, 1080);
            root.anchoredPosition = Vector2.zero;
            root.SetAsFirstSibling();
            Layer(root, "Sky · dusk to apricot", mesh =>
            {
                Quad(mesh, 0, 0, 1920, 570, C(0x193842), C(0x465866), C(0xB27A6B), C(0x60717A));
                Disc(mesh, new Vector2(1374, 371), 283, C(0xF1AC80, .35f), C(0xF1AC80, 0));
                Disc(mesh, new Vector2(1374, 371), 115, C(0xF7CAA1), C(0xE7A885));
                Cloud(mesh, 620, 240, 430, 0xADB1A7, .19f);
                Cloud(mesh, 1170, 157, 535, 0xEAC3A7, .23f);
                Cloud(mesh, 1490, 316, 430, 0xEBC2A5, .34f);
                Cloud(mesh, 910, 425, 470, 0xD5A490, .31f);
            });
            Layer(root, "Far islands · horizon", mesh =>
            {
                Ridge(mesh, 557, C(0x8F7D79), (544,557),(624,540),(699,513),(785,500),(850,464),
                    (905,449),(979,476),(1028,502),(1090,511),(1160,548),(1210,557));
                Ridge(mesh, 555, C(0xA48B7F), (1470,555),(1558,536),(1604,514),(1662,498),(1730,491),
                    (1793,467),(1830,475),(1900,502),(1920,510));
                Ridge(mesh, 558, C(0x5A6970), (0,484),(194,464),(337,478),(418,520),(580,540),(665,558));
            });
            Layer(root, "Cove water · sunset reflections", mesh =>
            {
                Quad(mesh, 0, 550, 1920, 1080, C(0x4C7378), C(0x8A8581), C(0x173D48), C(0x15333B));
                for (int i = 0; i < 19; i++)
                {
                    float t = i / 18f;
                    float y = 564 + 407 * t * t;
                    float width = 74 + 390 * t + (i % 4) * 44;
                    float x = 1365 + Mathf.Sin(i * 1.75f) * (13 + 80 * t);
                    Glint(mesh, x - width / 2, y, width, 2 + i % 4, C(0xF3BA92, .36f - .22f * t));
                }
                Glint(mesh, 730, 716, 349, 3, C(0x8FA7A1,.22f));
                Glint(mesh, 798, 811, 380, 4, C(0x90AAA6,.17f));
            });
            Layer(root, "Headlands · palms", mesh =>
            {
                Ridge(mesh, 694, C(0x355454), (0,540),(93,511),(149,518),(213,534),(320,539),
                    (389,562),(450,572),(501,612),(579,628),(650,665),(729,694));
                Palm(mesh, new Vector2(510,620), .61f, -1, C(0x355454));
                Palm(mesh, new Vector2(573,633), .45f, 1, C(0x355454));
                Ridge(mesh, 782, C(0x2F4E4E), (1600,782),(1663,747),(1710,703),(1775,680),(1819,649),
                    (1878,646),(1920,627));
                Palm(mesh, new Vector2(1797,689), .92f, 1, C(0x2F4E4E));
            });
            Layer(root, "Near shore · framing", mesh =>
            {
                Ridge(mesh, 1080, C(0x152D36), (0,766),(72,774),(154,804),(219,880),(304,913),
                    (369,947),(451,962),(523,976),(608,1022),(700,1058),(772,1080));
                Ridge(mesh, 1080, C(0x193539), (1470,1080),(1539,1046),(1608,1001),(1680,978),
                    (1711,915),(1792,870),(1840,849),(1920,807));
                Palm(mesh, new Vector2(1860,891), 1.44f, -1, C(0x193539));
                Palm(mesh, new Vector2(1720,953), .89f, -1, C(0x193539));
                Palm(mesh, new Vector2(49,884), 1.30f, -1, C(0x152D36));
            });
            return root;
        }

        private static void Layer(Transform parent, string name, Action<VertexHelper> draw)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(1920, 1080);
            rect.anchoredPosition = Vector2.zero;
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            using (var vertices = new VertexHelper())
            {
                draw(vertices);
                vertices.FillMesh(mesh);
            }
            Meshes.Add(mesh);
            var renderer = layer.GetComponent<CanvasRenderer>();
            renderer.SetMaterial(Graphic.defaultGraphicMaterial, Texture2D.whiteTexture);
            renderer.SetMesh(mesh);
        }

        private static Color C(int hex, float alpha = 1) =>
            new((hex >> 16) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, alpha);

        private static void Add(VertexHelper mesh, Vector2 p, Color color) =>
            mesh.AddVert(new Vector3(p.x, -p.y), color, Vector2.zero);

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = mesh.currentVertCount;
            Add(mesh, a, ca); Add(mesh, b, cb); Add(mesh, c, cc); Add(mesh, d, cd);
            mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
        }

        private static void Quad(VertexHelper mesh, float left, float top, float right, float bottom, Color a, Color b, Color c, Color d) =>
            Quad(mesh, new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom), new Vector2(left, bottom), a, b, c, d);

        private static void Ridge(VertexHelper mesh, float floor, Color color, params (float x, float y)[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1]; var b = points[i];
                Quad(mesh, new Vector2(a.x, a.y), new Vector2(b.x, b.y), new Vector2(b.x, floor), new Vector2(a.x, floor),
                    color, color, color, color);
            }
        }

        private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color middle, Color edge)
        {
            int start = mesh.currentVertCount;
            Add(mesh, center, middle);
            for (int i = 0; i <= 72; i++)
            {
                float a = i * Mathf.PI * 2 / 72;
                Add(mesh, center + radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), edge);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        private static void Cloud(VertexHelper mesh, float x, float y, float width, int hex, float alpha)
        {
            var color = C(hex, alpha);
            Ridge(mesh, y + 14, color, (x,y+14),(x+width*.12f,y+4),(x+width*.34f,y),
                (x+width*.45f,y-12),(x+width*.59f,y-8),(x+width*.70f,y+4),(x+width,y+14));
            Glint(mesh, x + width * .17f, y + 17, width * .73f, 4, C(hex, alpha * .6f));
        }

        private static void Glint(VertexHelper mesh, float x, float y, float width, float height, Color color)
        {
            Vector2 a = new(x, y + height / 2), b = new(x + width * .23f, y);
            Vector2 c = new(x + width, y + height / 2), d = new(x + width * .69f, y + height);
            Quad(mesh, a, b, c, d, color, color, color, color);
        }

        private static void Palm(VertexHelper mesh, Vector2 origin, float scale, int turn, Color color)
        {
            Vector2 P(float x, float y) => origin + new Vector2(x * turn * scale, y * scale);
            Ribbon(mesh, origin, P(6,-67), P(33,-158), 19 * scale, 8 * scale, color);
            var crown = P(33,-158);
            foreach (var frond in new (int x, int y, int bendX, int bendY, int width)[]
            {
                (-51,-118,-30,-181,17), (-41,-146,-19,-200,20), (-4,-203,9,-199,16),
                (78,-212,52,-204,15), (123,-146,83,-203,22), (109,-105,79,-168,17)
            })
                Ribbon(mesh, crown, P(frond.bendX,frond.bendY), P(frond.x,frond.y), frond.width * scale, 0, color);
        }

        private static void Ribbon(VertexHelper mesh, Vector2 start, Vector2 handle, Vector2 end, float width, float final, Color color)
        {
            Vector2 previous = start;
            Vector2 normal = Vector2.Perpendicular(handle - start).normalized * width * .5f;
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f, r = 1 - t;
                Vector2 point = r * r * start + 2 * t * r * handle + t * t * end;
                float span = final == 0 ? width * (1 - t) * (.48f + 2.1f * t) : Mathf.Lerp(width, final, t);
                Vector2 next = Vector2.Perpendicular(r * (handle - start) + t * (end - handle)).normalized * span * .5f;
                Quad(mesh, previous - normal, point - next, point + next, previous + normal, color, color, color, color);
                (previous, normal) = (point, next);
            }
        }
    }
}
