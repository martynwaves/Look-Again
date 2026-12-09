// The watcher: a tall figure only the camera shows, standing at one of a few spots and staring at the player. It never comes near or does anything.
// Once it has been seen and the camera looks away, it's gone for a while, or standing at another spot nearer the player. It leaves for good once the painting falls.

using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class Watcher : MonoBehaviour
{
    [Tooltip("Where it may stand, facing the player.")]
    [SerializeField] Transform[] spots;

    [Tooltip("How it may be standing, one mesh each.")]
    [SerializeField] Mesh[] poses;

    [Tooltip("It leaves for good once this painting has fallen, as the evil spirit is let loose.")]
    [SerializeField] FallingPainting leavesWhen;

    [Tooltip("Seconds into the game before it first shows.")]
    [SerializeField] float firstAfter = 20f;

    [Tooltip("Seconds it stays away after vanishing, at least and at most.")]
    [SerializeField] Vector2 awayTime = new(15f, 40f);

    [Tooltip("How likely it is to move to a nearer spot rather than vanish, once looked away from.")]
    [SerializeField, Range(0f, 1f)] float closerChance = 0.45f;

    [Tooltip("It never stands nearer the player than this, in meters, and leaves if the player comes nearer.")]
    [SerializeField] float nearest = 4f;

    [Tooltip("Seconds it must be in sight through the camera to count as seen.")]
    [SerializeField] float seenTime = 0.4f;

    [Tooltip("What stops the camera seeing it: walls and the like.")]
    [SerializeField] LayerMask walls = 1;

    [Tooltip("Played the first time each appearance is seen. Optional.")]
    [SerializeField] AudioSource sting;

    MeshFilter filter;
    Renderer look;
    Vector3 height;
    int spot = -1;
    float back, seenFor, unseenFor;
    bool spotted, gone;

    void Awake()
    {
        filter = GetComponent<MeshFilter>();
        look = GetComponent<Renderer>();
    }

    void Start()
    {
        back = Time.time + firstAfter;
        if (look != null) look.enabled = false;
    }

    void Update()
    {
        Camera view = Camera.main;
        if (view == null || spots == null || spots.Length == 0 || gone) return;
        Transform head = view.transform;
        bool seen = spot >= 0 && Seen(head) && !LensStrain.Blinded;

        // The painting's fall lets the spirit loose; the watcher slips away unseen
        if (leavesWhen != null && leavesWhen.Fallen && !seen)
        {
            Hide(float.MaxValue);
            gone = true;
            return;
        }

        if (spot < 0)
        {
            if (Time.time >= back) Appear(head, -1);
            return;
        }

        if (seen)
        {
            seenFor += Time.deltaTime;
            unseenFor = 0f;
            if (!spotted && seenFor >= seenTime)
            {
                spotted = true;
                Sfx.Play(sting, 1f, 0.05f);
            }
            return;
        }
        unseenFor += Time.deltaTime;
        seenFor = 0f;
        Face(head);
        bool tooNear = Flat(transform.position - head.position).magnitude < nearest;
        if ((spotted && unseenFor > 0.3f) || tooNear)
        {
            // Looked away from: a spot nearer the player, or gone for a while
            if (!tooNear && Random.value < closerChance && Appear(head, spot)) return;
            Hide(Random.Range(awayTime.x, awayTime.y));
        }
    }

    // In sight through the camera, and nothing solid in the way
    bool Seen(Transform head)
    {
        Vector3 middle = look != null ? look.bounds.center : transform.position + Vector3.up;
        if (!(look != null ? SpectralCamera.Sees(look.bounds, 40f) : SpectralCamera.Sees(middle, 40f))) return false;
        return !Physics.Linecast(head.position, middle, walls, QueryTriggerInteraction.Ignore);
    }

    // Stands at a spot out of the camera's sight and not too near; given its current spot, only one nearer the player than that
    bool Appear(Transform head, int from)
    {
        float limit = from >= 0 ? Flat(spots[from].position - head.position).magnitude : float.MaxValue;
        int pick = -1, count = 0;
        for (int i = 0; i < spots.Length; i++)
        {
            if (spots[i] == null || i == from) continue;
            float away = Flat(spots[i].position - head.position).magnitude;
            if (away < nearest || away >= limit || SpectralCamera.Sees(spots[i].position + Vector3.up, 40f)) continue;
            // Any of those that fit, equally likely
            if (Random.Range(0, ++count) == 0) pick = i;
        }
        if (pick < 0)
        {
            if (from < 0) back = Time.time + 3f;
            return false;
        }
        spot = pick;
        spotted = false;
        seenFor = unseenFor = 0f;
        transform.position = spots[pick].position;
        if (poses != null && poses.Length > 0) filter.sharedMesh = poses[Random.Range(0, poses.Length)];
        Face(head);
        if (look != null) look.enabled = true;
        return true;
    }

    void Hide(float seconds)
    {
        spot = -1;
        if (look != null) look.enabled = false;
        back = seconds == float.MaxValue ? float.MaxValue : Time.time + seconds;
    }

    // Always turned to stare at the player, but only ever turned while unseen
    void Face(Transform head)
    {
        Vector3 facing = Flat(head.position - transform.position);
        if (facing.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(facing);
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
}
