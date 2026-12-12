using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PirateGame.UI
{
    public sealed class CampaignSeaRoute
    {
        private readonly Vector2[] controlPoints;
        private readonly Vector2[] distanceToParameter;

        public CampaignSeaRoute(string json)
        {
            var points = ReadArray(json, "segments_p0_p1_p2_p3_px");
            var samples = ReadArray(json, "samples");
            if (points.Count < 8 || points.Count % 8 != 0 || samples.Count < 8 || samples.Count % 4 != 0)
                throw new FormatException("Invalid Campaign sea route geometry.");

            controlPoints = new Vector2[points.Count / 2];
            for (int i = 0; i < controlPoints.Length; i++)
                controlPoints[i] = new Vector2(Number(points, i * 2), Number(points, i * 2 + 1));

            distanceToParameter = new Vector2[samples.Count / 4];
            for (int i = 0; i < distanceToParameter.Length; i++)
            {
                // Exported sample format: [normalized spline t, arc distance, x, y].
                var sample = new Vector2(Number(samples, i * 4 + 1), Number(samples, i * 4));
                if (i > 0 && (sample.x <= distanceToParameter[i - 1].x || sample.y <= distanceToParameter[i - 1].y))
                    throw new FormatException("Campaign sea route samples must be ordered by arc distance and parameter.");
                distanceToParameter[i] = sample;
            }
        }

        public float Length => distanceToParameter[distanceToParameter.Length - 1].x;

        public void Evaluate(float distance, out Vector2 position, out Vector2 tangent)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            int min = 0, max = distanceToParameter.Length - 1;
            while (max - min > 1)
            {
                int middle = (min + max) / 2;
                if (distanceToParameter[middle].x <= distance) min = middle;
                else max = middle;
            }

            var before = distanceToParameter[min];
            var after = distanceToParameter[max];
            int segmentCount = controlPoints.Length / 4;
            float parameter = Mathf.Lerp(before.y, after.y, Mathf.InverseLerp(before.x, after.x, distance)) * segmentCount;
            int segment = Mathf.Min((int)parameter, segmentCount - 1);
            float t = parameter - segment;
            int index = segment * 4;
            var a = Vector2.LerpUnclamped(controlPoints[index], controlPoints[index + 1], t);
            var b = Vector2.LerpUnclamped(controlPoints[index + 1], controlPoints[index + 2], t);
            var c = Vector2.LerpUnclamped(controlPoints[index + 2], controlPoints[index + 3], t);
            var ab = Vector2.LerpUnclamped(a, b, t);
            var bc = Vector2.LerpUnclamped(b, c, t);
            position = Vector2.LerpUnclamped(ab, bc, t);
            tangent = (bc - ab).normalized;
        }

        // JsonUtility does not deserialize the nested arrays in the art export.
        private static MatchCollection ReadArray(string json, string key)
        {
            var property = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\\[");
            if (!property.Success) throw new FormatException($"Campaign sea route is missing {key}.");
            int start = property.Index + property.Length;
            int depth = 1;
            for (int i = start; i < json.Length; i++)
            {
                if (json[i] == '[') depth++;
                if (json[i] == ']' && --depth == 0)
                    return Regex.Matches(json.Substring(start, i - start), @"-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?");
            }
            throw new FormatException($"Campaign sea route array {key} is incomplete.");
        }

        private static float Number(MatchCollection values, int index) =>
            float.Parse(values[index].Value, CultureInfo.InvariantCulture);
    }
}
