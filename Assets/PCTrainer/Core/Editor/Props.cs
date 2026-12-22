using UnityEngine;
using static PCTrainer.Building.PCTBuild;

namespace PCTrainer.Building
{
    /// <summary>
    /// Furniture and part shapes. Each prop goes through PCTBuild.Visual(): if you assign a model in the
    /// Prefab Library under the same key, your model is used instead of the primitive shapes.
    /// </summary>
    public static class Props
    {
        static Material Wood => Mat("Wood", new Color(0.55f, 0.38f, 0.24f), 0.35f);
        static Material Metal => Mat("MetalGrey", new Color(0.45f, 0.48f, 0.52f), 0.55f, 0.6f);
        static Material DarkMetal => Mat("MetalDark", new Color(0.18f, 0.19f, 0.22f), 0.5f, 0.5f);
        static Material Black => Mat("PlasticBlack", new Color(0.07f, 0.07f, 0.08f), 0.5f);
        static Material White => Mat("PlasticWhite", new Color(0.9f, 0.9f, 0.88f), 0.4f);
        static Material Gold => Mat("Gold", new Color(0.95f, 0.75f, 0.25f), 0.8f, 1f);
        static Material Cardboard => Mat("Cardboard", new Color(0.72f, 0.55f, 0.36f), 0.15f);

        // ------------------------------------------------------------------ furniture (origin on the floor)
        public static GameObject Desk(Transform parent, Vector3 pos, float yaw, float w, float d, float h = 0.9f, string key = "Desk", Material top = null)
        {
            return Visual(key, parent, pos, new Vector3(w, h, d), v =>
            {
                Box("Top", v, new Vector3(0f, h - 0.025f, 0f), new Vector3(w, 0.05f, d), top ? top : Wood);
                float lx = w / 2f - 0.06f, lz = d / 2f - 0.06f;
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        Box("Leg", v, new Vector3(sx * lx, (h - 0.05f) / 2f, sz * lz), new Vector3(0.05f, h - 0.05f, 0.05f), DarkMetal);
                Box("Shelf", v, new Vector3(0f, 0.15f, 0f), new Vector3(w - 0.1f, 0.03f, d - 0.1f), DarkMetal, false);
            }, Fit.Stretch, true, yaw, true, "Table / établi (dessus à la hauteur indiquée)");
        }

        public static GameObject Shelf(Transform parent, Vector3 pos, float yaw, float w, float h, float d, int levels, bool fillWithBoxes, string key = "Shelf")
        {
            return Visual(key, parent, pos, new Vector3(w, h, d), v =>
            {
                Box("Side_L", v, new Vector3(-w / 2f + 0.03f, h / 2f, 0f), new Vector3(0.06f, h, d), Metal);
                Box("Side_R", v, new Vector3(w / 2f - 0.03f, h / 2f, 0f), new Vector3(0.06f, h, d), Metal);
                Box("Back", v, new Vector3(0f, h / 2f, d / 2f - 0.01f), new Vector3(w, h, 0.02f), DarkMetal);
                for (int i = 0; i < levels; i++)
                {
                    float y = 0.1f + i * (h - 0.15f) / Mathf.Max(1, levels - 1);
                    Box("Level_" + i, v, new Vector3(0f, y, 0f), new Vector3(w - 0.08f, 0.04f, d), Mat("ShelfOrange", new Color(0.9f, 0.45f, 0.1f), 0.3f));
                    if (!fillWithBoxes || i == levels - 1) continue;
                    var rnd = new System.Random(i * 31 + (int)(pos.x * 7) + (int)(pos.z * 13));
                    float x = -w / 2f + 0.15f;
                    while (x < w / 2f - 0.3f)
                    {
                        float bw = 0.25f + (float)rnd.NextDouble() * 0.3f;
                        float bh = 0.2f + (float)rnd.NextDouble() * 0.3f;
                        if (x + bw > w / 2f - 0.1f) break;
                        Box("Box", v, new Vector3(x + bw / 2f, y + 0.02f + bh / 2f, 0f), new Vector3(bw, bh, d * 0.8f), Cardboard, false);
                        x += bw + 0.05f + (float)rnd.NextDouble() * 0.1f;
                    }
                }
            }, Fit.Stretch, true, yaw, true, "Étagère");
        }

        public static GameObject Chair(Transform parent, Vector3 pos, float yaw)
        {
            return Visual("Chair", parent, pos, new Vector3(0.5f, 0.95f, 0.5f), v =>
            {
                Box("Seat", v, new Vector3(0f, 0.47f, 0f), new Vector3(0.46f, 0.06f, 0.46f), Mat("ChairFabric", new Color(0.15f, 0.25f, 0.4f), 0.2f));
                Box("Back", v, new Vector3(0f, 0.75f, 0.21f), new Vector3(0.46f, 0.5f, 0.05f), Mat("ChairFabric", new Color(0.15f, 0.25f, 0.4f), 0.2f));
                Cyl("Post", v, new Vector3(0f, 0.23f, 0f), 0.05f, 0.44f, DarkMetal);
                Box("Foot", v, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.04f, 0.5f), DarkMetal);
            }, Fit.Uniform, true, yaw, true, "Chaise");
        }

        public static GameObject Plant(Transform parent, Vector3 pos)
        {
            return Visual("Plant", parent, pos, new Vector3(0.5f, 1.2f, 0.5f), v =>
            {
                Cyl("Pot", v, new Vector3(0f, 0.2f, 0f), 0.4f, 0.4f, Mat("Pot", new Color(0.8f, 0.4f, 0.25f), 0.2f), true);
                var leaf = Mat("Leaves", new Color(0.2f, 0.55f, 0.25f), 0.2f);
                Sphere("Leaves_1", v, new Vector3(0f, 0.7f, 0f), 0.55f, leaf);
                Sphere("Leaves_2", v, new Vector3(0.12f, 0.95f, 0.05f), 0.4f, leaf);
                Sphere("Leaves_3", v, new Vector3(-0.1f, 0.9f, -0.08f), 0.35f, leaf);
            }, Fit.Uniform, true, 0f, true, "Plante");
        }

        public static GameObject Monitor(Transform parent, Vector3 pos, float yaw, Color screen)
        {
            return Visual("Monitor", parent, pos, new Vector3(0.6f, 0.45f, 0.2f), v =>
            {
                Box("Foot", v, new Vector3(0f, 0.01f, 0.02f), new Vector3(0.22f, 0.02f, 0.16f), Black);
                Box("Neck", v, new Vector3(0f, 0.12f, 0.05f), new Vector3(0.04f, 0.22f, 0.03f), Black);
                Box("Frame", v, new Vector3(0f, 0.28f, 0f), new Vector3(0.6f, 0.36f, 0.03f), Black);
                Box("Screen", v, new Vector3(0f, 0.28f, -0.016f), new Vector3(0.56f, 0.32f, 0.005f), Glow("Screen_" + ColorUtility.ToHtmlStringRGB(screen), screen, 1.2f), false);
            }, Fit.Uniform, true, yaw, true, "Écran d'ordinateur");
        }

        public static GameObject Cabinet(Transform parent, Vector3 pos, float yaw, float w = 0.8f, float h = 1.9f, float d = 0.5f)
        {
            return Visual("Cabinet", parent, pos, new Vector3(w, h, d), v =>
            {
                Box("Body", v, new Vector3(0f, h / 2f, 0f), new Vector3(w, h, d), Metal);
                Box("Door_L", v, new Vector3(-w / 4f, h / 2f, -d / 2f - 0.005f), new Vector3(w / 2f - 0.02f, h - 0.06f, 0.01f), Mat("CabinetDoor", new Color(0.55f, 0.6f, 0.66f), 0.5f, 0.4f), false);
                Box("Door_R", v, new Vector3(w / 4f, h / 2f, -d / 2f - 0.005f), new Vector3(w / 2f - 0.02f, h - 0.06f, 0.01f), Mat("CabinetDoor", new Color(0.55f, 0.6f, 0.66f), 0.5f, 0.4f), false);
            }, Fit.Stretch, true, yaw, true, "Armoire métallique");
        }

        public static GameObject Whiteboard(Transform parent, Vector3 worldPos, Vector3 normal, string[] lines)
        {
            var root = Group("Whiteboard", parent);
            root.transform.position = worldPos;
            root.transform.rotation = Quaternion.LookRotation(-normal);
            Box("Frame", root.transform, new Vector3(0f, 0f, 0.02f), new Vector3(2.2f, 1.2f, 0.04f), Metal, false);
            Box("Board", root.transform, new Vector3(0f, 0f, -0.001f), new Vector3(2.1f, 1.1f, 0.01f), White, false);
            for (int i = 0; i < lines.Length; i++)
                WorldText.Create(root.transform, new Vector3(-0.98f, 0.42f - i * 0.13f, -0.01f), lines[i], 0.055f, new Color(0.1f, 0.2f, 0.5f), TextAnchor.MiddleLeft);
            return root;
        }

        public static GameObject Poster(Transform parent, Vector3 worldPos, Vector3 normal, Color color, string text)
        {
            var root = Group("Poster", parent);
            root.transform.position = worldPos;
            root.transform.rotation = Quaternion.LookRotation(-normal);
            Box("Paper", root.transform, Vector3.zero, new Vector3(0.7f, 1.0f, 0.01f), Mat("Poster_" + ColorUtility.ToHtmlStringRGB(color), color, 0.2f), false);
            WorldText.Create(root.transform, new Vector3(0f, 0f, -0.01f), text, 0.06f, Color.white);
            return root;
        }

        public static GameObject Pallet(Transform parent, Vector3 pos, float yaw, bool loaded)
        {
            return Visual("Pallet", parent, pos, new Vector3(1.2f, loaded ? 1.1f : 0.15f, 1.0f), v =>
            {
                for (int i = 0; i < 3; i++) Box("Beam", v, new Vector3(-0.5f + i * 0.5f, 0.05f, 0f), new Vector3(0.1f, 0.1f, 1.0f), Wood);
                Box("Deck", v, new Vector3(0f, 0.125f, 0f), new Vector3(1.2f, 0.05f, 1.0f), Wood);
                if (!loaded) return;
                for (int x = 0; x < 2; x++)
                    for (int z = 0; z < 2; z++)
                        for (int y = 0; y < 2; y++)
                            Box("Carton", v, new Vector3(-0.28f + x * 0.56f, 0.38f + y * 0.46f, -0.24f + z * 0.48f), new Vector3(0.52f, 0.44f, 0.44f), Cardboard);
            }, Fit.Stretch, true, yaw, true, "Palette (avec cartons)");
        }

        // ------------------------------------------------------------------ PC case (open, lying on the bench)
        public static GameObject OpenCase(Transform parent, Vector3 localPos, Vector3 size)
        {
            return Visual("PCCase", parent, localPos, size, v =>
            {
                var shell = Mat("CaseShell", new Color(0.14f, 0.15f, 0.18f), 0.55f, 0.6f);
                var accent = Glow("CaseRGB", new Color(0.2f, 0.7f, 1f), 1.8f);
                Box("Floor", v, new Vector3(0f, 0.005f, 0f), new Vector3(size.x, 0.01f, size.z), shell);
                Box("Wall_Back", v, new Vector3(0f, size.y / 2f, size.z / 2f - 0.005f), new Vector3(size.x, size.y, 0.01f), shell);
                Box("Wall_L", v, new Vector3(-size.x / 2f + 0.005f, size.y / 2f, 0f), new Vector3(0.01f, size.y, size.z), shell);
                Box("Wall_R", v, new Vector3(size.x / 2f - 0.005f, size.y / 2f, 0f), new Vector3(0.01f, size.y, size.z), shell);
                Box("Lip_Front", v, new Vector3(0f, 0.02f, -size.z / 2f + 0.005f), new Vector3(size.x, 0.04f, 0.01f), shell);
                Box("RGB_Strip", v, new Vector3(0f, size.y - 0.01f, size.z / 2f - 0.012f), new Vector3(size.x - 0.04f, 0.01f, 0.004f), accent, false);
            }, Fit.Stretch, true, 0f, false, "Boîtier PC ouvert (posé à plat)");
        }

        // ------------------------------------------------------------------ parts (origin at the centre)
        public static void PartFallback(PartType t, Transform v, Vector3 s)
        {
            var tint = Mat("Part_" + t, PartSpecs.Tint(t), 0.45f, t == PartType.CPU || t == PartType.Cooler ? 0.7f : 0.1f);
            switch (t)
            {
                case PartType.Motherboard:
                    Box("PCB", v, Vector3.zero, s, tint);
                    Box("CPU_Socket", v, new Vector3(0f, 0.012f, 0.03f), new Vector3(0.07f, 0.004f, 0.07f), Mat("SocketGrey", new Color(0.75f, 0.75f, 0.72f), 0.5f));
                    Box("RAM_Slot_1", v, new Vector3(0.11f, 0.014f, 0.03f), new Vector3(0.012f, 0.008f, 0.15f), Black);
                    Box("RAM_Slot_2", v, new Vector3(0.13f, 0.014f, 0.03f), new Vector3(0.012f, 0.008f, 0.15f), Black);
                    Box("PCIe_Slot", v, new Vector3(0f, 0.014f, -0.09f), new Vector3(0.2f, 0.008f, 0.012f), Black);
                    Box("Chipset", v, new Vector3(0.06f, 0.016f, -0.04f), new Vector3(0.04f, 0.012f, 0.04f), DarkMetal);
                    Box("IO_Shield", v, new Vector3(-0.13f, 0.02f, 0.06f), new Vector3(0.03f, 0.03f, 0.14f), Metal);
                    Box("Power_24pin", v, new Vector3(0.14f, 0.016f, -0.05f), new Vector3(0.012f, 0.012f, 0.05f), White);
                    break;
                case PartType.CPU:
                    Box("Substrate", v, new Vector3(0f, -s.y * 0.25f, 0f), new Vector3(s.x, s.y * 0.5f, s.z), Mat("CPU_Green", new Color(0.1f, 0.4f, 0.2f), 0.3f));
                    Box("IHS", v, new Vector3(0f, s.y * 0.25f, 0f), new Vector3(s.x * 0.85f, s.y * 0.5f, s.z * 0.85f), tint);
                    Box("Marker", v, new Vector3(s.x * 0.4f, s.y * 0.5f + 0.001f, -s.z * 0.4f), new Vector3(0.01f, 0.002f, 0.01f), Gold, false);
                    break;
                case PartType.Cooler:
                    Box("Base", v, new Vector3(0f, -s.y / 2f + 0.008f, 0f), new Vector3(s.x * 0.55f, 0.016f, s.z * 0.55f), Mat("Copper", new Color(0.8f, 0.45f, 0.25f), 0.8f, 1f));
                    for (int i = 0; i < 10; i++)
                        Box("Fin", v, new Vector3(-s.x * 0.42f + i * s.x * 0.093f, 0.008f, 0f), new Vector3(0.004f, s.y * 0.78f, s.z * 0.85f), tint);
                    var rotor = Group("FanRotor", v, new Vector3(0f, 0.008f, -s.z * 0.47f));
                    rotor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Cyl("Hub", rotor.transform, Vector3.zero, 0.03f, 0.012f, Black);
                    for (int i = 0; i < 5; i++)
                        Box("Blade", rotor.transform, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0f, 0.028f), new Vector3(0.018f, 0.004f, 0.04f), Black, false, new Vector3(15f, i * 72f, 0f));
                    var r = rotor.AddComponent<Rotator>();
                    r.axis = Vector3.up;
                    r.speed = 0f;
                    break;
                case PartType.RAM:
                    Box("PCB", v, Vector3.zero, s, tint);
                    for (int i = 0; i < 4; i++)
                    {
                        Box("Chip_F", v, new Vector3(-0.045f + i * 0.03f, 0.002f, -s.z / 2f - 0.001f), new Vector3(0.022f, 0.018f, 0.003f), Black, false);
                        Box("Chip_B", v, new Vector3(-0.045f + i * 0.03f, 0.002f, s.z / 2f + 0.001f), new Vector3(0.022f, 0.018f, 0.003f), Black, false);
                    }
                    Box("Contacts", v, new Vector3(0f, -s.y / 2f + 0.003f, 0f), new Vector3(s.x * 0.9f, 0.006f, s.z * 1.05f), Gold, false);
                    break;
                case PartType.GPU:
                    Box("Shroud", v, new Vector3(0f, 0f, 0.006f), new Vector3(s.x, s.y * 0.9f, s.z * 0.65f), Mat("GPU_Shroud", new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.3f));
                    Box("PCB", v, new Vector3(0f, 0f, -s.z * 0.38f), new Vector3(s.x, s.y, s.z * 0.15f), Mat("CPU_Green", new Color(0.1f, 0.4f, 0.2f), 0.3f));
                    foreach (var fx in new[] { -0.22f, 0.22f })
                        Cyl("Fan", v, new Vector3(fx * s.x, 0f, s.z * 0.34f), s.y * 0.7f, 0.006f, Black, false, new Vector3(90f, 0f, 0f));
                    Box("Bracket", v, new Vector3(-s.x / 2f, 0f, 0f), new Vector3(0.004f, s.y * 1.05f, s.z), Metal, false);
                    Box("Accent", v, new Vector3(0f, s.y * 0.4f, s.z * 0.34f), new Vector3(s.x * 0.9f, 0.008f, 0.003f), tint, false);
                    Box("Contacts", v, new Vector3(0.02f, -s.y / 2f - 0.004f, -s.z * 0.38f), new Vector3(s.x * 0.45f, 0.008f, s.z * 0.15f), Gold, false);
                    break;
                case PartType.PSU:
                    Box("Body", v, Vector3.zero, s, Black);
                    Cyl("Grill", v, new Vector3(0f, s.y / 2f + 0.001f, 0f), s.x * 0.7f, 0.004f, DarkMetal);
                    Box("Sticker", v, new Vector3(0f, 0f, -s.z / 2f - 0.001f), new Vector3(0.07f, 0.04f, 0.002f), tint, false);
                    break;
                case PartType.Drive:
                    Box("Body", v, Vector3.zero, s, Metal);
                    Box("Label", v, new Vector3(0f, s.y / 2f + 0.001f, 0.01f), new Vector3(s.x * 0.75f, 0.002f, s.z * 0.55f), tint, false);
                    Box("Connector", v, new Vector3(0f, 0f, s.z / 2f + 0.003f), new Vector3(s.x * 0.5f, 0.012f, 0.006f), Black, false);
                    break;
                case PartType.Fan:
                    float hw = s.x / 2f;
                    Box("Frame_T", v, new Vector3(0f, hw - 0.006f, 0f), new Vector3(s.x, 0.012f, s.z), Black);
                    Box("Frame_B", v, new Vector3(0f, -hw + 0.006f, 0f), new Vector3(s.x, 0.012f, s.z), Black);
                    Box("Frame_L", v, new Vector3(-hw + 0.006f, 0f, 0f), new Vector3(0.012f, s.y, s.z), Black);
                    Box("Frame_R", v, new Vector3(hw - 0.006f, 0f, 0f), new Vector3(0.012f, s.y, s.z), Black);
                    var fr = Group("FanRotor", v);
                    Cyl("Hub", fr.transform, Vector3.zero, 0.04f, 0.02f, tint, false, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 5; i++)
                    {
                        var blade = Box("Blade", fr.transform, Vector3.zero, new Vector3(0.022f, 0.045f, 0.004f), tint, false);
                        blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 72f) * Quaternion.Euler(0f, 20f, 0f);
                        blade.transform.localPosition = blade.transform.localRotation * new Vector3(0f, 0.032f, 0f);
                    }
                    var fanRot = fr.AddComponent<Rotator>();
                    fanRot.axis = Vector3.forward;
                    fanRot.speed = 600f;
                    break;
            }
        }
    }
}
