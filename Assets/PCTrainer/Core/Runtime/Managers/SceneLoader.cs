using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PCTrainer
{
    /// <summary>Asynchronous scene loading behind a UI Toolkit loading screen. [UI]</summary>
    public static class SceneLoader
    {
        static bool loading;

        public static void Load(string scene)
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[PC Trainer] La scène '{scene}' n'est pas dans les Build Settings. Utilisez le menu PC Trainer > Construire toutes les scènes.");
                HudController.Instance?.Toast($"Scène « {scene} » non installée.", ToastKind.Error);
                return;
            }
            GameManager.Instance.StartCoroutine(Routine(scene));
        }

        public static void Reload() => Load(SceneManager.GetActiveScene().name);

        static IEnumerator Routine(string scene)
        {
            loading = true;
            UIState.Reset();

            var go = new GameObject("[LoadingScreen]");
            go.SetActive(false);
            Object.DontDestroyOnLoad(go);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = Resources.Load<PanelSettings>("PCT_PanelSettings");
            doc.visualTreeAsset = Resources.Load<VisualTreeAsset>("UI/LoadingScreen");
            doc.sortingOrder = 100;
            go.SetActive(true);
            yield return null;

            VisualElement fill = doc.rootVisualElement?.Q("loading-fill");
            Label label = doc.rootVisualElement?.Q<Label>("loading-label");
            if (label != null) label.text = "Chargement : " + scene;

            var op = SceneManager.LoadSceneAsync(scene);
            op.allowSceneActivation = false;
            float shown = 0f;
            while (op.progress < 0.9f || shown < 0.6f)
            {
                shown += Time.unscaledDeltaTime;
                float p = Mathf.Min(op.progress / 0.9f, shown / 0.6f);
                if (fill != null) fill.style.width = Length.Percent(p * 100f);
                yield return null;
            }
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;

            Object.Destroy(go);
            loading = false;
        }
    }
}
