using UnityEngine;
using UnityEngine.UIElements;

namespace PCTrainer
{
    /// <summary>Pause menu (PauseMenu.uxml), opened with Escape. [UI] [INPUT]</summary>
    [RequireComponent(typeof(UIDocument))]
    public class PauseMenuController : MonoBehaviour
    {
        VisualElement overlay;
        bool open;
        bool bound;

        void OnEnable() => bound = false;
        void Start() => Bind();

        bool Bind()
        {
            if (bound) return true;
            var r = GetComponent<UIDocument>().rootVisualElement;
            if (r == null) return false;
            overlay = r.Q("pause-overlay");
            if (overlay == null) return false;
            r.Q<Button>("btn-resume").clicked += () => SetOpen(false);
            r.Q<Button>("btn-restart").clicked += () => { SetOpen(false); SceneLoader.Reload(); };
            r.Q<Button>("btn-menu").clicked += () => { SetOpen(false); SceneLoader.Load(SceneCatalog.MainMenu); };
            r.Q<Button>("btn-quit").clicked += Quit;
            overlay.style.display = DisplayStyle.None;
            bound = true;
            return true;
        }

        void Update()
        {
            if (!GameInput.Pause.WasPressedThisFrame()) return;
            var hud = HudController.Instance;
            if (hud && hud.IsModalOpen) { hud.CloseModal(); return; }
            SetOpen(!open);
        }

        void SetOpen(bool value)
        {
            if (!Bind()) return;
            open = value;
            overlay.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            UIState.Paused = value;
            Time.timeScale = value ? 0f : 1f;
        }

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
