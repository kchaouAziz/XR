using UnityEngine;
using UnityEngine.UIElements;

namespace PCTrainer
{
    /// <summary>In-world terminal that opens the upgrade shop (UI Toolkit modal). [UI]</summary>
    public class ShopTerminal : MonoBehaviour, IInteractable
    {
        public string Prompt => "Terminal d'améliorations";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor who)
        {
            var hud = HudController.Instance;
            if (!hud) return;
            var content = hud.OpenModal("Terminal d'améliorations");
            if (content != null) Fill(content);
        }

        void Fill(VisualElement c)
        {
            c.Clear();
            var gm = GameManager.Instance;
            var credits = new Label($"Crédits disponibles : {gm.Data.credits}");
            credits.AddToClassList("modal-subtitle");
            c.Add(credits);

            foreach (var u in UpgradeCatalog.All)
            {
                bool owned = gm.HasUpgrade(u.id);
                var row = new VisualElement();
                row.AddToClassList("row");
                var text = new Label($"{u.name}  —  {u.cost} cr\n{u.description}");
                text.AddToClassList("row-text");
                row.Add(text);
                var buy = new Button(() =>
                {
                    if (gm.TryBuy(u))
                    {
                        Sfx.Good();
                        HudController.Instance?.Toast($"Amélioration achetée : {u.name}", ToastKind.Success);
                        HudController.Instance?.SetStat("credits", $"Crédits : {gm.Data.credits}");
                    }
                    else Sfx.Bad();
                    Fill(c);
                }) { text = owned ? "Acquis" : "Acheter" };
                buy.AddToClassList("btn");
                buy.SetEnabled(!owned && gm.Data.credits >= u.cost);
                row.Add(buy);
                c.Add(row);
            }
        }
    }
}
