using UnityEngine;

namespace PCTrainer
{
    /// <summary>Base class of the 4 scene "directors" (game logic of a workshop).</summary>
    public abstract class LevelDirector : MonoBehaviour
    {
        [Tooltip("1 = Atelier, 2 = Entrepôt, 3 = Labo, 4 = Data center")]
        public int levelIndex = 1;
        public SceneDoor exitDoor;

        protected int score = 100;
        public int Score => score;
        public bool Completed { get; private set; }

        protected HudController Hud => HudController.Instance;
        protected GameManager GM => GameManager.Instance;

        protected virtual void Start()
        {
            if (Hud) Hud.SetTitle(SceneCatalog.Get(levelIndex).title);
            RefreshCredits();
        }

        protected void RefreshCredits() => Hud?.SetStat("credits", $"Crédits : {GM.Data.credits}");

        protected void AddScore(int delta)
        {
            score = Mathf.Max(0, score + delta);
            Hud?.SetStat("score", $"Score : {score}");
        }

        protected void CompleteLevel(int credits)
        {
            if (Completed) return;
            Completed = true;
            GM.CompleteLevel(levelIndex, score, credits);
            if (exitDoor) exitDoor.Unlock();
            Hud?.Toast($"Objectif terminé ! Score {score}  •  +{credits} crédits", ToastKind.Success, 5f);
            Hud?.SetObjective("Objectif terminé ! Rejoignez la porte de sortie (verte).");
            RefreshCredits();
            Sfx.Good();
        }
    }
}
