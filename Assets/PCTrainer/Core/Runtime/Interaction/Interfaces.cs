namespace PCTrainer
{
    /// <summary>Anything the player can use with [E].</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerInteractor who);
    }

    /// <summary>Anything the player uses by holding [E] (e.g. thermal paste).</summary>
    public interface IHoldInteractable
    {
        string HoldPrompt { get; }
        bool CanHold { get; }
        void HoldTick(float dt);
        void HoldEnd();
    }
}
