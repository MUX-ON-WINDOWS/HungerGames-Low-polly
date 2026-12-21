using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena.EditorTools.Setup
{
    /// <summary>
    /// Procedural flat-shaded meshes for placeholder art: prisms, cones, rocks and terrain.
    /// Every triangle gets its own vertices so normals are faceted (classic low-poly look).
    /// </summary>
    internal static class LowPolyMeshBuilder
    {
        /// <summary>
        /// A prism/frustum around the Y axis with its base at y = 0.
        /// topRadius = 0 produces a cone.
        /// </summary>
        public static Mesh Frustum(string name, int sides, float bottomRadius, float topRadius, float height, bool capBottom = true)
        {
            sides = Mathf.Max(3, sides);
            var triangles = new List<Vector3>();

            for (int i = 0; i < sides; i++)
            {
                float a0 = (float)i / sides * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / sides * Mathf.PI * 2f;

                Vector3 b0 = new Vector3(Mathf.Cos(a0) * bottomRadius, 0f, Mathf.Sin(a0) * bottomRadius);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * bottomRadius, 0f, Mathf.Sin(a1) * bottomRadius);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * topRadius, height, Mathf.Sin(a0) * topRadius);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * topRadius, height, Mathf.Sin(a1) * topRadius);
                Vector3 top = new Vector3(0f, height, 0f);

                // Side (clockwise winding when seen from outside = front face in Unity).
                AddTriangle(triangles, b0, t0, b1);
                if (topRadius > 0f)
                {
                    AddTriangle(triangles, b1, t0, t1);
                    AddTriangle(triangles, top, t1, t0);
                }

                if (capBottom)
                {
                    AddTriangle(triangles, Vector3.zero, b0, b1);
                }
            }

            return Build(name, triangles);
        }

        /// <summary>A jittered icosahedron: a convincing low-poly rock or tree canopy.</summary>
        public static Mesh Rock(string name, int seed, float radius, Vector3 scale, float jitter = 0.25f)
        {
            var random = new System.Random(seed);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;

            var vertices = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };

            for (int i = 0; i < vertices.Count; i++)
            {
                float noise = 1f + ((float)random.NextDouble() * 2f - 1f) * jitter;
                Vector3 v = vertices[i].normalized * radius * noise;
                vertices[i] = Vector3.Scale(v, scale);
            }

            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            var triangles = new List<Vector3>(faces.Length);
            for (int i = 0; i < faces.Length; i += 3)
            {
                // With this index order, cross(b - a, c - a) points outward, which Unity treats as the front face.
                AddTriangle(triangles, vertices[faces[i]], vertices[faces[i + 1]], vertices[faces[i + 2]]);
            }

            return Build(name, triangles);
        }

        /// <summary>A square grid terrain centered on the origin, heights from a sampling function.</summary>
        public static Mesh Terrain(string name, float size, int cellsPerSide, Func<float, float, float> sampleHeight)
        {
            var triangles = new List<Vector3>(cellsPerSide * cellsPerSide * 6);
            float cell = size / cellsPerSide;
            float half = size * 0.5f;

            for (int z = 0; z < cellsPerSide; z++)
            {
                for (int x = 0; x < cellsPerSide; x++)
                {
                    float x0 = -half + x * cell;
                    float z0 = -half + z * cell;
                    float x1 = x0 + cell;
                    float z1 = z0 + cell;

                    Vector3 p00 = new Vector3(x0, sampleHeight(x0, z0), z0);
                    Vector3 p10 = new Vector3(x1, sampleHeight(x1, z0), z0);
                    Vector3 p01 = new Vector3(x0, sampleHeight(x0, z1), z1);
                    Vector3 p11 = new Vector3(x1, sampleHeight(x1, z1), z1);

                    // Alternate the diagonal for a less regular, more natural facet pattern.
                    if (((x + z) & 1) == 0)
                    {
                        AddTriangle(triangles, p00, p01, p11);
                        AddTriangle(triangles, p00, p11, p10);
                    }
                    else
                    {
                        AddTriangle(triangles, p00, p01, p10);
                        AddTriangle(triangles, p10, p01, p11);
                    }
                }
            }

            return Build(name, triangles);
        }

        /// <summary>Unit cube centered on the origin (scale it with the transform). Readable, so it can be static-batched at runtime.</summary>
        public static Mesh Box(string name)
        {
            var triangles = new List<Vector3>();
            Vector3[] c =
            {
                new(-0.5f, -0.5f, -0.5f), new(0.5f, -0.5f, -0.5f), new(0.5f, -0.5f, 0.5f), new(-0.5f, -0.5f, 0.5f),
                new(-0.5f, 0.5f, -0.5f), new(0.5f, 0.5f, -0.5f), new(0.5f, 0.5f, 0.5f), new(-0.5f, 0.5f, 0.5f),
            };

            AddQuadOutward(triangles, c[4], c[5], c[6], c[7], Vector3.zero); // top
            AddQuadOutward(triangles, c[0], c[1], c[2], c[3], Vector3.zero); // bottom
            AddQuadOutward(triangles, c[0], c[1], c[5], c[4], Vector3.zero); // back (-Z)
            AddQuadOutward(triangles, c[3], c[2], c[6], c[7], Vector3.zero); // front (+Z)
            AddQuadOutward(triangles, c[0], c[3], c[7], c[4], Vector3.zero); // left
            AddQuadOutward(triangles, c[1], c[2], c[6], c[5], Vector3.zero); // right
            return Build(name, triangles);
        }

        /// <summary>
        /// Triangular prism for gable roofs: base 1 x 1 at y = 0 (centered on X/Z), ridge along Z at y = 1.
        /// </summary>
        public static Mesh GablePrism(string name)
        {
            var triangles = new List<Vector3>();
            Vector3 center = new Vector3(0f, 0.33f, 0f);
            Vector3 bl = new(-0.5f, 0f, -0.5f), br = new(0.5f, 0f, -0.5f), fl = new(-0.5f, 0f, 0.5f), fr = new(0.5f, 0f, 0.5f);
            Vector3 rb = new(0f, 1f, -0.5f), rf = new(0f, 1f, 0.5f);

            AddQuadOutward(triangles, bl, fl, rf, rb, center); // left slope
            AddQuadOutward(triangles, br, fr, rf, rb, center); // right slope
            AddQuadOutward(triangles, bl, br, fr, fl, center); // bottom
            AddTriangleOutward(triangles, bl, br, rb, center); // back gable
            AddTriangleOutward(triangles, fl, fr, rf, center); // front gable
            return Build(name, triangles);
        }

        private static void AddQuadOutward(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 shapeCenter)
        {
            AddTriangleOutward(list, a, b, c, shapeCenter);
            AddTriangleOutward(list, a, c, d, shapeCenter);
        }

        /// <summary>Adds a triangle whose front face points away from the shape center (valid for convex shapes).</summary>
        private static void AddTriangleOutward(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c, Vector3 shapeCenter)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Vector3 outward = (a + b + c) / 3f - shapeCenter;
            if (Vector3.Dot(normal, outward) < 0f)
            {
                AddTriangle(list, a, c, b);
            }
            else
            {
                AddTriangle(list, a, b, c);
            }
        }

        private static void AddTriangle(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c)
        {
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        private static Mesh Build(string name, List<Vector3> triangleVertices)
        {
            var mesh = new Mesh { name = name };
            if (triangleVertices.Count > 65535)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            var indices = new int[triangleVertices.Count];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = i;
            }

            mesh.SetVertices(triangleVertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
