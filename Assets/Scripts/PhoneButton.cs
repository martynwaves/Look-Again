// One button on a telephone: poked by a fingertip in a headset or clicked with the mouse, its cap sinks in with a click and comes back out with another.
// Only the button nearest the fingertip can be hovered or pressed, so the blue outline always marks the one about to go in.

using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

[RequireComponent(typeof(XRSimpleInteractable))]
public class PhoneButton : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
{
    [Tooltip("What the button stands for, such as 7, * or #.")]
    [SerializeField] string key;

    [Tooltip("The cap that sinks in, along this object's forward.")]
    [SerializeField] Transform cap;

    [Tooltip("How far the cap sinks in, in meters.")]
    [SerializeField] float travel = 0.003f;

    [Tooltip("Seconds the cap takes to sink in or come back out.")]
    [SerializeField] float moveTime = 0.04f;

    [Tooltip("Seconds a press keeps the cap in at least, so a quick mouse click still shows.")]
    [SerializeField] float shortestPress = 0.15f;

    public string Key => key;

    // Whether it's outlined now: a fingertip or the mouse's laser on it, or pressing it; on a monitor, only from close by, like the outline
    public bool Highlighted => interactable != null && (interactable.isHovered || interactable.isSelected) && (UnityEngine.XR.XRSettings.isDeviceActive || Camera.main == null || BeltPointer.InKeyboardReach(interactable));

    static readonly System.Collections.Generic.List<PhoneButton> all = new();

    // How far a point is from the nearest button on any phone, in meters
    public static float DistanceToNearest(Vector3 point)
    {
        float best = float.MaxValue;
        foreach (PhoneButton button in all) best = Mathf.Min(best, (button.transform.position - point).sqrMagnitude);
        return Mathf.Sqrt(best);
    }

    XRSimpleInteractable interactable;
    Telephone phone;
    Vector3 rest;
    float depth, pressedAt = float.NegativeInfinity;
    bool held, down;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        phone = GetComponentInParent<Telephone>();
        if (cap != null) rest = cap.localPosition;
    }

    void OnEnable()
    {
        all.Add(this);
        interactable.hoverFilters.Add(this);
        interactable.selectFilters.Add(this);
        interactable.selectEntered.AddListener(OnPressed);
        interactable.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        all.Remove(this);
        interactable.hoverFilters.Remove(this);
        interactable.selectFilters.Remove(this);
        interactable.selectEntered.RemoveListener(OnPressed);
        interactable.selectExited.RemoveListener(OnReleased);
        held = false;
    }

    void OnPressed(SelectEnterEventArgs args)
    {
        held = down = true;
        pressedAt = Time.time;
        if (phone != null) phone.Press(this);
    }

    void OnReleased(SelectExitEventArgs args) => held = false;

    void Update()
    {
        float target = held || Time.time - pressedAt < shortestPress ? 1f : 0f;
        if (down && target == 0f)
        {
            down = false;
            if (phone != null) phone.Release(this);
        }
        if (cap == null || depth == target) return;
        depth = Mathf.MoveTowards(depth, target, Time.deltaTime / Mathf.Max(moveTime, 0.001f));
        cap.localPosition = rest + Vector3.forward * (travel * depth);
    }

    public bool canProcess => isActiveAndEnabled;
    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable target) => Allows(interactor);
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable target) => Allows(interactor);

    // In a headset only a fingertip presses it, never a grip; on a monitor the mouse does, right on it
    bool Allows(IXRInteractor interactor)
    {
        if (!UnityEngine.XR.XRSettings.isDeviceActive) return interactor is NearFarInteractor hand && Aimed(hand);
        return interactor is XRPokeInteractor poke && (phone == null || phone.NearestTo(poke.attachTransform.position) == this);
    }

    // Whether the laser runs straight into this button; its cone is wide, so far items are easy to take, which would light up every button near it
    bool Aimed(NearFarInteractor hand)
    {
        if (hand.farInteractionCaster is not CurveInteractionCaster laser || laser.effectiveCastOrigin == null) return false;
        Transform from = laser.effectiveCastOrigin;
        return Physics.Raycast(from.position, from.forward, out RaycastHit hit, laser.castDistance, laser.raycastMask, QueryTriggerInteraction.Ignore) && hit.collider.transform == transform;
    }
}
