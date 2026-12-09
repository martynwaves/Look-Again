// A hinged door the player swings by hand, either way: grabbed, it turns after the hand, and let go, it carries on and slows to a stop, clicking shut if it ends near closed.
// The object's pivot is the hinge, and the door turns about its up axis. A locked door only rattles as it's pulled, until a script such as a hidden lever opens it.

using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRSimpleInteractable))]
public class Door : MonoBehaviour
{
    [Tooltip("How far the door swings one way from shut, in degrees (zero or less). 0 keeps it from opening that way.")]
    [SerializeField] float minAngle = -100f;

    [Tooltip("How far the door swings the other way from shut, in degrees (zero or more). 0 keeps it from opening that way.")]
    [SerializeField] float maxAngle = 100f;

    [Tooltip("How quickly the door catches up with the hand. Lower feels heavier.")]
    [SerializeField] float follow = 14f;

    [Tooltip("How quickly a door let go mid-swing slows to a stop.")]
    [SerializeField] float friction = 3f;

    [Tooltip("Seconds a script such as a hidden lever takes to swing the door open.")]
    [SerializeField] float swingTime = 1.2f;

    [Tooltip("A locked door won't move when grabbed, only rattle, until a script such as a hidden lever opens it.")]
    [SerializeField] bool locked;

    [Tooltip("How far a locked door rattles when grabbed, in degrees, and for how many seconds.")]
    [SerializeField] float rattleAngle = 1.2f, rattleTime = 0.35f;

    [Tooltip("Degrees the hand must pull a held locked door around its hinge to rattle it again.")]
    [SerializeField] float rattlePull = 4f;

    [Tooltip("Let go within this many degrees of shut, swinging back or coming to rest, the door clicks shut.")]
    [SerializeField] float latchAngle = 10f;

    [Header("Sound")]
    [Tooltip("A looping creak, louder and higher the faster the door turns.")]
    [SerializeField] AudioSource creak;

    [Tooltip("Plays the door's one-off sounds below.")]
    [SerializeField] AudioSource knock;

    [Tooltip("Pulled while locked.")]
    [SerializeField] AudioClip rattleClip;

    [Tooltip("Clicking shut in its frame.")]
    [SerializeField] AudioClip shutClip;

    [Tooltip("Swung open by a script such as a hidden lever, played instead of the creak for that swing.")]
    [SerializeField] AudioClip openClip;

    [Tooltip("A heavy bang as the door is slammed into its frame, on top of the click shut.")]
    [SerializeField] AudioClip slamClip;

    public bool Locked
    {
        get => locked;
        set => locked = value;
    }

    // Whether someone has hold of it
    public bool Held => holder != null;

    // Whether it stands shut in its frame, not held or swinging
    public bool Shut => holder == null && swung >= 1f && speed == 0f && Mathf.Abs(angle) < latchAngle;

    XRSimpleInteractable interactable;
    Quaternion closed;
    Vector3 middle;
    IXRSelectInteractor holder;
    Vector3 heldPoint;
    float angle, speed, grabAngle, handTurn, lastHand;
    float fromAngle, toAngle, swung = 1f, rattle, heardAngle, rattleHeardUntil;
    bool openedByScript, wasOpen, slamming;

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        closed = transform.localRotation;
        // The door's middle, in its own space, tells which way swings away from someone
        Renderer body = GetComponent<Renderer>();
        middle = body != null ? transform.InverseTransformPoint(body.bounds.center) : Vector3.left * 0.5f;
    }

    void OnEnable()
    {
        interactable.selectEntered.AddListener(OnGrabbed);
        interactable.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        interactable.selectEntered.RemoveListener(OnGrabbed);
        interactable.selectExited.RemoveListener(OnReleased);
        holder = null;
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        // The grabbed point stays put relative to the controller, as if held on a stick, so a ray grab swings the door from where it hit
        holder = args.interactorObject;
        Vector3 grabbed = GrabPoint(holder);
        heldPoint = holder.transform.InverseTransformPoint(grabbed);
        if (interactable is DoorGrab grip) grip.HoldAt(grabbed);
        handTurn = 0f;
        HandAngle(holder.transform.TransformPoint(heldPoint), out lastHand);
        if (locked)
        {
            Rattle();
            return;
        }
        openedByScript = slamming = false;
        swung = 1f;
        speed = 0f;
        grabAngle = angle;
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (args.interactorObject != holder) return;
        holder = null;
        speed = Mathf.Clamp(speed, -360f, 360f);
        Latch();
    }

    // Shakes the door in its frame, as when pulled while locked, or pushed at from the other side by something such as the evil spirit
    public void Rattle()
    {
        rattle = rattleTime;
        // Pulled again while it's still rattling, it shakes on but isn't heard twice over
        if (Time.time < rattleHeardUntil || rattleClip == null) return;
        rattleHeardUntil = Time.time + rattleClip.length;
        Sfx.PlayOneShot(knock, rattleClip, 1f, 0.08f);
    }

    // Let go near shut, heading back or at rest, the door pulls the last bit closed
    void Latch()
    {
        if (holder != null || swung < 1f || angle == 0f || Mathf.Abs(angle) >= latchAngle) return;
        if (speed != 0f && Mathf.Sign(speed) == Mathf.Sign(angle)) return;
        fromAngle = angle;
        toAngle = 0f;
        swung = 0f;
        speed = 0f;
    }

    // Where the door was grabbed: the ray's hit for a grab from afar, the hand for one up close
    Vector3 GrabPoint(IXRSelectInteractor interactor)
    {
        bool far = interactor is NearFarInteractor nearFar ? nearFar.selectionRegion.Value == NearFarInteractor.Region.Far : interactor is IXRRayProvider;
        return far && interactor is IXRRayProvider ray ? ray.rayEndPoint : interactor.GetAttachTransform(interactable).position;
    }

    // The open angle that swings away from a point, whichever way the door can go
    float AwayAngle(Vector3 awayFrom)
    {
        bool maxIsAway = SwingsAway(maxAngle, minAngle, awayFrom);
        float away = maxIsAway ? maxAngle : minAngle, other = maxIsAway ? minAngle : maxAngle;
        return Mathf.Approximately(away, 0f) ? other : away;
    }

    // Stands the door open away from a point at once, unlocked and silent, as when the game starts past it
    public void OpenNow(Vector3 awayFrom)
    {
        locked = false;
        holder = null;
        speed = 0f;
        angle = fromAngle = toAngle = heardAngle = AwayAngle(awayFrom);
        wasOpen = true;
        swung = 1f;
        transform.localRotation = closed * Quaternion.Euler(0f, angle, 0f);
    }

    // Swings the door open away from a point, whichever way it can, and unlocks it
    public void Open(Vector3 awayFrom)
    {
        locked = false;
        holder = null;
        speed = 0f;
        fromAngle = angle;
        toAngle = AwayAngle(awayFrom);
        swung = 0f;
        openedByScript = true;
        slamming = false;
        Sfx.PlayOneShot(knock, openClip, 1f, 0f);
    }

    // Swings the door shut by itself, hard and fast, as if slammed; does nothing while it's held or already shut
    public void Slam()
    {
        if (holder != null || Mathf.Abs(angle) < 1f) return;
        speed = 0f;
        fromAngle = angle;
        toAngle = 0f;
        swung = 0f;
        openedByScript = false;
        slamming = true;
    }

    // Whether turning by the first angle takes the door's middle further from the point than turning by the second does
    bool SwingsAway(float by, float instead, Vector3 point)
    {
        Vector3 local = Quaternion.Inverse(closed) * (ParentPoint(point) - transform.localPosition);
        Vector3 there = Quaternion.Euler(0f, by, 0f) * middle;
        Vector3 back = Quaternion.Euler(0f, instead, 0f) * middle;
        return (there - local).sqrMagnitude >= (back - local).sqrMagnitude;
    }

    // The hand's bearing around the hinge, in degrees, measured the same way as the door's angle; false too close to the hinge to tell
    bool HandAngle(Vector3 point, out float degrees)
    {
        Vector3 local = Quaternion.Inverse(closed) * (ParentPoint(point) - transform.localPosition);
        degrees = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        return local.x * local.x + local.z * local.z > 0.01f;
    }

    Vector3 ParentPoint(Vector3 point) => transform.parent != null ? transform.parent.InverseTransformPoint(point) : point;

    void Update()
    {
        if (holder == null && swung >= 1f && speed == 0f && rattle <= 0f && (creak == null || !creak.isPlaying)) return;
        float dt = Time.deltaTime;

        if (holder != null && HandAngle(holder.transform.TransformPoint(heldPoint), out float hand))
        {
            handTurn += Mathf.DeltaAngle(lastHand, hand);
            lastHand = hand;
        }

        if (holder != null && locked)
        {
            // Pulling at a locked door keeps it rattling
            if (Mathf.Abs(handTurn) > rattlePull)
            {
                Rattle();
                handTurn = 0f;
            }
        }
        else if (holder != null)
        {
            float target = Mathf.Clamp(grabAngle + handTurn, minAngle, maxAngle);
            float before = angle;
            angle = Mathf.Lerp(angle, target, 1f - Mathf.Exp(-follow * dt));
            speed = dt > 0f ? (angle - before) / dt : 0f;
        }
        else if (swung < 1f)
        {
            // A full scripted swing takes swingTime, a shorter one about as much less
            float span = Mathf.Abs(toAngle - fromAngle) / Mathf.Max(Mathf.Max(maxAngle, -minAngle), 1f);
            // A slam takes a fraction of the time, and speeds up all the way into the frame
            swung = Mathf.MoveTowards(swung, 1f, dt / Mathf.Max(swingTime * span * (slamming ? 0.2f : 1f), 0.001f));
            angle = Mathf.Lerp(fromAngle, toAngle, slamming ? swung * swung : Mathf.SmoothStep(0f, 1f, swung));
            if (swung >= 1f)
            {
                if (slamming) Sfx.PlayOneShot(knock, slamClip, 1f, 0.06f);
                openedByScript = slamming = false;
            }
        }
        else if (speed != 0f)
        {
            speed *= Mathf.Exp(-friction * dt);
            float before = angle;
            angle += speed * dt;
            // Swinging back through shut, it catches in the frame
            if (before != 0f && Mathf.Sign(angle) != Mathf.Sign(before)) angle = speed = 0f;
            else if (angle <= minAngle || angle >= maxAngle || Mathf.Abs(speed) < 2f)
            {
                angle = Mathf.Clamp(angle, minAngle, maxAngle);
                speed = 0f;
            }
        }

        Latch();

        float shake = 0f;
        if (rattle > 0f)
        {
            rattle = Mathf.Max(rattle - dt, 0f);
            // Timed by the clock rather than the countdown, so a rattle restarted mid-shake doesn't jump
            shake = Mathf.Sin(Time.time * 70f) * rattleAngle * rattle / Mathf.Max(rattleTime, 0.001f);
        }
        transform.localRotation = closed * Quaternion.Euler(0f, angle + shake, 0f);

        // The creak follows how fast the door turns; a scripted swing with its own sound doesn't creak as well
        float turning = dt > 0f ? Mathf.Abs(angle - heardAngle) / dt : 0f;
        heardAngle = angle;
        float creaking = openedByScript && openClip != null ? 0f : Mathf.InverseLerp(4f, 90f, turning);
        Sfx.Loop(creak, creaking, Mathf.Lerp(0.85f, 1.15f, creaking));
        // Back in its frame from open, it clicks shut
        if (angle == 0f && wasOpen) Sfx.PlayOneShot(knock, shutClip);
        wasOpen = Mathf.Abs(angle) > 1f;
    }
}
