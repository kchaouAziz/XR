using UnityEngine;

namespace PCTrainer
{
    /// <summary>Tracks whether a menu is open (pause, shop...). When blocked, the player can't move and the cursor is free.</summary>
    public static class UIState
    {
        static int modalCount;
        public static bool Paused { get; set; }
        public static bool Blocked => Paused || modalCount > 0;

        public static void PushModal() => modalCount++;
        public static void PopModal() => modalCount = Mathf.Max(0, modalCount - 1);

        public static void Reset()
        {
            modalCount = 0;
            Paused = false;
            Time.timeScale = 1f;
        }
    }
}
