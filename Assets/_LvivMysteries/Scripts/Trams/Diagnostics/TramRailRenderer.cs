#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    /// <summary>Creates one low-overdraw mesh for both 1000 mm tram rails, flush with cobblestones.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TramRailRenderer : MonoBehaviour
    {
        public TramRoute route;
        public float gaugeMeters = 1f;
        public float railWidth = 0.075f;
        public float railHeightAboveGround = 0.055f;
        public float segmentMeters = 0.65f;
        public void Generate()
        {
            if (route == null) return;
            route.Rebuild();
            if (!route.Valid) return;
            var verts = new List<Vector3>();
            var indices = new List<int>();
            int count = Mathf.Max(2, Mathf.CeilToInt(route.LengthMeters / Mathf.Max(0.2f, segmentMeters)));
            for (int n = 0; n <= count; n++)
            {
                float metres = route.LengthMeters * n / count;
                Vector3 p = route.PositionAt(metres) + Vector3.up * railHeightAboveGround;
                Vector3 tangent = route.TangentAt(metres);
                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                for (int rail = 0; rail < 2; rail++)
                {
                    float offset = (rail == 0 ? -0.5f : 0.5f) * gaugeMeters;
                    Vector3 centre = p + right * offset;
                    verts.Add(transform.InverseTransformPoint(centre - right * railWidth * 0.5f));
                    verts.Add(transform.InverseTransformPoint(centre + right * railWidth * 0.5f));
                    if (n == 0) continue;
                    int current = 4 * n + rail * 2;
                    int previous = current - 4;
                    indices.Add(previous); indices.Add(current); indices.Add(current + 1);
                    indices.Add(previous); indices.Add(current + 1); indices.Add(previous + 1);
                }
            }
            var mesh = new Mesh { name = "Tram rails / 1000mm (generated)" };
            if (verts.Count > 65530) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
    }
}

#endif
