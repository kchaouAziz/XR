using System.Collections.Generic;
using PCTrainer.Building;
using PCTrainer;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using static PCTrainer.Building.PCTBuild;

namespace PCTrainer.Atelier.Building
{
    /// <summary>Builds 01_Atelier: assembly workshop (14 x 10 m).</summary>
    public class AtelierBuilder : ISceneBuilder
    {
        public int Index => 1;
        public string SceneName => "01_Atelier";

        [MenuItem("PC Trainer/Scènes/01 Atelier d'assemblage", priority = 11)]
        static void BuildFromMenu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) new AtelierBuilder().Build(); }

        const float W = 14f, D = 10f, H = 3.2f;

        public void Build()
        {
            var scene = NewScene();
            SetupLighting(new Color(0.55f, 0.6f, 0.7f), new Color(0.42f, 0.42f, 0.44f), new Color(0.2f, 0.2f, 0.2f), 0.5f);

            // ================================================================ environment (static)
            var env = Group("Environment", null).transform;
            Room(env, "Atelier", W, D, H,
                Mat("FloorLight", new Color(0.66f, 0.68f, 0.7f), 0.45f), Mat("FloorLight2", new Color(0.58f, 0.6f, 0.63f), 0.45f),
                Mat("WallWhite", new Color(0.86f, 0.87f, 0.84f), 0.15f), Mat("CeilingWhite", new Color(0.92f, 0.92f, 0.92f)),
                Mat("Trim", new Color(0.2f, 0.22f, 0.25f)),
                new Opening('E', 2f, 1.4f, 2.3f));

            var lamp = Glow("LampPanel", new Color(1f, 0.97f, 0.9f), 2.2f);
            foreach (var x in new[] { -4f, 0f, 4f })
                foreach (var z in new[] { -2.5f, 2.5f })
                    PointLight(env, new Vector3(x, H - 0.2f, z), new Color(1f, 0.96f, 0.9f), 1.6f, 7.5f, lamp);

            // Assembly bench with an anti-static mat
            var esd = Mat("ESDMat", new Color(0.15f, 0.3f, 0.45f), 0.25f);
            var bench = Props.Desk(env, new Vector3(0f, 0f, 0f), 0f, 2.0f, 0.9f, 0.9f, "Workbench", esd);
            bench.name = "Bench";
            Props.Chair(env, new Vector3(-0.6f, 0f, -0.8f), 160f);
            Props.Monitor(env, new Vector3(0.75f, 0.9f, 0.25f), 0f, new Color(0.1f, 0.25f, 0.45f));

            // Parts table along the west wall + delivery table
            Props.Desk(env, new Vector3(-5.9f, 0f, -0.3f), 90f, 3.8f, 0.9f, 0.9f, "PartsTable");
            Props.Desk(env, new Vector3(-5.9f, 0f, 3.3f), 90f, 1.4f, 0.9f, 0.9f, "PartsTable");

            // Instructor office (north-east corner)
            Props.Desk(env, new Vector3(4.6f, 0f, 4.0f), 180f, 1.8f, 0.8f, 0.76f, "Desk");
            Props.Monitor(env, new Vector3(4.6f, 0.76f, 4.15f), 0f, new Color(0.2f, 0.6f, 0.4f));
            Props.Chair(env, new Vector3(4.6f, 0f, 3.3f), 180f);
            Props.Cabinet(env, new Vector3(6.5f, 0f, 3.9f), 90f);

            // Decoration
            Props.Shelf(env, new Vector3(-3.2f, 0f, -4.7f), 180f, 2.4f, 2.0f, 0.5f, 4, true);
            Props.Shelf(env, new Vector3(0.0f, 0f, -4.7f), 180f, 2.4f, 2.0f, 0.5f, 4, true);
            Props.Cabinet(env, new Vector3(3.0f, 0f, -4.7f), 180f);
            Props.Plant(env, new Vector3(-6.5f, 0f, -4.5f));
            Props.Plant(env, new Vector3(6.4f, 0f, -4.4f));
            Props.Plant(env, new Vector3(-6.4f, 0f, 4.5f));

            var plate = Mat("SignPlate", new Color(0.1f, 0.13f, 0.18f), 0.4f);
            Sign(env, new Vector3(0f, 2.75f, D / 2f - 0.02f), Vector3.back, "ATELIER D'ASSEMBLAGE", 0.16f, new Color(0.3f, 0.8f, 1f), plate);
            Sign(env, new Vector3(-W / 2f + 0.02f, 2.2f, -0.3f), Vector3.right, "PIÈCES DÉTACHÉES", 0.12f, new Color(1f, 0.85f, 0.4f), plate);
            Sign(env, new Vector3(-W / 2f + 0.02f, 2.0f, 3.3f), Vector3.right, "LIVRAISON", 0.1f, new Color(1f, 0.85f, 0.4f), plate);
            Props.Whiteboard(env, new Vector3(-2.6f, 1.6f, D / 2f - 0.03f), Vector3.back, new[]
            {
                "ORDRE DE MONTAGE",
                "1. Carte mère",
                "2. CPU (triangle doré !)",
                "3. Pâte thermique (une noisette)",
                "4. Ventirad",
                "5. RAM x2   6. GPU   7. Alim",
                "8. Test de chauffe < 75 °C",
            });
            Props.Poster(env, new Vector3(2.6f, 1.6f, D / 2f - 0.03f), Vector3.back, new Color(0.7f, 0.2f, 0.2f), "ESD : touchez le\ntapis antistatique\navant de manipuler");

            // ================================================================ NavMesh (static geometry only)
            BakeNavMesh(SceneName);

            // ================================================================ gameplay
            var game = Group("Gameplay", null).transform;
            var templates = CreatePartTemplates(game, true,
                PartType.Motherboard, PartType.CPU, PartType.Cooler, PartType.RAM, PartType.GPU, PartType.PSU);

            // Open PC case lying on the bench, with its sockets
            Vector3 caseOrigin = new Vector3(0f, 0.9f, 0.05f);
            var caseRoot = Group("PCCase", game, caseOrigin).transform;
            Props.OpenCase(caseRoot, Vector3.zero, new Vector3(0.62f, 0.22f, 0.46f));

            var ghostMat = Glow("SocketGhost", new Color(0.2f, 0.75f, 1f), 2.5f);
            Socket mb = MakeSocket(caseRoot, "Fond du boîtier", PartType.Motherboard, new Vector3(-0.05f, 0.02f, 0f), 0f, false, ghostMat);
            Socket cpu = MakeSocket(caseRoot, "Socket CPU", PartType.CPU, new Vector3(-0.05f, 0.036f, 0.03f), 0f, true, ghostMat);
            Box("OrientationMarker", cpu.transform, new Vector3(0.024f, -0.0045f, -0.024f), new Vector3(0.01f, 0.002f, 0.01f),
                Glow("MarkerGold", new Color(1f, 0.8f, 0.2f), 2f), false);
            Socket cooler = MakeSocket(caseRoot, "Support ventirad", PartType.Cooler, new Vector3(-0.05f, 0.102f, 0.03f), 0f, false, ghostMat);
            Socket ram1 = MakeSocket(caseRoot, "Slot RAM 1", PartType.RAM, new Vector3(0.06f, 0.0475f, 0.03f), 90f, false, ghostMat);
            Socket ram2 = MakeSocket(caseRoot, "Slot RAM 2", PartType.RAM, new Vector3(0.08f, 0.0475f, 0.03f), 90f, false, ghostMat);
            Socket gpu = MakeSocket(caseRoot, "Slot PCIe", PartType.GPU, new Vector3(-0.05f, 0.09f, -0.09f), 0f, false, ghostMat);
            Socket psu = MakeSocket(caseRoot, "Baie alimentation", PartType.PSU, new Vector3(0.21f, 0.055f, -0.1f), 0f, false, ghostMat);

            var paste = cpu.gameObject.AddComponent<ThermalPaste>();
            paste.cpuSocket = cpu;
            paste.pasteMaterial = Mat("ThermalPaste", new Color(0.78f, 0.79f, 0.8f), 0.7f, 0.2f);

            Box("FrontPanel", caseRoot, new Vector3(0.27f, 0.11f, -0.225f), new Vector3(0.06f, 0.22f, 0.012f), Mat("CaseShell", new Color(0.14f, 0.15f, 0.18f), 0.55f, 0.6f));
            var power = CreateButton(caseRoot, new Vector3(0.27f, 0.16f, -0.25f), 0f, "Appuyer sur le bouton d'alimentation", new Color(0.2f, 0.9f, 0.4f));

            var thermals = caseRoot.gameObject.AddComponent<CpuThermals>();
            thermals.screen = WorldText.Create(game, new Vector3(0.75f, 1.18f, 0.228f), "", 0.035f, new Color(0.6f, 1f, 0.8f));
            thermals.screen.transform.rotation = Quaternion.identity;

            // Boxes on the parts table (x = -5.9, top at 0.9 m), from south to north
            var cardboard = Mat("Cardboard", new Color(0.72f, 0.55f, 0.36f), 0.15f);
            var boxes = new[] { PartType.Motherboard, PartType.CPU, PartType.Cooler, PartType.RAM, PartType.RAM, PartType.GPU, PartType.PSU };
            var stations = new List<AtelierDirector.Station>();
            var stationRoot = Group("InstructorStations", game).transform;
            for (int i = 0; i < boxes.Length; i++)
            {
                float z = -1.9f + i * 0.55f;
                MakeBox(game, new Vector3(-5.9f, 0.9f, z), templates[boxes[i]], cardboard);
                if (stations.Exists(s => s.type == boxes[i])) continue;
                var pt = Group("Station_" + boxes[i], stationRoot, new Vector3(-4.7f, 0f, z), -90f);
                stations.Add(new AtelierDirector.Station { type = boxes[i], point = pt.transform });
            }
            var boxTemplate = MakeBox(game, new Vector3(-5.9f, 0.9f, 3.3f), templates[PartType.RAM], cardboard);
            boxTemplate.name = "BoxTemplate (inactif)";
            boxTemplate.gameObject.SetActive(false);
            var delivery = Group("DeliveryPoint", game, new Vector3(-5.9f, 0.9f, 3.3f));

            var benchPoint = Group("BenchPoint", game, new Vector3(1.4f, 0f, -0.6f), -67f);

            CreateRecycleBin(game, new Vector3(1.7f, 0f, 0.9f));
            CreateShopTerminal(game, new Vector3(5.6f, 0f, -4.2f), 180f);

            // Instructor
            var instructor = CreateNpc(game, "Karim", new Vector3(4.6f, 0f, 2.6f), 180f, new Color(0.2f, 0.45f, 0.75f), new Color(0.15f, 0.15f, 0.2f));

            // Exit door (east wall)
            var door = CreateExitDoor(game, new Vector3(W / 2f, 0f, 2f), 90f, "02_Entrepot", "Entrepôt");

            // Player, UI
            CreatePlayer(new Vector3(0f, 0.05f, -2.8f), 0f);
            CreateHud();
            CreatePauseMenu();

            // Director
            var director = Group("AtelierDirector", game).AddComponent<AtelierDirector>();
            director.levelIndex = 1;
            director.exitDoor = door;
            director.instructor = instructor;
            director.benchPoint = benchPoint.transform;
            director.stations = stations;
            director.motherboardSocket = mb;
            director.cpuSocket = cpu;
            director.coolerSocket = cooler;
            director.ramSocket1 = ram1;
            director.ramSocket2 = ram2;
            director.gpuSocket = gpu;
            director.psuSocket = psu;
            director.paste = paste;
            director.thermals = thermals;
            director.powerButton = power;
            director.boxTemplate = boxTemplate;
            director.deliveryPoint = delivery.transform;
            director.partTemplates = new List<PCPart>(templates.Values);

            SaveScene(scene, SceneName);
        }

        static Socket MakeSocket(Transform caseRoot, string label, PartType type, Vector3 localPos, float yaw, bool orientation, Material ghostMat)
        {
            var go = Group("Socket_" + type + "_" + label, caseRoot, localPos, yaw);
            go.tag = "Socket";
            Vector3 size = PartSpecs.Size(type);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size + Vector3.one * 0.06f;
            var s = go.AddComponent<Socket>();
            s.label = label;
            s.accepts = type;
            s.requireOrientation = orientation;
            s.active = false;
            var ghost = Box("Ghost", go.transform, new Vector3(0f, -size.y / 2f + 0.0015f, 0f), new Vector3(size.x + 0.012f, 0.003f, size.z + 0.012f), ghostMat, false);
            s.ghost = ghost.GetComponent<Renderer>();
            return s;
        }

        static PartBox MakeBox(Transform parent, Vector3 tablePos, PCPart template, Material cardboard)
        {
            Vector3 ps = PartSpecs.Size(template.type);
            var size = new Vector3(Mathf.Max(ps.x + 0.06f, 0.14f), Mathf.Max(ps.y + 0.06f, 0.1f), Mathf.Max(ps.z + 0.06f, 0.12f));
            if (template.type == PartType.RAM) size = new Vector3(0.18f, 0.06f, 0.1f);
            if (template.type == PartType.GPU) size = new Vector3(0.32f, 0.1f, 0.18f);

            var root = Group("Carton_" + template.type, parent);
            root.transform.position = tablePos;
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Box("Mesh", root.transform, new Vector3(0f, size.y / 2f, 0f), size, cardboard);
            Box("Tape", root.transform, new Vector3(0f, size.y + 0.001f, 0f), new Vector3(size.x * 0.15f, 0.002f, size.z + 0.002f),
                Mat("Part_" + template.type, PartSpecs.Tint(template.type), 0.4f), false);
            var spawn = Group("Spawn", root.transform, new Vector3(0f, size.y + 0.08f, 0f));
            var label = WorldText.Create(root.transform, new Vector3(0f, size.y + 0.09f, 0f), "", 0.045f, new Color(1f, 0.92f, 0.6f));
            label.gameObject.AddComponent<Billboard>();

            var box = root.AddComponent<PartBox>();
            box.partTemplate = template;
            box.spawnPoint = spawn.transform;
            box.label = label;
            box.RefreshLabel();
            return box;
        }
    }
}
