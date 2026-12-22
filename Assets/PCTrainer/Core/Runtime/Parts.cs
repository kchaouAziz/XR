using UnityEngine;

namespace PCTrainer
{
    /// <summary>All the PC components used across the 4 workshops.</summary>
    public enum PartType { Motherboard, CPU, Cooler, RAM, GPU, PSU, Drive, Fan }

    /// <summary>Static data for each component type (name, size, colour, voltage).</summary>
    public static class PartSpecs
    {
        public static string DisplayName(PartType t) => t switch
        {
            PartType.Motherboard => "Carte mère",
            PartType.CPU => "Processeur (CPU)",
            PartType.Cooler => "Ventirad CPU",
            PartType.RAM => "Barrette de RAM",
            PartType.GPU => "Carte graphique",
            PartType.PSU => "Alimentation",
            PartType.Drive => "Disque dur",
            PartType.Fan => "Ventilateur",
            _ => t.ToString()
        };

        public static string ShortName(PartType t) => t switch
        {
            PartType.Motherboard => "Carte mère",
            PartType.CPU => "CPU",
            PartType.Cooler => "Ventirad",
            PartType.RAM => "RAM",
            PartType.GPU => "GPU",
            PartType.PSU => "Alim",
            PartType.Drive => "Disque",
            PartType.Fan => "Ventilateur",
            _ => t.ToString()
        };

        /// <summary>Bounding size in metres (x = length, y = height, z = depth).</summary>
        public static Vector3 Size(PartType t) => t switch
        {
            PartType.Motherboard => new Vector3(0.30f, 0.02f, 0.30f),
            PartType.CPU => new Vector3(0.06f, 0.012f, 0.06f),
            PartType.Cooler => new Vector3(0.12f, 0.12f, 0.12f),
            PartType.RAM => new Vector3(0.14f, 0.035f, 0.01f),
            PartType.GPU => new Vector3(0.26f, 0.12f, 0.045f),
            PartType.PSU => new Vector3(0.15f, 0.09f, 0.15f),
            PartType.Drive => new Vector3(0.10f, 0.025f, 0.15f),
            PartType.Fan => new Vector3(0.12f, 0.12f, 0.025f),
            _ => Vector3.one * 0.1f
        };

        public static Color Tint(PartType t) => t switch
        {
            PartType.Motherboard => new Color(0.10f, 0.45f, 0.22f),
            PartType.CPU => new Color(0.78f, 0.78f, 0.80f),
            PartType.Cooler => new Color(0.55f, 0.58f, 0.62f),
            PartType.RAM => new Color(0.15f, 0.35f, 0.85f),
            PartType.GPU => new Color(0.85f, 0.25f, 0.20f),
            PartType.PSU => new Color(0.95f, 0.75f, 0.15f),
            PartType.Drive => new Color(0.55f, 0.35f, 0.85f),
            PartType.Fan => new Color(0.20f, 0.75f, 0.80f),
            _ => Color.white
        };

        /// <summary>Nominal voltage shown by the multimeter.</summary>
        public static float Voltage(PartType t) => t switch
        {
            PartType.RAM => 1.2f,
            PartType.PSU => 12.1f,
            PartType.Drive => 5.0f,
            PartType.Fan => 12.0f,
            PartType.GPU => 12.0f,
            _ => 3.3f
        };

        public static float Mass(PartType t) => t switch
        {
            PartType.Motherboard => 0.5f,
            PartType.CPU => 0.15f,
            PartType.Cooler => 0.6f,
            PartType.RAM => 0.1f,
            PartType.GPU => 1.0f,
            PartType.PSU => 1.8f,
            PartType.Drive => 0.5f,
            PartType.Fan => 0.2f,
            _ => 0.5f
        };
    }
}
