// In a headset a hand takes only what it reaches: things in its grasp, or the stowed item the belt chooses for it. Its laser is for panels and shows only on one.
// On a monitor the mouse's laser shows what it points at, reaching out to the floor or wall, but only takes things within a couple of meters; the line visual reads its curve from here.

using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Feedback;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

[RequireComponent(typeof(NearFarInteractor))]
public class BeltPointer : MonoBehaviour, ICurveInteractionDataProvider, IXRHoverFilter, IXRSelectFilter
{
    static readonly RaycastHit[] hits = new RaycastHit[16];
    static readonly System.Collections.Generic.List<BeltPointer> pointers = new();

    // How far past the hand's grasp something can be and still be taken, in meters
    const float ReachSlack = 0.02f;

    // How much further a door can be taken from, in meters, so the player needn't stand pressed against it
    const float DoorReach = 0.12f;

    // Whether any hand's grip would take this item from the belt now
    public static bool Chooses(XRGrabInteractable item)
    {
        foreach (BeltPointer pointer in pointers)
            if (pointer.Chosen == item) return true;
        return false;
    }

    NearFarInteractor hand;
    XRInteractionManager manager;
    CurveInteractionCaster laser;
    SphereInteractionCaster reach;
    ICurveInteractionDataProvider own;
    SimpleHapticFeedback feedback;
    HapticImpulsePlayer haptics;

    // The stowed item the grip would take now, or null
    public XRGrabInteractable Chosen { get; private set; }

    void Awake()
    {
        hand = GetComponent<NearFarInteractor>();
        own = hand;
        laser = GetComponent<CurveInteractionCaster>();
        reach = GetComponent<SphereInteractionCaster>();        feedback = GetComponent<SimpleHapticFeedback>();
        haptics = feedback != null && feedback.hapticImpulsePlayer != null ? feedback.hapticImpulsePlayer : GetComponentInParent<HapticImpulsePlayer>();
    }

    void OnEnable() => pointers.Add(this);

    void Start()
    {
        manager = hand.interactionManager;
        if (manager == null) return;
        manager.hoverFilters.Add(this);
        manager.selectFilters.Add(this);
    }

    void OnDestroy()
    {
        if (manager == null) return;
        manager.hoverFilters.Remove(this);
        manager.selectFilters.Remove(this);
    }

    // In a headset the hand takes only what it reaches, and nothing else while the belt has something for it
    public bool canProcess => isActiveAndEnabled;
    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => Allows(interactor, interactable);
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => Allows(interactor, interactable);

    bool Allows(IXRInteractor interactor, IXRInteractable interactable)
    {
        // What it already holds it keeps, however far that has swung from the hand
        if (!ReferenceEquals(interactor, hand) || BeltSlot.TakingOut || interactable is IXRSelectInteractable held && hand.IsSelecting(held)) return true;
        if (Showing) return false;
        if (interactable is BaseTeleportationInteractable) return true;
        return UnityEngine.XR.XRSettings.isDeviceActive ? Reaches(interactable) : interactable is XRBaseInteractable thing && InKeyboardReach(thing);
    }

    // How near the eyes something must be, in meters, for the mouse to take or outline it
    public const float KeyboardReach = 2f;

    // Whether something is close enough to the eyes for the mouse, whose laser reaches across the room, to take it
    public static bool InKeyboardReach(XRBaseInteractable thing)
    {
        Camera eye = Camera.main;
        if (eye == null || thing == null) return true;
        Vector3 from = eye.transform.position;
        float nearest = float.MaxValue;
        foreach (Collider part in thing.colliders)
            if (part != null && part.enabled) nearest = Mathf.Min(nearest, Vector3.Distance(part.ClosestPointOnBounds(from), from));
        if (nearest == float.MaxValue) nearest = Vector3.Distance(thing.transform.position, from);
        return nearest <= KeyboardReach;
    }

    // Whether the hand's grasp touches the thing; teleporting is still pointed
    bool Reaches(IXRInteractable interactable)
    {
        if (interactable is BaseTeleportationInteractable) return true;
        if (reach == null || interactable is not XRBaseInteractable thing) return false;
        Transform from = reach.effectiveCastOrigin != null ? reach.effectiveCastOrigin : hand.transform;
        float within = reach.castRadius + ReachSlack + (thing is DoorGrab ? DoorReach : 0f);
        foreach (Collider part in thing.colliders)
            if (part != null && part.enabled && part.gameObject.activeInHierarchy && Vector3.Distance(BeltSlot.Closest(part, from.position), from.position) <= within) return true;
        return false;
    }

    void OnDisable()
    {
        pointers.Remove(this);
        Chosen = null;
    }

    // Chooses again, once a frame, after the belt has moved
    public void Refresh()
    {
        XRGrabInteractable was = Chosen;
        Chosen = null;
        bool headset = UnityEngine.XR.XRSettings.isDeviceActive;
        SeeStowed(!headset);
        if (isActiveAndEnabled && headset && !hand.hasSelection) Chosen = BeltSlot.ChooseFor(hand);
        if (Chosen != null && Chosen != was && haptics != null && feedback != null && feedback.playHoverEntered && feedback.hoverEnteredData != null)
            haptics.SendHapticImpulse(feedback.hoverEnteredData.amplitude, feedback.hoverEnteredData.duration, feedback.hoverEnteredData.frequency);
    }

    // Whether the toolkit's own casts meet stowed items, as the mouse's must on a monitor
    void SeeStowed(bool see)
    {
        int stowed = LayerMask.GetMask(BeltSlot.StowedLayer);
        if (laser != null) laser.raycastMask = see ? laser.raycastMask | stowed : laser.raycastMask & ~stowed;
        if (reach != null) reach.physicsLayerMask = see ? reach.physicsLayerMask | stowed : reach.physicsLayerMask & ~stowed;
    }

    // Where a laser on nothing it can take meets a wall, the floor or furniture, or its far end
    Vector3 Surface()
    {
        Vector3 from = curveOrigin.position, along = curveOrigin.forward;
        float nearest = laser.castDistance;
        int count = Physics.RaycastNonAlloc(from, along, hits, nearest, laser.raycastMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (!hits[i].collider.transform.IsChildOf(transform.root)) nearest = Mathf.Min(nearest, hits[i].distance);
        return from + along * nearest;
    }

    bool Showing => Chosen != null && !hand.hasSelection;

    // In a headset the laser shows only while it's on a panel
    public bool isActive => own.isActive && (!UnityEngine.XR.XRSettings.isDeviceActive || !hand.hasSelection && own.TryGetCurveEndPoint(out _) == EndPointType.UI);
    public bool hasValidSelect => own.hasValidSelect;
    public Transform curveOrigin => own.curveOrigin;
    public NativeArray<Vector3> samplePoints => own.samplePoints;
    public Vector3 lastSamplePoint => own.lastSamplePoint;

    public EndPointType TryGetCurveEndPoint(out Vector3 endPoint, bool snapToSelectedAttachIfAvailable = false, bool snapToSnapVolumeIfAvailable = false)
    {
        EndPointType type = own.TryGetCurveEndPoint(out endPoint, snapToSelectedAttachIfAvailable, snapToSnapVolumeIfAvailable);
        if (type != EndPointType.None && type != EndPointType.EmptyCastHit || hand.hasSelection || laser == null) return type;
        endPoint = Surface();
        return EndPointType.EmptyCastHit;
    }

    public EndPointType TryGetCurveEndNormal(out Vector3 endNormal, bool snapToSelectedAttachIfAvailable = false) =>
        own.TryGetCurveEndNormal(out endNormal, snapToSelectedAttachIfAvailable);
}
