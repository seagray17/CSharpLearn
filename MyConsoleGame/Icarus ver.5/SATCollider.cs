using System;
using System.Collections.Generic;

namespace IcarusPlatformer
{
    public class SATPolygon
    {
        public Vector2[] Vertices { get; private set; }

        public SATPolygon(Vector2[] vertices)
        {
            Vertices = vertices;
        }

        public static SATPolygon CreateBox(Vector2 center, float width, float height, float angleRad = 0f)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            Vector2[] local = new Vector2[]
            {
                new Vector2(-hw, -hh),
                new Vector2(hw, -hh),
                new Vector2(hw, hh),
                new Vector2(-hw, hh)
            };

            Vector2[] world = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                world[i] = center + (angleRad != 0f ? local[i].Rotate(angleRad) : local[i]);
            }
            return new SATPolygon(world);
        }

        public Vector2[] GetAxes()
        {
            Vector2[] axes = new Vector2[Vertices.Length];
            for (int i = 0; i < Vertices.Length; i++)
            {
                Vector2 p1 = Vertices[i];
                Vector2 p2 = Vertices[(i + 1) % Vertices.Length];
                Vector2 edge = p2 - p1;
                axes[i] = new Vector2(-edge.Y, edge.X).Normalized;
            }
            return axes;
        }

        public (float min, float max) Project(Vector2 axis)
        {
            float min = Vector2.Dot(axis, Vertices[0]);
            float max = min;
            for (int i = 1; i < Vertices.Length; i++)
            {
                float p = Vector2.Dot(axis, Vertices[i]);
                if (p < min) min = p;
                if (p > max) max = p;
            }
            return (min, max);
        }

        public static bool CheckCollision(SATPolygon a, SATPolygon b, out Vector2 mtv)
        {
            mtv = Vector2.Zero;
            float minOverlap = float.MaxValue;
            Vector2 smallestAxis = Vector2.Zero;

            var axes = new List<Vector2>();
            axes.AddRange(a.GetAxes());
            axes.AddRange(b.GetAxes());

            foreach (var axis in axes)
            {
                if (axis.Length < 0.0001f) continue;

                var (minA, maxA) = a.Project(axis);
                var (minB, maxB) = b.Project(axis);

                if (maxA < minB || maxB < minA)
                {
                    return false;
                }

                float overlap = MathF.Min(maxA, maxB) - MathF.Max(minA, minB);
                if (overlap < minOverlap)
                {
                    minOverlap = overlap;
                    smallestAxis = axis;
                }
            }

            Vector2 centerA = a.GetCenter();
            Vector2 centerB = b.GetCenter();
            Vector2 dir = centerA - centerB;
            if (Vector2.Dot(dir, smallestAxis) < 0)
            {
                smallestAxis = smallestAxis * -1f;
            }

            mtv = smallestAxis * minOverlap;
            return true;
        }

        public Vector2 GetCenter()
        {
            float sx = 0, sy = 0;
            foreach (var v in Vertices)
            {
                sx += v.X;
                sy += v.Y;
            }
            return new Vector2(sx / Vertices.Length, sy / Vertices.Length);
        }
    }
}
