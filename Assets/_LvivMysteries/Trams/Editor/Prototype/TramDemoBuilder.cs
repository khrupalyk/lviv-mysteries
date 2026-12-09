#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LvivMysteries.Trams.Prototype;

namespace LvivMysteries.Trams.Prototype.Editor
{
    /// <summary>Creates an ISOLATED DEMO. Never moves or edits the real Rynok Square/OSM scene.</summary>
    public static class TramDemoBuilder
    {
        private const string Base = "Assets/_LvivMysteries/Trams/Diagnostics/Generated";
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("Tools/Lviv Mysteries/Trams/Create Demo Scene")]
        public static void CreateDemo()
        {
            EnsureFolders();
            SetupMaterials();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("LVIV TRAMS - DEMO ONLY / OSM geometry must replace paths");
            CreateEnvironment(root.transform);
            TramVehicleController tram = BuildTramPrefab();

            Transform trackParent = new GameObject("Illustrative tram routes (replace with imported railway=tram)").transform;
            trackParent.SetParent(root.transform);
            CreateRoute(trackParent, "Eastbound 1/2", tram,
                new[] { new Vector3(-112f, 0, -3.1f), new Vector3(-65f, 0, -3.1f),
                    new Vector3(-20f, 0, -3.0f), new Vector3(24f, 0, -2.3f),
                    new Vector3(67f, 0, 0.7f), new Vector3(112f, 0, 4f) }, 6f, 160f, 3f);
            CreateRoute(trackParent, "Westbound 2/1", tram,
                new[] { new Vector3(112f, 0, 7.3f), new Vector3(67f, 0, 4.0f),
                    new Vector3(24f, 0, 1.3f), new Vector3(-20f, 0, 0.8f),
                    new Vector3(-65f, 0, 0.9f), new Vector3(-112f, 0, 1.0f) }, 41f, 180f, 3.2f);

            GameObject camera = new GameObject("Demo Orthographic Camera");
            Camera main = camera.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.AddComponent<AudioListener>();
            main.orthographic = true; main.orthographicSize = 32f;
            camera.transform.position = new Vector3(-38f, 48f, -51f);
            camera.transform.rotation = Quaternion.LookRotation(new Vector3(0, 0, 6) - camera.transform.position);
            main.clearFlags = CameraClearFlags.Skybox;
            GameObject sunlight = new GameObject("Warm daylight");
            Light sun = sunlight.AddComponent<Light>(); sun.type = LightType.Directional;
            sun.intensity = 1.35f; sun.color = new Color(1f, 0.91f, 0.78f);
            sunlight.transform.rotation = Quaternion.Euler(45f, -33f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            string outPath = Base + "/LvivTramDemo.unity";
            EditorSceneManager.SaveScene(scene, outPath);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(outPath);
            Debug.Log("Lviv Tram demo saved: " + outPath +
                "\nPress PLAY for scheduled trams. Demo tracks are not georeferenced.");
        }

        private static void EnsureFolders()
        {
            string[] segments = { "Assets", "_LvivMysteries", "Trams", "Diagnostics", "Generated", "Materials" };
            string soFar = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string candidate = soFar + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(candidate))
                    AssetDatabase.CreateFolder(soFar, segments[i]);
                soFar = candidate;
            }
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = Base + "/Materials/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                m = new Material(shader) { name = name };
                m.color = color;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(m, path);
            }
            Materials[name] = m;
            return m;
        }

        private static void SetupMaterials()
        {
            MakeMaterial("Tram_Red", new Color(0.68f, 0.16f, 0.13f));
            MakeMaterial("Tram_Cream", new Color(0.94f, 0.83f, 0.62f));
            MakeMaterial("Tram_Roof", new Color(0.31f, 0.32f, 0.37f));
            MakeMaterial("Tram_Glass", new Color(0.16f, 0.27f, 0.33f));
            MakeMaterial("Tram_Wheel", new Color(0.10f, 0.10f, 0.13f));
            MakeMaterial("Tram_Light", new Color(1f, 0.78f, 0.22f));
            MakeMaterial("Rail_Metal", new Color(0.37f, 0.35f, 0.37f));
            MakeMaterial("Street_Stone", new Color(0.48f, 0.45f, 0.43f));
            MakeMaterial("Pavement", new Color(0.65f, 0.60f, 0.55f));
            MakeMaterial("Wall_Ochre", new Color(0.92f, 0.70f, 0.44f));
            MakeMaterial("Wall_Rose", new Color(0.81f, 0.47f, 0.41f));
            MakeMaterial("Wall_Mint", new Color(0.55f, 0.68f, 0.58f));
            MakeMaterial("Wall_Cream", new Color(0.88f, 0.78f, 0.64f));
            MakeMaterial("Brick_Roof", new Color(0.63f, 0.29f, 0.19f));
            MakeMaterial("Tree_Leaf", new Color(0.31f, 0.53f, 0.29f));
            MakeMaterial("Wood", new Color(0.42f, 0.25f, 0.14f));
            MakeMaterial("Water", new Color(0.29f, 0.61f, 0.75f));
        }

        private static GameObject Part(Transform parent, string name, Vector3 position,
            Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            return go;
        }
        private static void Rod(Transform parent, string name, Vector3 a,
            Vector3 b, float thickness, Material material)
        {
            GameObject r = Part(parent, name, (a + b) * 0.5f,
                new Vector3(thickness, thickness, Vector3.Distance(a, b)), material);
            r.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, (b - a).normalized);
        }

        private static TramVehicleController BuildTramPrefab()
        {
            string path = Base + "/KT4_Prototype.prefab";
            GameObject root = new GameObject("KT4 inspired two-section tram / pixel lowpoly");
            TramVehicleController vehicle = root.AddComponent<TramVehicleController>();
            TramAudio sound = root.AddComponent<TramAudio>();
            sound.motorLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_LvivMysteries/Resources/Trams/Audio/tram_motor_loop_original.wav");
            sound.bell = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_LvivMysteries/Resources/Trams/Audio/tram_bell_original.wav");
            Transform front = new GameObject("FrontSectionPivot").transform;
            Transform rear = new GameObject("RearSectionPivot").transform;
            front.SetParent(root.transform); rear.SetParent(root.transform);
            BuildSection(front, true);
            BuildSection(rear, false);
            GameObject connector = Part(root.transform, "Bending accordion connector", new Vector3(0, 1.75f, 0),
                new Vector3(1.90f, 2.25f, 0.8f), Materials["Tram_Roof"]);
            vehicle.flexibleConnector = connector.transform;
            vehicle.frontSection = front; vehicle.rearSection = rear;
            vehicle.halfCentreSpacing = 4.3f;
            TextMesh sign = new GameObject("Route number sign").AddComponent<TextMesh>();
            sign.transform.SetParent(front, false);
            sign.transform.localPosition = new Vector3(-0.28f, 2.56f, 4.32f);
            sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            sign.text = "1"; sign.fontSize = 48; sign.characterSize = 0.012f;
            sign.color = Color.black; vehicle.frontRouteSign = sign;
            vehicle.doors = root.GetComponentsInChildren<TramDoors>(true);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<TramVehicleController>();
        }

        private static void BuildSection(Transform pivot, bool leading)
        {
            var cream = Materials["Tram_Cream"]; var red = Materials["Tram_Red"];
            var glass = Materials["Tram_Glass"]; var roof = Materials["Tram_Roof"];
            Part(pivot, "Lower red body", new Vector3(0, 1.18f, 0f), new Vector3(2.18f, 1.40f, 8.35f), red);
            Part(pivot, "Upper cream body", new Vector3(0, 2.35f, 0f), new Vector3(2.18f, 1.1f, 8.35f), cream);
            Part(pivot, "Gray roof", new Vector3(0, 3.04f, 0), new Vector3(2.12f, 0.18f, 8.38f), roof);
            Part(pivot, "Cream mid stripe", new Vector3(0, 1.96f, 0), new Vector3(2.20f, 0.19f, 8.4f), cream);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.105f;
                for (int i = 0; i < 5; i++)
                {
                    float z = -3.35f + i * 1.55f;
                    if (side == 1 && (i == 1 || (leading && i == 4))) continue; // Doors on right side only.
                    Part(pivot, "Window " + side + "_" + i,
                        new Vector3(x, 2.47f, z), new Vector3(.025f, .72f, 1.28f), glass);
                }
                if (side != 1) continue; // Lviv-style prototype: passenger doors on the right.
                float[] doorPositions = leading ? new[] { -1.9f, 2.7f } : new[] { -1.9f };
                foreach (float doorZ in doorPositions)
                {
                    GameObject door = new GameObject("Sliding doors " + side + " " + doorZ);
                    door.transform.SetParent(pivot, false);
                    door.transform.localPosition = new Vector3(x, 1.9f, doorZ);
                    TramDoors animation = door.AddComponent<TramDoors>();
                    GameObject panelA = Part(door.transform, "Door A", new Vector3(0, 0, -0.22f),
                        new Vector3(.045f, 1.85f, .41f), cream);
                    GameObject panelB = Part(door.transform, "Door B", new Vector3(0, 0, 0.22f),
                        new Vector3(.045f, 1.85f, .41f), cream);
                    animation.leftPanel = panelA.transform;
                    animation.rightPanel = panelB.transform;
                    Part(panelA.transform, "Door glass", new Vector3(side * 0.59f, .12f, 0),
                        new Vector3(.025f, .49f, .57f), glass);
                    Part(panelB.transform, "Door glass", new Vector3(side * 0.59f, .12f, 0),
                        new Vector3(.025f, .49f, .57f), glass);
                }
            }
            Part(pivot, "End windscreen", new Vector3(0, 2.48f, leading ? 4.185f : -4.185f),
                new Vector3(1.85f, .85f, .035f), glass);
            for (int i = -1; i <= 1; i += 2)
            {
                Part(pivot, "Headlamp", new Vector3(i * .75f, 1.34f,
                    leading ? 4.19f : -4.19f), new Vector3(.2f, .18f, .035f),
                    Materials["Tram_Light"]);
            }
            // A wheel pair and short truck housing beneath each articulated section.
            Part(pivot, "Truck", new Vector3(0, .46f, 0),
                new Vector3(1.75f, .38f, 2.1f), Materials["Tram_Wheel"]);
            for (int side = -1; side <= 1; side += 2)
                for (int axle = -1; axle <= 1; axle += 2)
                    Part(pivot, "Visible wheel", new Vector3(side * 1.09f, .38f, axle * 0.7f),
                        new Vector3(.16f, .52f, .56f), Materials["Tram_Wheel"]);
            if (leading)
            {
                Transform pantograph = new GameObject("Pantograph").transform;
                pantograph.SetParent(pivot, false);
                Rod(pantograph, "Pantograph left leg", new Vector3(-.55f, 3.14f, -.5f),
                    new Vector3(0, 4.45f, .35f), .075f, red);
                Rod(pantograph, "Pantograph right leg", new Vector3(.55f, 3.14f, -.5f),
                    new Vector3(0, 4.45f, .35f), .075f, red);
                Rod(pantograph, "Pantograph top", new Vector3(-.7f, 4.45f, .35f),
                    new Vector3(.7f, 4.45f, .35f), .08f, Materials["Tram_Wheel"]);
            }
        }

        private static void CreateRoute(Transform parent, string name,
            TramVehicleController prefab, Vector3[] points,
            float startDelay, float headway, float speed)
        {
            GameObject routeGO = new GameObject(name + " track centreline");
            routeGO.transform.SetParent(parent);
            TramRoute route = routeGO.AddComponent<TramRoute>();
            route.waypoints = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject point = new GameObject("Track waypoint " + i);
                point.transform.position = points[i];
                point.transform.SetParent(routeGO.transform, true);
                route.waypoints[i] = point.transform;
            }
            route.Rebuild();
            GameObject stop = new GameObject("Tram stop / illustrative stop position");
            stop.transform.position = route.PositionAt(route.LengthMeters * 0.52f);
            stop.transform.SetParent(routeGO.transform, true);
            TramStopMarker marker = stop.AddComponent<TramStopMarker>();
            marker.displayName = "Площа Ринок";
            marker.dwellSeconds = 12f; marker.Bind(route);
            route.stops = new[] { marker };

            GameObject rail = new GameObject("Embedded metre-gauge rails");
            rail.transform.SetParent(routeGO.transform);
            TramRailRenderer rails = rail.AddComponent<TramRailRenderer>();
            rails.route = route;
            rails.GetComponent<MeshRenderer>().sharedMaterial = Materials["Rail_Metal"];
            rails.Generate();
            Mesh generatedRail = rail.GetComponent<MeshFilter>().sharedMesh;
            if (generatedRail != null)
            {
                string safeName = name.Replace(' ', '_').Replace('/', '_');
                string meshPath = Base + "/" + safeName + "_Rails.asset";
                AssetDatabase.CreateAsset(generatedRail, meshPath);
            }

            GameObject overhead = new GameObject("Tram overhead contact wire");
            overhead.transform.SetParent(routeGO.transform);
            LineRenderer wire = overhead.AddComponent<LineRenderer>();
            wire.positionCount = Mathf.Max(2, Mathf.CeilToInt(route.LengthMeters / 2.5f));
            wire.useWorldSpace = true; wire.widthMultiplier = .045f;
            wire.sharedMaterial = Materials["Tram_Wheel"];
            for (int i = 0; i < wire.positionCount; i++)
                wire.SetPosition(i, route.PositionAt(route.LengthMeters * i /
                    (wire.positionCount - 1)) + Vector3.up * 4.6f);

            GameObject sign = Part(routeGO.transform, "Stop marker sign", marker.transform.position +
                new Vector3(2.8f, 2.6f, 0), new Vector3(0.13f, 1f, .62f), Materials["Tram_Cream"]);
            Part(sign.transform, "pole", new Vector3(0, -2.1f, 0), new Vector3(.4f, 3.2f, .25f), Materials["Tram_Roof"]);
            GameObject dispatcherGO = new GameObject("Scheduled trams / traffic dispatcher");
            dispatcherGO.transform.SetParent(routeGO.transform);
            TramDispatcher dispatcher = dispatcherGO.AddComponent<TramDispatcher>();
            dispatcher.route = route; dispatcher.vehiclePrefab = prefab;
            dispatcher.firstDepartureDelaySeconds = startDelay;
            dispatcher.headwaySeconds = headway;
            dispatcher.randomVariationSeconds = 16f;
            dispatcher.movementSpeedMetersPerSecond = speed;
            dispatcher.routeNumbers = new[] { "1", "2" };
            dispatcher.maximumActiveTrams = 2;
        }

        private static void CreateEnvironment(Transform parent)
        {
            Part(parent, "Cobblestone street demo / NOT true geographic map",
                new Vector3(0, -0.26f, 0), new Vector3(230, .5f, 78), Materials["Street_Stone"]);
            Part(parent, "Pedestrian pavement", new Vector3(0, 0.01f, 13),
                new Vector3(220f, 0.15f, 15), Materials["Pavement"]);
            for (int i = 0; i < 11; i++)
            {
                float x = -96 + i * 19f;
                Material wall = Materials[new[] { "Wall_Ochre", "Wall_Rose", "Wall_Mint", "Wall_Cream" }[i % 4]];
                GameObject b = Part(parent, "Stylized historic facade", new Vector3(x, 7, 26),
                    new Vector3(17f, 14f + (i % 3) * 1.5f, 8f), wall);
                Part(b.transform, "Roof", new Vector3(0, .57f, 0),
                    new Vector3(1.08f, .12f, 1.14f), Materials["Brick_Roof"]);
                for (int row = 0; row < 3; row++)
                    for (int col = -1; col <= 1; col++)
                        Part(b.transform, "Window", new Vector3(col * .27f, -.23f + row * .24f, -.505f),
                            new Vector3(.14f, .17f, .015f), Materials["Tram_Glass"]);
            }
            // Landmark silhouette to provide a square-like context, not a surveyed reconstruction.
            GameObject townHall = Part(parent, "Town Hall illustrative silhouette", new Vector3(42, 8, 53),
                new Vector3(26, 16, 21), Materials["Wall_Cream"]);
            Part(townHall.transform, "Town Hall tower", new Vector3(0, 1.12f, 0),
                new Vector3(.21f, 1.4f, .25f), Materials["Wall_Cream"]);
            for (int i = 0; i < 9; i++)
            {
                float x = -86 + i * 22;
                GameObject trunk = Part(parent, "Tree trunk", new Vector3(x, 2.1f, 14.1f),
                    new Vector3(.68f, 4.2f, .68f), Materials["Wood"]);
                Part(trunk.transform, "Leaf crown", new Vector3(0, 1.0f, 0),
                    new Vector3(4.8f, 2.9f, 4.8f), Materials["Tree_Leaf"]);
            }
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Optional pedestrian safety test / Player tag";
            player.transform.position = new Vector3(-11, 1.0f, 16);
            player.tag = "Player";
            player.GetComponent<MeshRenderer>().sharedMaterial = Materials["Tram_Cream"];
            player.transform.SetParent(parent);
        }
    }
}
#endif
