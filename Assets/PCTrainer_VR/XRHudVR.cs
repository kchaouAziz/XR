using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// VR version of the PC HUD: world space panel that lazily follows the head, bigger text,
/// controller wording instead of keyboard wording. PCTrainer scripts and styles are not modified.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class XRHudVR : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] float distance = 1.5f;
    [Tooltip("Height of the panel centre relative to the eyes (m).")]
    [SerializeField] float heightOffset = -0.1f;
    [Tooltip("Width of the panel in metres.")]
    [SerializeField] float width = 1.4f;
    [Tooltip("The panel moves only when the head turns further than this (degrees).")]
    [SerializeField] float recenterAngle = 30f;
    [SerializeField] float followSpeed = 4f;

    /// <summary>Must match 'Pixels Per Unit' of PCT_PanelSettings_VR (forced by SetupHudVR).</summary>
    public const float PixelsPerUnit = 100f;

    // Keyboard / mouse wording of the PC version -> XR controller wording.
    // Inputs: A = XRDialogueInput, right trigger = XRThermalPasteBridge, grip = XRI select.
    static readonly (string pc, string vr)[] Texts =
    {
        ("[E] Continuer", "[A] Continuer"),
        ("[E] pour ouvrir un carton", "Grip pour ouvrir un carton"),
        ("Clic gauche pour prendre ou lâcher une pièce, R ou la molette pour la tourner, F pour la lancer.",
         "Maintenez Grip pour prendre une pièce, tournez la main pour l'orienter, relâchez pour la poser."),
        ("Regardez le CPU et maintenez [E] pour déposer la pâte thermique.",
         "Approchez la main droite du CPU et maintenez la gâchette (Trigger) pour déposer la pâte thermique."),
        ("(touche R / molette)", "(tournez la main)"),
        ("(touche R)", "(tournez la main)"),
    };

    UIDocument document;
    VisualElement root, checklist, stats, bars, toasts, prompt, toolbar, crosshair, modalLayer;
    Label dialogueText, dialogueHint;

    bool placed, recentering;
    float yaw, headYaw;
    Vector3 anchor, lastHead;

    void Awake() => document = GetComponent<UIDocument>();

    // LateUpdate: after HudController and XRDialogueInput wrote their texts, before the panel is drawn.
    void LateUpdate()
    {
        Follow();
        if (!Bind()) return;
        Style();
        Translate(dialogueText);
        Translate(dialogueHint);
        for (int i = 0; i < toasts.childCount; i++) Translate(toasts[i] as Label);
        IgnorePicking(root);
    }

    // ------------------------------------------------------------------ placement
    void Follow()
    {
        var cam = Camera.main;
        if (!cam) return;

        Transform head = cam.transform;
        Vector3 forward = head.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.01f) headYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

        // Snap at start, after a teleport, or when headset tracking kicks in.
        bool snap = !placed || (head.position - lastHead).sqrMagnitude > 1f;
        lastHead = head.position;
        float k = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);

        if (snap)
        {
            placed = true;
            recentering = false;
            yaw = headYaw;
            anchor = head.position;
        }
        else
        {
            float delta = Mathf.Abs(Mathf.DeltaAngle(yaw, headYaw));
            if (delta > recenterAngle) recentering = true;
            else if (delta < 2f) recentering = false;
            if (recentering) yaw = Mathf.LerpAngle(yaw, headYaw, k);
            anchor = Vector3.Lerp(anchor, head.position, k);
        }

        // World space panels are readable when their +Z points away from the viewer.
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        transform.SetPositionAndRotation(anchor + rotation * new Vector3(0f, heightOffset, distance), rotation);

        // Panel width in units = pixels / PixelsPerUnit, before the transform scale.
        float pixels = document.worldSpaceSize.x;
        if (pixels > 0f) transform.localScale = Vector3.one * (width * PixelsPerUnit / pixels);
    }

    // ------------------------------------------------------------------ UI
    bool Bind()
    {
        var current = document.rootVisualElement;
        if (current == null) return false;
        if (current == root) return true;

        checklist = current.Q("checklist");
        stats = current.Q("stats");
        bars = current.Q("bars");
        toasts = current.Q("toasts");
        prompt = current.Q("prompt");
        toolbar = current.Q("toolbar");
        crosshair = current.Q("crosshair");
        modalLayer = current.Q("modal-layer");
        dialogueText = current.Q<Label>("dialogue-text");
        dialogueHint = current.Q<Label>("dialogue-hint");
        if (checklist == null || toasts == null || dialogueText == null) return false;

        root = current;
        return true;
    }

    // Inline styles override PCTrainer.uss for this panel only. Re-applied for elements added at runtime.
    void Style()
    {
        // Screen-only elements: there is no mouse cursor, [E] prompt or tool belt in VR.
        Hide(crosshair);
        Hide(prompt);
        Hide(toolbar);

        Width(root.Q("objective-panel"), 410f);
        Width(root.Q("stats-panel"), 330f);
        Font(root.Q("scene-title"), 28f);
        Font(root.Q("objective"), 22f);
        Font(checklist, 21f);
        for (int i = 0; i < stats.childCount; i++) Font(stats[i], 22f);
        Font(bars, 20f);
        for (int i = 0; i < toasts.childCount; i++)
        {
            Font(toasts[i], 22f);
            toasts[i].style.maxWidth = 420f; // stays between the two side panels
        }
        Font(root.Q("dialogue-speaker"), 26f);
        Font(dialogueText, 26f);
        Font(dialogueHint, 20f);
    }

    static void Font(VisualElement e, float size) { if (e != null) e.style.fontSize = size; }
    static void Width(VisualElement e, float px) { if (e != null) e.style.width = px; }
    static void Hide(VisualElement e) { if (e != null) e.style.display = DisplayStyle.None; }

    // HudController rewrites its texts at every step: only touch a label that still has PC wording.
    static void Translate(Label label)
    {
        if (label == null || string.IsNullOrEmpty(label.text)) return;
        foreach (var (pc, vr) in Texts)
            if (label.text.Contains(pc))
                label.text = label.text.Replace(pc, vr);
    }

    // The HUD is read-only: it must never catch pointers (modal windows excepted).
    void IgnorePicking(VisualElement e)
    {
        if (e == modalLayer) return;
        e.pickingMode = PickingMode.Ignore;
        for (int i = 0; i < e.hierarchy.childCount; i++) IgnorePicking(e.hierarchy[i]);
    }
}
