#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using LvivMysteries.Trams.Prototype;

namespace LvivMysteries.Trams.Prototype.Editor
{
    /// <summary>PREVIEW ONLY: import fragmented real rail ways, inspect them, join routes later.</summary>
    public static class TramOsmTrackImporter
    {
        [Serializable] private sealed class OSMPoint { public float x, y, z; }
        [Serializable] private sealed class OSMSegment
        {
            public string osmWayId;
            public string tags;
            public OSMPoint[] points;
        }
        [Serializable] private sealed class OSMStop
        {
            public string osmNodeId;
            public string name;
            public OSMPoint point;
        }
        [Serializable] private sealed class Bundle
        {
            public double originLat, originLon;
            public string projection;
            public string coordinateConvention;
            public OSMSegment[] segments;
            public OSMStop[] stops;
        }

        [MenuItem("Tools/Lviv Mysteries/Trams/Import OSM Track Preview JSON")]
        public static void Import()
        {
            string file = EditorUtility.OpenFilePanel("Select converted Overpass tram JSON", "", "json");
            if (string.IsNullOrEmpty(file)) return;
            Bundle bundle = JsonUtility.FromJson<Bundle>(File.ReadAllText(file));
            if (bundle == null || bundle.segments == null)
            { Debug.LogError("Invalid JSON: no segments array."); return; }
            if (bundle.projection != "EPSG:32635" || Math.Abs(bundle.originLat-49.8418)>1e-7 || Math.Abs(bundle.originLon-24.0315)>1e-7)
            { Debug.LogError("Track preview must use the existing EPSG:32635 map origin 49.8418, 24.0315. Use Tools/convert_tram_overpass_080.py."); return; }
            GameObject root = new GameObject("OSM TRAM TRACK PREVIEW / MUST ALIGN TO EXISTING MAP ORIGIN");
            Undo.RegisterCreatedObjectUndo(root, "Import real tram tracks preview");
            int imported = 0;
            foreach (var segment in bundle.segments)
            {
                if (segment?.points == null || segment.points.Length < 2) continue;
                GameObject line = new GameObject("OSM Way " + segment.osmWayId);
                line.transform.SetParent(root.transform);
                TramRoute route = line.AddComponent<TramRoute>();
                route.waypoints = new Transform[segment.points.Length];
                for (int i = 0; i < segment.points.Length; i++)
                {
                    GameObject p = new GameObject("Rail P" + i);
                    p.transform.position = new Vector3(segment.points[i].x,
                        segment.points[i].y, segment.points[i].z);
                    p.transform.SetParent(line.transform, true);
                    route.waypoints[i] = p.transform;
                }
                route.smoothCorners = false;
                route.Rebuild();
                // Asset preview = collision-free, with distinct rail lines.
                GameObject rail = new GameObject("Rail pair / preview");
                rail.transform.SetParent(line.transform);
                TramRailRenderer rails = rail.AddComponent<TramRailRenderer>();
                rails.route = route; rails.Generate();
                // MeshFilter sharedMesh is only a temporary preview. The agent should save
                // final rail meshes as assets after stitching tracks and checking the map.
                imported++;
            }
            if (bundle.stops != null)
                foreach (var s in bundle.stops)
                {
                    if (s?.point == null) continue;
                    GameObject stop = new GameObject("Mapped stop " + s.name + " (" + s.osmNodeId + ")");
                    stop.transform.SetParent(root.transform);
                    stop.transform.position = new Vector3(s.point.x, s.point.y, s.point.z);
                }
            Selection.activeGameObject = root;
            Debug.Log($"Imported {imported} individual OSM rail segments for review. " +
                "No tram is dispatched until an agent stitches, aligns, and validates these paths.");
        }
    }
}
#endif
