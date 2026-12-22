using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace PCTrainer.Building
{
    /// <summary>A scene builder: found automatically by "PC Trainer > Construire toutes les scènes".</summary>
    public interface ISceneBuilder
    {
        int Index { get; }
        string SceneName { get; }
        void Build();
    }

    public struct Opening
    {
        public char wall;     // 'N' (+z), 'S' (-z), 'E' (+x), 'W' (-x)
        public float center;  // position along the wall, from its middle
        public float width;
        public float height;
        public Opening(char wall, float center, float width, float height) { this.wall = wall; this.center = center; this.width = width; this.height = height; }
    }

    public enum Fit { Uniform, Stretch }

    /// <summary>Helpers used by every scene builder (materials, primitives, rooms, player, UI, NavMesh...).</summary>
    public static class PCTBuild
    {
        public const string Root = "Assets/PCTrainer";
        public const string CoreRoot = Root + "/Core";
        public const string Generated = Root + "/Generated";
        public const string UIPath = CoreRoot + "/Resources/UI";

        public static string ScenePath(string name) => $"{Generated}/Scenes/{name}.unity";

        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        // ================================================================== folders / scenes
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static Scene NewScene()
        {
            matCache.Clear();
            EnsureTags("Socket", "Crate", "Dust", "Server");
            EnsurePanelSettings();
            EnsureTextMaterial();
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        public static void SaveScene(Scene scene, string name)
        {
            EnsureFolder(Generated + "/Scenes");
            string path = ScenePath(name);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);

            var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            list.Add(new EditorBuildSettingsScene(path, true));
            string prefix = Generated + "/Scenes/";
            var ours = list.Where(s => s.path.StartsWith(prefix) && File.Exists(s.path)).OrderBy(s => Path.GetFileName(s.path));
            var others = list.Where(s => !s.path.StartsWith(prefix));
            EditorBuildSettings.scenes = ours.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[PC Trainer] Scène construite : {path}");
        }

        public static void EnsureTags(params string[] tags)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("tags");
            bool changed = false;
            foreach (var tag in tags)
            {
                bool found = false;
                for (int i = 0; i < prop.arraySize; i++)
                    if (prop.GetArrayElementAtIndex(i).stringValue == tag) { found = true; break; }
                if (found) continue;
                prop.InsertArrayElementAtIndex(prop.arraySize);
                prop.GetArrayElementAtIndex(prop.arraySize - 1).stringValue = tag;
                changed = true;
            }
            if (changed) so.ApplyModifiedProperties();
        }

        // ================================================================== materials
        public static bool IsURP => GraphicsSettings.currentRenderPipeline != null;

        public static Material Mat(string name, Color color, float smoothness = 0.3f, float metallic = 0f, Color? emission = null)
        {
            if (matCache.TryGetValue(name, out var cached) && cached) return cached;
            EnsureFolder(Generated + "/Materials");
            string path = $"{Generated}/Materials/{name}.mat";
            var shader = Shader.Find(IsURP ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null) shader = Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            matCache[name] = m;
            return m;
        }

        public static Material Glow(string name, Color c, float intensity = 2f) => Mat(name, c * 0.5f, 0.5f, 0f, c * intensity);

        // ================================================================== primitives
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m,
                                      bool collider = true, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            if (m) go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material m, bool collider = true, Vector3? euler = null)
            => Prim(PrimitiveType.Cube, name, parent, localPos, size, m, collider, euler);

        /// <summary>Cylinder with real diameter / height (Unity's cylinder is 1 wide, 2 high).</summary>
        public static GameObject Cyl(string name, Transform parent, Vector3 localPos, float diameter, float height, Material m, bool collider = false, Vector3? euler = null)
            => Prim(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(diameter, height * 0.5f, diameter), m, collider, euler);

        public static GameObject Sphere(string name, Transform parent, Vector3 localPos, float diameter, Material m, bool collider = false)
            => Prim(PrimitiveType.Sphere, name, parent, localPos, Vector3.one * diameter, m, collider);

        public static GameObject Group(string name, Transform parent, Vector3 localPos = default, float yaw = 0f)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        public static void Strip<T>(GameObject go) where T : Component
        {
            foreach (var c in go.GetComponentsInChildren<T>(true)) Object.DestroyImmediate(c);
        }

        // ================================================================== library visuals
        /// <summary>
        /// Creates the visual for "key": the model from the Prefab Library if one is assigned (scaled to "size"),
        /// otherwise the primitive fallback. alignBottom = origin on the floor, else origin at the centre.
        /// </summary>
        public static GameObject Visual(string key, Transform parent, Vector3 localPos, Vector3 size, Action<Transform> fallback,
                                        Fit fit = Fit.Uniform, bool alignBottom = false, float yaw = 0f, bool solid = false, string note = null)
        {
            var entry = PrefabLibrary.Instance.Ensure(key, note);
            var holder = Group(key + "_Visual", parent, localPos, yaw).transform;

            if (entry.prefab != null)
            {
                var scaler = Group("Scaler", holder).transform;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, scaler);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(entry.rotationOffset);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                var b = LocalBounds(inst, holder);
                if (b.size.sqrMagnitude > 1e-8f)
                {
                    Vector3 target = size * entry.scaleMultiplier;
                    Vector3 s;
                    if (fit == Fit.Stretch)
                        s = new Vector3(Ratio(target.x, b.size.x), Ratio(target.y, b.size.y), Ratio(target.z, b.size.z));
                    else
                    {
                        float f = float.MaxValue;
                        if (target.x > 0 && b.size.x > 1e-5f) f = Mathf.Min(f, target.x / b.size.x);
                        if (target.y > 0 && b.size.y > 1e-5f) f = Mathf.Min(f, target.y / b.size.y);
                        if (target.z > 0 && b.size.z > 1e-5f) f = Mathf.Min(f, target.z / b.size.z);
                        if (f == float.MaxValue) f = 1f;
                        s = Vector3.one * f;
                    }
                    scaler.localScale = s;
                    b = LocalBounds(inst, holder);
                    Vector3 anchor = alignBottom ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
                    scaler.localPosition = -anchor;
                    if (solid)
                    {
                        var bb = LocalBounds(inst, holder);
                        var col = holder.gameObject.AddComponent<BoxCollider>();
                        col.center = bb.center;
                        col.size = bb.size;
                    }
                }
            }
            else fallback?.Invoke(holder);
            return holder.gameObject;
        }

        static float Ratio(float target, float current) => current > 1e-5f && target > 0f ? target / current : 1f;

        /// <summary>Bounds of all meshes of "go", expressed in the local space of "space".</summary>
        public static Bounds LocalBounds(GameObject go, Transform space)
        {
            bool has = false;
            var b = new Bounds();
            void Add(Bounds mb, Transform t)
            {
                Vector3 c = mb.center, e = mb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                    var p = space.InverseTransformPoint(t.TransformPoint(corner));
                    if (!has) { b = new Bounds(p, Vector3.zero); has = true; }
                    else b.Encapsulate(p);
                }
            }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) Add(mf.sharedMesh.bounds, mf.transform);
            foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (sm.sharedMesh) Add(sm.sharedMesh.bounds, sm.transform);
            return b;
        }

        // ================================================================== environment
        public static void SetupLighting(Color sky, Color equator, Color ground, float sunIntensity = 0.55f)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = false;

            var sun = new GameObject("Directional Light");
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = sunIntensity;
            l.color = new Color(1f, 0.97f, 0.92f);
            l.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        }

        public static Light PointLight(Transform parent, Vector3 pos, Color color, float intensity, float range, Material fixture = null)
        {
            var go = Group("Light", parent, pos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            if (fixture) Box("LightPanel", go.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.2f, 0.04f, 0.3f), fixture, false);
            return l;
        }

        /// <summary>Floor split in tiles (better lighting), 4 walls with openings, ceiling, skirting boards.</summary>
        public static Transform Room(Transform parent, string name, float width, float depth, float height,
                                     Material floorA, Material floorB, Material wall, Material ceiling, Material trim, params Opening[] openings)
        {
            var root = Group(name, parent).transform;
            const float tile = 4f;
            int nx = Mathf.CeilToInt(width / tile), nz = Mathf.CeilToInt(depth / tile);
            float tx = width / nx, tz = depth / nz;
            var floor = Group("Floor", root).transform;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Box($"Tile_{i}_{j}", floor,
                        new Vector3(-width / 2f + tx * (i + 0.5f), -0.1f, -depth / 2f + tz * (j + 0.5f)),
                        new Vector3(tx, 0.2f, tz), ((i + j) % 2 == 0) ? floorA : floorB);

            Box("Ceiling", root, new Vector3(0f, height + 0.1f, 0f), new Vector3(width + 0.4f, 0.2f, depth + 0.4f), ceiling);

            const float t = 0.2f;
            WallAlongX(root, "Wall_N", depth / 2f + t / 2f, width, height, t, wall, trim, openings.Where(o => o.wall == 'N'), -1f);
            WallAlongX(root, "Wall_S", -depth / 2f - t / 2f, width, height, t, wall, trim, openings.Where(o => o.wall == 'S'), 1f);
            WallAlongZ(root, "Wall_E", width / 2f + t / 2f, depth, height, t, wall, trim, openings.Where(o => o.wall == 'E'), -1f);
            WallAlongZ(root, "Wall_W", -width / 2f - t / 2f, depth, height, t, wall, trim, openings.Where(o => o.wall == 'W'), 1f);
            return root;
        }

        static void WallAlongX(Transform root, string name, float z, float length, float h, float t, Material m, Material trim, IEnumerable<Opening> ops, float inward)
        {
            float cursor = -length / 2f - t;
            foreach (var o in ops.OrderBy(o => o.center))
            {
                Segment(cursor, o.center - o.width / 2f);
                Box(name + "_Lintel", root, new Vector3(o.center, (o.height + h) / 2f, z), new Vector3(o.width, h - o.height, t), m);
                cursor = o.center + o.width / 2f;
            }
            Segment(cursor, length / 2f + t);

            void Segment(float s, float e)
            {
                if (e - s < 0.01f) return;
                Box(name, root, new Vector3((s + e) / 2f, h / 2f, z), new Vector3(e - s, h, t), m);
                if (trim) Box(name + "_Trim", root, new Vector3((s + e) / 2f, 0.06f, z + inward * (t / 2f + 0.01f)), new Vector3(e - s, 0.12f, 0.02f), trim, false);
            }
        }

        static void WallAlongZ(Transform root, string name, float x, float length, float h, float t, Material m, Material trim, IEnumerable<Opening> ops, float inward)
        {
            float cursor = -length / 2f - t;
            foreach (var o in ops.OrderBy(o => o.center))
            {
                Segment(cursor, o.center - o.width / 2f);
                Box(name + "_Lintel", root, new Vector3(x, (o.height + h) / 2f, o.center), new Vector3(t, h - o.height, o.width), m);
                cursor = o.center + o.width / 2f;
            }
            Segment(cursor, length / 2f + t);

            void Segment(float s, float e)
            {
                if (e - s < 0.01f) return;
                Box(name, root, new Vector3(x, h / 2f, (s + e) / 2f), new Vector3(t, h, e - s), m);
                if (trim) Box(name + "_Trim", root, new Vector3(x + inward * (t / 2f + 0.01f), 0.06f, (s + e) / 2f), new Vector3(0.02f, 0.12f, e - s), trim, false);
            }
        }

        /// <summary>Wall sign: dark plate + text. "normal" = direction the sign faces (into the room).</summary>
        public static GameObject Sign(Transform parent, Vector3 worldPos, Vector3 normal, string text, float letterHeight, Color textColor, Material plate)
        {
            var go = Group("Sign_" + text, parent);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.LookRotation(-normal);
            float w = text.Length * letterHeight * 0.62f + letterHeight * 1.2f;
            Box("Plate", go.transform, new Vector3(0f, 0f, 0.02f), new Vector3(w, letterHeight * 2.0f, 0.03f), plate, false);
            WorldText.Create(go.transform, new Vector3(0f, 0f, -0.002f), text, letterHeight, textColor);
            return go;
        }

        // ================================================================== NavMesh
        /// <summary>Bakes the NavMesh from the static geometry built so far and saves it as an asset. [AI NAVIGATION]</summary>
        public static NavMeshSurface BakeNavMesh(string sceneName)
        {
            var go = new GameObject("NavMesh");
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            EnsureFolder(Generated + "/NavMesh");
            string path = $"{Generated}/NavMesh/{sceneName}_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            if (surface.navMeshData != null)
            {
                AssetDatabase.CreateAsset(surface.navMeshData, path);
                EditorUtility.SetDirty(surface);
            }
            go.AddComponent<NavMeshBootstrap>();
            return surface;
        }

        // ================================================================== UI
        public static PanelSettings EnsurePanelSettings()
        {
            string path = CoreRoot + "/Resources/PCT_PanelSettings.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (ps) return ps;
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UIPath + "/PCT_Theme.tss");
            AssetDatabase.CreateAsset(ps, path);
            AssetDatabase.SaveAssets();
            return ps;
        }

        static void EnsureTextMaterial()
        {
            string path = CoreRoot + "/Resources/PCT_TextMaterial.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            var shader = Shader.Find("PCTrainer/WorldText");
            if (shader == null) return;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var m = new Material(shader) { mainTexture = font ? font.material.mainTexture : null };
            AssetDatabase.CreateAsset(m, path);
        }

        public static UIDocument CreateUIDocument(string name, string uxmlFile, int sortingOrder)
        {
            var go = new GameObject(name);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = EnsurePanelSettings();
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{UIPath}/{uxmlFile}");
            doc.sortingOrder = sortingOrder;
            if (doc.visualTreeAsset == null) Debug.LogError($"[PC Trainer] UXML introuvable : {UIPath}/{uxmlFile}");
            return doc;
        }

        public static HudController CreateHud()
        {
            var doc = CreateUIDocument("HUD", "HUD.uxml", 0);
            return doc.gameObject.AddComponent<HudController>();
        }

        public static void CreatePauseMenu()
        {
            var doc = CreateUIDocument("PauseMenu", "PauseMenu.uxml", 10);
            doc.gameObject.AddComponent<PauseMenuController>();
        }

        // ================================================================== player
        public static GameObject CreatePlayer(Vector3 position, float yaw)
        {
            var go = new GameObject("Player") { tag = "Player" };
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;

            var camGo = new GameObject("PlayerCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(go.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();

            var fps = go.AddComponent<FirstPersonController>();
            fps.cameraPivot = camGo.transform;
            var grabber = go.AddComponent<Grabber>();
            grabber.cam = cam;
            var inter = go.AddComponent<PlayerInteractor>();
            inter.cam = cam;
            return go;
        }

        // ================================================================== gameplay objects
        public static Button3D CreateButton(Transform parent, Vector3 localPos, float yaw, string prompt, Color color)
        {
            var root = Group("Button_" + prompt, parent, localPos, yaw);
            Box("Base", root.transform, Vector3.zero, new Vector3(0.14f, 0.14f, 0.04f), Mat("ButtonBase", new Color(0.15f, 0.16f, 0.18f)));
            var cap = Cyl("Cap", root.transform, new Vector3(0f, 0f, -0.03f), 0.09f, 0.03f, Glow("Button_" + ColorUtility.ToHtmlStringRGB(color), color, 1.5f), false, new Vector3(90f, 0f, 0f));
            var b = root.AddComponent<Button3D>();
            b.prompt = prompt;
            b.cap = cap.transform;
            return b;
        }

        public static SceneDoor CreateExitDoor(Transform parent, Vector3 worldPos, float yaw, string nextScene, string label)
        {
            // Door sits in a wall opening 1.4 m wide x 2.3 m high. Its front (-z local) faces the room.
            var root = Group("ExitDoor", parent);
            root.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, yaw, 0f));
            var frameMat = Mat("DoorFrame", new Color(0.18f, 0.2f, 0.24f), 0.4f, 0.3f);
            Box("Frame_L", root.transform, new Vector3(-0.66f, 1.15f, 0f), new Vector3(0.08f, 2.3f, 0.24f), frameMat);
            Box("Frame_R", root.transform, new Vector3(0.66f, 1.15f, 0f), new Vector3(0.08f, 2.3f, 0.24f), frameMat);
            Box("Frame_T", root.transform, new Vector3(0f, 2.26f, 0f), new Vector3(1.4f, 0.08f, 0.24f), frameMat);

            var pivot = Group("Leaf_Pivot", root.transform, new Vector3(-0.6f, 0f, 0f));
            var leafMat = Mat("DoorLeaf", new Color(0.32f, 0.42f, 0.52f), 0.5f, 0.2f);
            Box("Leaf", pivot.transform, new Vector3(0.6f, 1.1f, 0f), new Vector3(1.18f, 2.2f, 0.06f), leafMat);
            Box("Handle", pivot.transform, new Vector3(1.05f, 1.0f, -0.05f), new Vector3(0.12f, 0.03f, 0.03f), Mat("Chrome", new Color(0.8f, 0.82f, 0.85f), 0.9f, 1f), false);

            var lockedMat = Glow("DoorLocked", new Color(1f, 0.2f, 0.15f), 2.5f);
            var openMat = Glow("DoorUnlocked", new Color(0.2f, 1f, 0.4f), 2.5f);
            var ind = Box("Indicator", root.transform, new Vector3(0f, 2.45f, -0.13f), new Vector3(0.5f, 0.12f, 0.03f), lockedMat, false);

            var door = pivot.AddComponent<SceneDoor>();
            door.nextScene = nextScene;
            door.destinationLabel = label;
            door.leaf = pivot.transform;
            door.indicator = ind.GetComponent<Renderer>();
            door.lockedMaterial = lockedMat;
            door.unlockedMaterial = openMat;

            WorldText.Create(root.transform, new Vector3(0f, 2.75f, -0.13f), "SORTIE  >  " + label.ToUpperInvariant(), 0.11f, new Color(0.85f, 0.95f, 1f))
                .transform.localRotation = Quaternion.identity;
            return door;
        }

        public static RecycleBin CreateRecycleBin(Transform parent, Vector3 pos, string label = "RECYCLAGE")
        {
            var root = Group("RecycleBin", parent, pos);
            var mat = Mat("BinGreen", new Color(0.15f, 0.45f, 0.25f), 0.3f);
            Box("Bottom", root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.7f, 0.06f, 0.7f), mat);
            Box("Side_N", root.transform, new Vector3(0f, 0.4f, 0.33f), new Vector3(0.7f, 0.8f, 0.04f), mat);
            Box("Side_S", root.transform, new Vector3(0f, 0.4f, -0.33f), new Vector3(0.7f, 0.8f, 0.04f), mat);
            Box("Side_E", root.transform, new Vector3(0.33f, 0.4f, 0f), new Vector3(0.04f, 0.8f, 0.7f), mat);
            Box("Side_W", root.transform, new Vector3(-0.33f, 0.4f, 0f), new Vector3(0.04f, 0.8f, 0.7f), mat);
            var trig = Box("Trigger", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 0.55f, 0.6f), null, true);
            Object.DestroyImmediate(trig.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(trig.GetComponent<MeshFilter>());
            trig.GetComponent<Collider>().isTrigger = true;
            var bin = trig.AddComponent<RecycleBin>();
            var tm = WorldText.Create(root.transform, new Vector3(0f, 1.0f, 0f), label, 0.08f, new Color(0.6f, 1f, 0.7f));
            tm.gameObject.AddComponent<Billboard>();
            return bin;
        }

        public static PartDispenser CreateDispenser(Transform parent, Vector3 localPos, float yaw, PCPart template, string label)
        {
            var root = Group("Dispenser_" + template.type, parent, localPos, yaw);
            var body = Mat("DrawerBody", new Color(0.35f, 0.38f, 0.42f), 0.4f, 0.4f);
            Box("Drawer", root.transform, new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0.22f, 0.4f), body);
            Box("Front", root.transform, new Vector3(0f, 0f, -0.205f), new Vector3(0.46f, 0.18f, 0.01f), Mat("Part_" + template.type, PartSpecs.Tint(template.type), 0.4f), false);
            Box("Handle", root.transform, new Vector3(0f, 0f, -0.22f), new Vector3(0.16f, 0.025f, 0.02f), Mat("Chrome", new Color(0.8f, 0.82f, 0.85f), 0.9f, 1f), false);
            var tm = WorldText.Create(root.transform, new Vector3(0f, 0.2f, -0.2f), label, 0.045f, Color.white);
            tm.transform.localRotation = Quaternion.identity;
            var spawn = Group("Spawn", root.transform, new Vector3(0f, 0.22f, -0.3f));
            var d = root.AddComponent<PartDispenser>();
            d.template = template;
            d.spawnPoint = spawn.transform;
            return d;
        }

        public static ShopTerminal CreateShopTerminal(Transform parent, Vector3 localPos, float yaw)
        {
            var root = Group("ShopTerminal", parent, localPos, yaw);
            var dark = Mat("TerminalBody", new Color(0.12f, 0.13f, 0.16f), 0.5f, 0.3f);
            Box("Stand", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.45f, 1.1f, 0.35f), dark);
            Box("Screen", root.transform, new Vector3(0f, 1.3f, -0.08f), new Vector3(0.5f, 0.38f, 0.04f), Glow("ScreenShop", new Color(1f, 0.75f, 0.2f), 1.4f), false, new Vector3(-15f, 0f, 0f));
            var tm = WorldText.Create(root.transform, new Vector3(0f, 1.62f, -0.12f), "AMÉLIORATIONS", 0.06f, new Color(1f, 0.85f, 0.4f));
            tm.transform.localRotation = Quaternion.identity;
            return root.AddComponent<ShopTerminal>();
        }

        // ================================================================== parts
        public static Dictionary<PartType, PCPart> CreatePartTemplates(Transform parent, bool fragile, params PartType[] types)
        {
            var holder = Group("PartTemplates (inactifs)", parent).transform;
            var dict = new Dictionary<PartType, PCPart>();
            foreach (var t in types) dict[t] = CreatePartTemplate(t, holder, fragile);
            return dict;
        }

        public static PCPart CreatePartTemplate(PartType t, Transform holder, bool fragile)
        {
            Vector3 size = PartSpecs.Size(t);
            var go = new GameObject("Part_" + t);
            go.transform.SetParent(holder, false);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = PartSpecs.Mass(t);
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.angularDamping = 0.5f;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            var part = go.AddComponent<PCPart>();
            part.type = t;
            part.fragile = fragile;
            var g = go.AddComponent<Grabbable>();
            g.holdDistance = size.magnitude > 0.3f ? 0.8f : 0.6f;
            g.displayName = PartSpecs.DisplayName(t);
            var vis = Visual(t.ToString(), go.transform, Vector3.zero, size, h => Props.PartFallback(t, h, size), Fit.Uniform, false, 0f, false,
                "Modèle 3D : " + PartSpecs.DisplayName(t));
            if (t == PartType.Fan && vis.GetComponentInChildren<Rotator>() == null)
            {
                var r = vis.AddComponent<Rotator>();
                r.axis = Vector3.forward;
                r.speed = 600f;
            }
            go.SetActive(false);
            return part;
        }

        // ================================================================== NPC
        /// <summary>
        /// Creates an NPC: NavMeshAgent + NpcAgent. Uses the rigged model of the library slot "NPC_Model" with the
        /// generated Animator Controller if available, otherwise a procedurally-animated primitive body.
        /// </summary>
        public static NpcAgent CreateNpc(Transform parent, string npcName, Vector3 position, float yaw, Color shirt, Color pants, bool nameTag = true, int variant = 0)
        {
            var root = Group("NPC_" + npcName, parent);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var agent = root.AddComponent<NavMeshAgent>();
            agent.speed = 1.8f;
            agent.angularSpeed = 400f;
            agent.acceleration = 10f;
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.stoppingDistance = 0.35f;
            agent.autoBraking = true;

            var col = root.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.3f;
            col.center = new Vector3(0f, 0.9f, 0f);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var npc = root.AddComponent<NpcAgent>();
            npc.npcName = npcName;

            // Variant slot (NPC_Model, NPC_Model_2, NPC_Model_3), falls back to NPC_Model if empty
            string key = NpcTools.ModelSlots[Mathf.Abs(variant) % NpcTools.ModelSlots.Length];
            var entry = PrefabLibrary.Instance.Ensure(key, "Personnage riggé Humanoid (FBX). Voir PC Trainer > PNJ.");
            if (entry.prefab == null) { key = NpcTools.ModelSlots[0]; entry = PrefabLibrary.Instance.Ensure(key); }
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(NpcTools.ControllerPath);
            if (entry.prefab != null)
            {
                var holder = Group(key + "_Visual", root.transform).transform;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, holder);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(entry.rotationOffset);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var c in inst.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
                var anim = inst.GetComponentInChildren<Animator>();
                if (anim == null) anim = inst.AddComponent<Animator>();
                FitCharacter(inst, anim, root.transform.position.y);
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (controller) anim.runtimeAnimatorController = controller;
                else Debug.LogWarning("[PC Trainer] Pas d'Animator Controller PNJ : utilisez PC Trainer > PNJ > Configurer automatiquement les PNJ.");
            }
            else BuildPlaceholderBody(root.transform, npc, shirt, pants);

            if (nameTag)
            {
                var tag = WorldText.Create(root.transform, new Vector3(0f, 2.05f, 0f), npcName, 0.09f, new Color(1f, 0.9f, 0.5f));
                tag.gameObject.AddComponent<Billboard>();
            }
            return npc;
        }

        /// <summary>
        /// Puts a rigged character at a human size (1.8 m) with its feet on the floor.
        /// Mixamo characters are usually already the right size: they are only rescaled if clearly wrong.
        /// </summary>
        static void FitCharacter(GameObject inst, Animator anim, float floorY)
        {
            Transform head = null, lf = null, rf = null;
            if (anim && anim.avatar && anim.avatar.isHuman)
            {
                head = anim.GetBoneTransform(HumanBodyBones.Head);
                lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                rf = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            float height;
            if (head && lf && rf) height = (head.position.y - Mathf.Min(lf.position.y, rf.position.y)) * 1.15f;
            else
            {
                var rs = inst.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                height = b.size.y;
            }
            float scale = height > 1.3f && height < 2.3f ? 1f : 1.8f / Mathf.Max(height, 0.0001f);
            if (scale < 0.005f || scale > 200f) scale = 1f;
            inst.transform.localScale *= scale;
            Debug.Log($"[PC Trainer] PNJ {inst.name} : hauteur mesurée {height:0.00} m, échelle x{scale:0.###}");

            // feet on the floor
            float feetY;
            if (lf && rf) feetY = Mathf.Min(lf.position.y, rf.position.y) - 0.07f * (height * scale / 1.8f);
            else
            {
                var rs = inst.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                feetY = b.min.y;
            }
            inst.transform.position += Vector3.up * (floorY - feetY);
        }

        static void BuildPlaceholderBody(Transform root, NpcAgent npc, Color shirt, Color pants)
        {
            var shirtMat = Mat("Npc_Shirt_" + ColorUtility.ToHtmlStringRGB(shirt), shirt, 0.25f);
            var pantsMat = Mat("Npc_Pants_" + ColorUtility.ToHtmlStringRGB(pants), pants, 0.2f);
            var skin = Mat("Npc_Skin", new Color(0.86f, 0.68f, 0.55f), 0.3f);
            var dark = Mat("Npc_Dark", new Color(0.08f, 0.08f, 0.1f), 0.4f);

            var model = Group("Model (placeholder)", root).transform;
            var body = Prim(PrimitiveType.Capsule, "Body", model, new Vector3(0f, 1.28f, 0f), new Vector3(0.42f, 0.36f, 0.28f), shirtMat, false);
            var head = Sphere("Head", model, new Vector3(0f, 1.72f, 0f), 0.26f, skin);
            Sphere("Eye_L", head.transform, new Vector3(-0.17f, 0.08f, 0.42f), 0.12f, dark);
            Sphere("Eye_R", head.transform, new Vector3(0.17f, 0.08f, 0.42f), 0.12f, dark);
            Box("Hair", head.transform, new Vector3(0f, 0.38f, -0.05f), new Vector3(1.02f, 0.3f, 1.0f), dark, false);

            Transform Limb(string n, Vector3 pivot, float len, float thick, Material m, Material end)
            {
                var p = Group(n, model, pivot).transform;
                Prim(PrimitiveType.Capsule, n + "_Mesh", p, new Vector3(0f, -len / 2f, 0f), new Vector3(thick, len / 2f, thick), m, false);
                if (end) Sphere(n + "_End", p, new Vector3(0f, -len, 0f), thick * 1.1f, end);
                return p;
            }

            var npa = model.gameObject.AddComponent<NpcProceduralAnimator>();
            npa.npc = npc;
            npa.body = body.transform;
            npa.head = head.transform;
            npa.leftArm = Limb("Arm_L", new Vector3(-0.27f, 1.52f, 0f), 0.62f, 0.11f, shirtMat, skin);
            npa.rightArm = Limb("Arm_R", new Vector3(0.27f, 1.52f, 0f), 0.62f, 0.11f, shirtMat, skin);
            npa.leftLeg = Limb("Leg_L", new Vector3(-0.11f, 0.95f, 0f), 0.9f, 0.15f, pantsMat, dark);
            npa.rightLeg = Limb("Leg_R", new Vector3(0.11f, 0.95f, 0f), 0.9f, 0.15f, pantsMat, dark);
        }
    }
}
