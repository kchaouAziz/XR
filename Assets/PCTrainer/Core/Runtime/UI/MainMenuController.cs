using UnityEngine;
using UnityEngine.UIElements;

namespace PCTrainer
{
    /// <summary>Main menu (MainMenu.uxml): continue, new game, workshop cards, settings. [UI]</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        VisualElement panelLevels, panelSettings, grid;
        Label credits;
        bool bound;

        GameManager GM => GameManager.Instance;

        void Start()
        {
            UIState.Reset();
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            Bind();
        }

        void Update()
        {
            if (!bound) Bind();
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        void Bind()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null || root.Q("menu-root") == null) return;
            bound = true;

            panelLevels = root.Q("panel-levels");
            panelSettings = root.Q("panel-settings");
            grid = root.Q("card-grid");
            credits = root.Q<Label>("credits");

            root.Q<Button>("btn-continue").clicked += Continue;
            root.Q<Button>("btn-new").clicked += () => { GM.ResetProgress(); LoadFirstInstalled(); };
            root.Q<Button>("btn-levels").clicked += () => Show(panelLevels);
            root.Q<Button>("btn-settings").clicked += () => Show(panelSettings);
            root.Q<Button>("btn-quit").clicked += Quit;

            var sens = root.Q<Slider>("slider-sensitivity");
            sens.SetValueWithoutNotify(GM.Data.sensitivity);
            sens.RegisterValueChangedCallback(e => { GM.Data.sensitivity = e.newValue; GM.Save(); });

            var vol = root.Q<Slider>("slider-volume");
            vol.SetValueWithoutNotify(GM.Data.volume);
            vol.RegisterValueChangedCallback(e => { GM.Data.volume = e.newValue; GM.ApplySettings(); GM.Save(); Sfx.Click(); });

            var fs = root.Q<Toggle>("toggle-fullscreen");
            fs.SetValueWithoutNotify(GM.Data.fullscreen);
            fs.RegisterValueChangedCallback(e => { GM.Data.fullscreen = e.newValue; GM.ApplySettings(); GM.Save(); });

            root.Q<Button>("btn-unlock").clicked += () => { GM.UnlockAll(); BuildCards(); Sfx.Good(); };
            root.Q<Button>("btn-reset").clicked += () => { GM.ResetProgress(); BuildCards(); Sfx.Bad(); };

            BuildCards();
            Show(panelLevels);
        }

        void Show(VisualElement panel)
        {
            panelLevels.style.display = panel == panelLevels ? DisplayStyle.Flex : DisplayStyle.None;
            panelSettings.style.display = panel == panelSettings ? DisplayStyle.Flex : DisplayStyle.None;
            Sfx.Click();
        }

        void BuildCards()
        {
            grid.Clear();
            var d = GM.Data;
            credits.text = $"Crédits : {d.credits}   •   Améliorations : {d.upgrades.Count}";
            foreach (var lvl in SceneCatalog.Levels)
            {
                bool installed = Application.CanStreamedLevelBeLoaded(lvl.scene);
                bool unlocked = IsUnlocked(lvl.index);
                int best = d.bestScores[lvl.index];

                var card = new Button();
                card.AddToClassList("card");
                if (!unlocked || !installed) card.AddToClassList("locked");
                var t = new Label($"{lvl.index}. {lvl.title}");
                t.AddToClassList("card-title");
                var desc = new Label(lvl.description);
                desc.AddToClassList("card-desc");
                var status = new Label(!installed ? "Non installé" : !unlocked ? "Verrouillé" : best > 0 ? $"Meilleur score : {best}" : "Disponible");
                status.AddToClassList("card-status");
                card.Add(t);
                card.Add(desc);
                card.Add(status);
                card.SetEnabled(installed && unlocked);
                int index = lvl.index;
                card.clicked += () => LoadLevel(index);
                grid.Add(card);
            }
        }

        static bool Installed(int index) => Application.CanStreamedLevelBeLoaded(SceneCatalog.Get(index).scene);

        /// <summary>
        /// A workshop is playable if it is unlocked, or if the workshops that should unlock it
        /// are not installed in this project (e.g. only scene 4 was imported).
        /// </summary>
        bool IsUnlocked(int index)
        {
            for (int i = Mathf.Max(1, GM.Data.highestUnlocked); i < index; i++)
                if (Installed(i)) return false;
            return true;
        }

        void Continue()
        {
            int target = -1;
            foreach (var lvl in SceneCatalog.Levels)
                if (Installed(lvl.index) && IsUnlocked(lvl.index)) target = lvl.index;
            if (target < 0) { NoScene(); return; }
            LoadLevel(target);
        }

        void LoadFirstInstalled()
        {
            foreach (var lvl in SceneCatalog.Levels)
                if (Installed(lvl.index)) { LoadLevel(lvl.index); return; }
            NoScene();
        }

        static void NoScene()
        {
            Sfx.Bad();
            Debug.LogWarning("[PC Trainer] Aucun atelier installé : importez un package de scène puis PC Trainer > Construire toutes les scènes.");
        }

        void LoadLevel(int index) => SceneLoader.Load(SceneCatalog.Get(index).scene);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
