using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PCTrainer
{
    [Serializable]
    public class SaveData
    {
        public int highestUnlocked = 1;
        public int credits;
        public List<string> upgrades = new List<string>();
        public int[] bestScores = new int[5];
        public float sensitivity = 1f;
        public float volume = 0.8f;
        public bool fullscreen = true;
    }

    /// <summary>
    /// Persistent singleton (DontDestroyOnLoad): progress, credits, upgrades, settings and sound.
    /// Saved as JSON in Application.persistentDataPath.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        static GameManager instance;

        public static GameManager Instance
        {
            get
            {
                if (instance == null) new GameObject("[GameManager]").AddComponent<GameManager>();
                return instance;
            }
        }

        public SaveData Data { get; private set; }
        public event Action Changed;

        AudioSource sfx;
        static string SavePath => Path.Combine(Application.persistentDataPath, "pctrainer_save.json");

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            Load();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }

        void OnSceneLoaded(Scene s, LoadSceneMode m) => UIState.Reset();

        public void Load()
        {
            try
            {
                Data = File.Exists(SavePath) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)) : new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PC Trainer] Sauvegarde illisible, nouvelle partie. " + e.Message);
                Data = new SaveData();
            }
            if (Data == null) Data = new SaveData();
            if (Data.bestScores == null || Data.bestScores.Length < 5) Data.bestScores = new int[5];
            if (Data.upgrades == null) Data.upgrades = new List<string>();
            ApplySettings();
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning("[PC Trainer] Échec de sauvegarde : " + e.Message); }
            Changed?.Invoke();
        }

        public void ApplySettings()
        {
            AudioListener.volume = Data.volume;
#if !UNITY_EDITOR
            Screen.fullScreen = Data.fullscreen;
#endif
        }

        public void AddCredits(int amount)
        {
            Data.credits = Mathf.Max(0, Data.credits + amount);
            Save();
        }

        public bool HasUpgrade(string id) => Data.upgrades.Contains(id);

        public bool TryBuy(UpgradeDef u)
        {
            if (HasUpgrade(u.id) || Data.credits < u.cost) return false;
            Data.credits -= u.cost;
            Data.upgrades.Add(u.id);
            Save();
            return true;
        }

        /// <summary>Unlocks the next workshop, stores the best score and gives the reward.</summary>
        public void CompleteLevel(int levelIndex, int score, int reward)
        {
            Data.highestUnlocked = Mathf.Max(Data.highestUnlocked, Mathf.Min(levelIndex + 1, SceneCatalog.Levels.Length));
            if (levelIndex >= 0 && levelIndex < Data.bestScores.Length)
                Data.bestScores[levelIndex] = Mathf.Max(Data.bestScores[levelIndex], score);
            Data.credits += reward;
            Save();
        }

        public void UnlockAll()
        {
            Data.highestUnlocked = SceneCatalog.Levels.Length;
            Save();
        }

        public void ResetProgress()
        {
            var old = Data;
            Data = new SaveData { sensitivity = old.sensitivity, volume = old.volume, fullscreen = old.fullscreen };
            Save();
        }

        public void PlayClip(AudioClip clip, float volume = 1f)
        {
            if (clip && sfx) sfx.PlayOneShot(clip, volume);
        }
    }
}
