using UnityEngine;

namespace PCTrainer
{
    /// <summary>The list of scenes of the campus, in order.</summary>
    public static class SceneCatalog
    {
        public const string MainMenu = "00_MainMenu";

        public readonly struct Level
        {
            public readonly int index;
            public readonly string scene;
            public readonly string title;
            public readonly string description;

            public Level(int index, string scene, string title, string description)
            {
                this.index = index;
                this.scene = scene;
                this.title = title;
                this.description = description;
            }
        }

        public static readonly Level[] Levels =
        {
            new Level(1, "01_Atelier", "Atelier d'assemblage",
                "Assemblez un PC complet : carte mère, CPU, pâte thermique, ventirad, RAM, GPU et alimentation."),
            new Level(2, "02_Entrepot", "Entrepôt",
                "Préparez les commandes : scannez les colis du tapis roulant et expédiez les bons composants."),
            new Level(3, "03_LaboReparation", "Labo de réparation",
                "Diagnostiquez les PC des clients et réparez-les avant qu'ils perdent patience."),
            new Level(4, "04_DataCenter", "Data center",
                "Gardez les serveurs en ligne : disques, ventilateurs, câbles et climatisation."),
        };

        public static Level Get(int index) => Levels[Mathf.Clamp(index - 1, 0, Levels.Length - 1)];

        /// <summary>Scene to load after finishing the given level (the last one goes back to the menu).</summary>
        public static string NextSceneAfter(int index) => index < Levels.Length ? Levels[index].scene : MainMenu;
    }
}
