using UnityEditor;
using UnityEngine;
using static PCTrainer.Building.PCTBuild;

namespace PCTrainer.Building
{
    /// <summary>Builds 00_MainMenu: a small showroom with a rotating PC behind the UXML menu.</summary>
    public class MainMenuBuilder : ISceneBuilder
    {
        public int Index => 0;
        public string SceneName => SceneCatalog.MainMenu;

        [MenuItem("PC Trainer/Scènes/00 Menu principal", priority = 10)]
        static void BuildFromMenu() { if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) new MainMenuBuilder().Build(); }

        public void Build()
        {
            var scene = NewScene();
            SetupLighting(new Color(0.35f, 0.45f, 0.6f), new Color(0.25f, 0.28f, 0.35f), new Color(0.1f, 0.1f, 0.12f), 0.3f);

            var env = Group("Environment", null).transform;
            Room(env, "Showroom", 12f, 10f, 4f,
                Mat("FloorDark", new Color(0.16f, 0.17f, 0.2f), 0.6f), Mat("FloorDark2", new Color(0.13f, 0.14f, 0.17f), 0.6f),
                Mat("WallBlue", new Color(0.16f, 0.2f, 0.28f), 0.2f), Mat("Ceiling", new Color(0.12f, 0.12f, 0.14f)), null);

            var pedestal = Cyl("Pedestal", env, new Vector3(1.6f, 0.4f, 0f), 1.6f, 0.8f, Mat("Pedestal", new Color(0.1f, 0.12f, 0.16f), 0.7f, 0.4f), true);
            Cyl("PedestalGlow", env, new Vector3(1.6f, 0.805f, 0f), 1.5f, 0.01f, Glow("CaseRGB", new Color(0.2f, 0.7f, 1f), 1.8f));

            var spin = Group("RotatingPC", env, new Vector3(1.6f, 0.81f, 0f));
            spin.AddComponent<Rotator>().speed = 20f;
            var pc = Group("PC", spin.transform, Vector3.zero);
            var caseMat = Mat("CaseShell", new Color(0.14f, 0.15f, 0.18f), 0.55f, 0.6f);
            Visual("PCTower", pc.transform, Vector3.zero, new Vector3(0.45f, 0.95f, 0.9f), v =>
            {
                Box("Tower", v, new Vector3(0f, 0.475f, 0f), new Vector3(0.45f, 0.95f, 0.9f), caseMat);
                Box("Glass", v, new Vector3(0.226f, 0.5f, 0f), new Vector3(0.005f, 0.8f, 0.8f), Glow("GlassBlue", new Color(0.1f, 0.4f, 0.8f), 0.6f), false);
                Box("RGB", v, new Vector3(0.23f, 0.08f, 0f), new Vector3(0.004f, 0.02f, 0.85f), Glow("CaseRGB", new Color(0.2f, 0.7f, 1f), 1.8f), false);
                Cyl("Fan1", v, new Vector3(0f, 0.75f, -0.452f), 0.14f, 0.01f, Glow("FanRing", new Color(1f, 0.3f, 0.6f), 1.5f), false, new Vector3(90f, 0f, 0f));
                Cyl("Fan2", v, new Vector3(0f, 0.55f, -0.452f), 0.14f, 0.01f, Glow("FanRing", new Color(1f, 0.3f, 0.6f), 1.5f), false, new Vector3(90f, 0f, 0f));
            }, Fit.Uniform, true, 0f, false, "Tour PC complète (vitrine du menu)");

            PointLight(env, new Vector3(1.6f, 3.2f, -1.5f), new Color(0.6f, 0.8f, 1f), 3f, 8f);
            PointLight(env, new Vector3(3.5f, 1.5f, 1.5f), new Color(1f, 0.4f, 0.7f), 2f, 6f);
            PointLight(env, new Vector3(-2f, 3f, 0f), new Color(1f, 0.95f, 0.9f), 1.2f, 10f);

            var camGo = new GameObject("MenuCamera") { tag = "MainCamera" };
            camGo.transform.SetPositionAndRotation(new Vector3(-0.6f, 1.5f, -3.2f), Quaternion.Euler(8f, 22f, 0f));
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            camGo.AddComponent<AudioListener>();

            var doc = CreateUIDocument("MainMenu", "MainMenu.uxml", 0);
            doc.gameObject.AddComponent<MainMenuController>();

            SaveScene(scene, SceneName);
        }
    }
}
