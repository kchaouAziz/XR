using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PCTrainer
{
    public enum ToastKind { Info, Success, Warning, Error }

    /// <summary>
    /// In-game HUD built with UI Toolkit (HUD.uxml + PCTrainer.uss). [UI]
    /// Generic widgets shared by every scene: objective, checklist, stats, progress bars,
    /// toasts, interaction prompt, NPC dialogue, side panel, tool bar and modal windows.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class HudController : MonoBehaviour
    {
        public static HudController Instance { get; private set; }

        VisualElement root, checklist, stats, bars, toasts, sidePanel, sideContent, toolbar, dialogue, modalLayer;
        Label title, objective, prompt, speaker, dialogueText, dialogueHint, sideTitle;

        readonly Dictionary<string, Label> statLabels = new Dictionary<string, Label>();
        readonly Dictionary<string, (Label label, VisualElement fill)> barEls = new Dictionary<string, (Label, VisualElement)>();
        readonly Queue<string> lines = new Queue<string>();
        Action dialogueDone;
        Action modalClosed;
        string currentSpeaker;
        bool blockingDialogue;
        bool modalOpen;
        int sayToken;
        string lastPrompt = "\u0001";
        bool bound;

        public bool IsDialogueOpen => blockingDialogue;
        public bool IsModalOpen => modalOpen;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { bound = false; Bind(); }
        void Start() => Bind();

        bool Bind()
        {
            if (bound) return true;
            var doc = GetComponent<UIDocument>();
            if (doc == null || doc.rootVisualElement == null) return false;
            root = doc.rootVisualElement;
            title = root.Q<Label>("scene-title");
            if (title == null) return false;
            objective = root.Q<Label>("objective");
            checklist = root.Q("checklist");
            stats = root.Q("stats");
            bars = root.Q("bars");
            toasts = root.Q("toasts");
            sidePanel = root.Q("side-panel");
            sideTitle = root.Q<Label>("side-title");
            sideContent = root.Q("side-content");
            toolbar = root.Q("toolbar");
            prompt = root.Q<Label>("prompt");
            dialogue = root.Q("dialogue");
            speaker = root.Q<Label>("dialogue-speaker");
            dialogueText = root.Q<Label>("dialogue-text");
            dialogueHint = root.Q<Label>("dialogue-hint");
            modalLayer = root.Q("modal-layer");

            dialogue.style.display = DisplayStyle.None;
            sidePanel.style.display = DisplayStyle.None;
            modalLayer.style.display = DisplayStyle.None;
            prompt.style.display = DisplayStyle.None;
            bound = true;
            return true;
        }

        // ------------------------------------------------------------------ objective / checklist
        public void SetTitle(string t) { if (Bind()) title.text = t; }
        public void SetObjective(string t) { if (Bind()) objective.text = t; }

        public void SetChecklist(IList<string> items, int current)
        {
            if (!Bind()) return;
            checklist.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                var row = new VisualElement();
                row.AddToClassList("check-row");
                if (i < current) row.AddToClassList("done");
                else if (i == current) row.AddToClassList("current");
                var box = new VisualElement();
                box.AddToClassList("check-box");
                row.Add(box);
                row.Add(new Label(items[i]));
                checklist.Add(row);
            }
        }

        // ------------------------------------------------------------------ stats & bars
        public void SetStat(string id, string text)
        {
            if (!Bind()) return;
            if (!statLabels.TryGetValue(id, out var l))
            {
                l = new Label();
                l.AddToClassList("stat");
                stats.Add(l);
                statLabels[id] = l;
            }
            l.text = text;
        }

        public void RemoveStat(string id)
        {
            if (statLabels.TryGetValue(id, out var l)) { l.RemoveFromHierarchy(); statLabels.Remove(id); }
        }

        public void SetBar(string id, string label, float t, Color color)
        {
            if (!Bind()) return;
            if (!barEls.TryGetValue(id, out var b))
            {
                var block = new VisualElement();
                block.AddToClassList("bar-block");
                var l = new Label();
                var bar = new VisualElement();
                bar.AddToClassList("bar");
                var fill = new VisualElement();
                fill.AddToClassList("bar-fill");
                bar.Add(fill);
                block.Add(l);
                block.Add(bar);
                bars.Add(block);
                b = (l, fill);
                barEls[id] = b;
            }
            b.label.text = label;
            b.fill.style.width = Length.Percent(Mathf.Clamp01(t) * 100f);
            b.fill.style.backgroundColor = color;
        }

        public void RemoveBar(string id)
        {
            if (barEls.TryGetValue(id, out var b)) { b.label.parent?.RemoveFromHierarchy(); barEls.Remove(id); }
        }

        // ------------------------------------------------------------------ toasts & prompt
        public void Toast(string msg, ToastKind kind = ToastKind.Info, float seconds = 3f)
        {
            if (!Bind()) { Debug.Log("[PC Trainer] " + msg); return; }
            var l = new Label(msg);
            l.AddToClassList("toast");
            l.AddToClassList("toast-" + kind.ToString().ToLowerInvariant());
            toasts.Add(l);
            while (toasts.childCount > 4) toasts.RemoveAt(0);
            l.schedule.Execute(() => l.RemoveFromHierarchy()).StartingIn((long)(seconds * 1000f));
        }

        public void SetPrompt(string text)
        {
            if (!Bind() || text == lastPrompt) return;
            lastPrompt = text;
            prompt.text = text ?? "";
            prompt.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // ------------------------------------------------------------------ dialogue
        /// <summary>Non-blocking subtitle (disappears by itself).</summary>
        public void Say(string who, string text, float seconds = 4f)
        {
            if (!Bind()) return;
            if (blockingDialogue) { Toast($"{who} : {text}"); return; }
            speaker.text = who;
            dialogueText.text = text;
            dialogueHint.style.display = DisplayStyle.None;
            dialogue.style.display = DisplayStyle.Flex;
            int token = ++sayToken;
            dialogue.schedule.Execute(() =>
            {
                if (token == sayToken && !blockingDialogue) dialogue.style.display = DisplayStyle.None;
            }).StartingIn((long)(seconds * 1000f));
        }

        /// <summary>Blocking dialogue: the player presses [E] to go to the next line.</summary>
        public void Dialogue(string who, IEnumerable<string> textLines, Action onDone = null)
        {
            if (!Bind()) { onDone?.Invoke(); return; }
            lines.Clear();
            foreach (var l in textLines) lines.Enqueue(l);
            currentSpeaker = who;
            dialogueDone = onDone;
            blockingDialogue = true;
            sayToken++;
            dialogueHint.style.display = DisplayStyle.Flex;
            dialogue.style.display = DisplayStyle.Flex;
            AdvanceDialogue();
        }

        public void AdvanceDialogue()
        {
            if (!blockingDialogue) return;
            if (lines.Count == 0)
            {
                blockingDialogue = false;
                dialogue.style.display = DisplayStyle.None;
                var cb = dialogueDone;
                dialogueDone = null;
                cb?.Invoke();
                return;
            }
            speaker.text = currentSpeaker;
            dialogueText.text = lines.Dequeue();
            Sfx.Click();
        }

        // ------------------------------------------------------------------ side panel & toolbar
        public VisualElement ShowSidePanel(string heading)
        {
            if (!Bind()) return null;
            sideTitle.text = heading;
            sidePanel.style.display = DisplayStyle.Flex;
            sideContent.Clear();
            return sideContent;
        }

        public void HideSidePanel() { if (Bind()) sidePanel.style.display = DisplayStyle.None; }

        public void SetToolbar(IList<string> names, int selected, string hint)
        {
            if (!Bind()) return;
            toolbar.Clear();
            for (int i = 0; i < names.Count; i++)
            {
                var l = new Label($"{i + 1}  {names[i]}");
                l.AddToClassList("tool");
                if (i == selected) l.AddToClassList("selected");
                toolbar.Add(l);
            }
            if (!string.IsNullOrEmpty(hint))
            {
                var h = new Label(hint);
                h.AddToClassList("tool-hint");
                toolbar.Add(h);
            }
        }

        // ------------------------------------------------------------------ modal windows
        public VisualElement OpenModal(string heading, Action onClosed = null)
        {
            if (!Bind()) return null;
            if (modalOpen) CloseModal();
            modalLayer.Clear();
            var panel = new VisualElement();
            panel.AddToClassList("modal");
            var h = new Label(heading);
            h.AddToClassList("modal-title");
            panel.Add(h);
            var content = new VisualElement();
            panel.Add(content);
            var close = new Button(CloseModal) { text = "Fermer (Échap)" };
            close.AddToClassList("btn");
            close.AddToClassList("btn-secondary");
            panel.Add(close);
            modalLayer.Add(panel);
            modalLayer.style.display = DisplayStyle.Flex;
            modalOpen = true;
            UIState.PushModal();
            modalClosed = onClosed;
            return content;
        }

        public void CloseModal()
        {
            if (!modalOpen) return;
            modalOpen = false;
            modalLayer.style.display = DisplayStyle.None;
            modalLayer.Clear();
            UIState.PopModal();
            var cb = modalClosed;
            modalClosed = null;
            cb?.Invoke();
        }
    }
}
