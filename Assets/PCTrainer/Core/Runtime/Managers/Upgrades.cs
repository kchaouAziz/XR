using UnityEngine;

namespace PCTrainer
{
    public class UpgradeDef
    {
        public string id;
        public string name;
        public string description;
        public int cost;
    }

    /// <summary>Upgrades bought with credits; each one changes a mechanic in one workshop.</summary>
    public static class UpgradeCatalog
    {
        public const string PasteGuide = "paste_guide";
        public const string BeltSpeed = "belt_speed";
        public const string ScannerPro = "scanner_pro";
        public const string RobotTurbo = "robot_turbo";
        public const string Coffee = "coffee";
        public const string CoolingPlus = "cooling_plus";

        public static readonly UpgradeDef[] All =
        {
            new UpgradeDef { id = PasteGuide, name = "Guide pâte thermique", cost = 20, description = "Atelier : affiche la zone idéale sur la jauge de pâte." },
            new UpgradeDef { id = BeltSpeed, name = "Tapis rapide", cost = 40, description = "Entrepôt : le tapis roulant va 50 % plus vite." },
            new UpgradeDef { id = ScannerPro, name = "Scanner longue portée", cost = 30, description = "Entrepôt : portée du scanner doublée." },
            new UpgradeDef { id = RobotTurbo, name = "Robot nettoyeur turbo", cost = 50, description = "Labo : le robot nettoyeur va presque 2x plus vite." },
            new UpgradeDef { id = Coffee, name = "Machine à café", cost = 40, description = "Labo : les clients patientent 40 % plus longtemps." },
            new UpgradeDef { id = CoolingPlus, name = "Climatisation renforcée", cost = 60, description = "Data center : les serveurs chauffent 40 % moins vite." },
        };

        public static bool Has(string id) => GameManager.Instance.HasUpgrade(id);
    }
}
