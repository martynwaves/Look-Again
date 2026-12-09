// The evil spirit that comes out of the ghost orb. Once the player sets off from the start it drifts straight at them, through walls, freezing while seen through the camera.
// The nearer it is, the stronger it shows in the camera and the bluer and shakier the view's edges; touching it, even frozen, puts every light out and sends the player back to the start.
// Dispelling the orb drives it off. Between hunts it keeps away, but comes straight back to guard its orb if the player goes near it.
// Optionally it waits hidden until the painting falls, then is let loose in the dark; it jumps closer while unseen instead of drifting;
// it follows the floor through doorways and aisles, rattling shut doors before swinging them open; and it grows bolder once the lever book is pulled.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EvilSpirit : MonoBehaviour
{
    static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
    static readonly int ImageId = Shader.PropertyToID("_Image");
    static readonly int StrengthId = Shader.PropertyToID("_Strength");

    [Tooltip("The orb the spirit comes from and goes back to; dispelling it ends the spirit.")]
    [SerializeField] GhostOrb source;

    [Tooltip("The spirit's body, whose material shows it through the camera.")]
    [SerializeField] Renderer body;

    [Tooltip("The line drawn from the spirit back to its source.")]
    [SerializeField] LineRenderer trail;

    [Tooltip("The material for the blue creeping in at the view's edges.")]
    [SerializeField] Material dread;

    [Header("Hunting")]
    [Tooltip("How far the player must go from the start, in meters, before the spirit sets out.")]
    [SerializeField] float wakeDistance = 2f;

    [Tooltip("How fast it drifts when it sets out, and how fast at most once it's been hunting a while, in meters per second.")]
    [SerializeField] float startSpeed = 0.3f, topSpeed = 0.8f;

    [Tooltip("Seconds of moving it takes to reach top speed.")]
    [SerializeField] float speedUpTime = 90f;

    [Tooltip("How far below the eyes its middle drifts, in meters.")]
    [SerializeField] float belowEyes = 0.7f;

    [Tooltip("How near the eyes it must come across the floor to catch the player, in meters.")]
    [SerializeField] float catchDistance = 0.5f;

    [Tooltip("How far off it can be spotted through the camera, in meters, walls or not.")]
    [SerializeField] float spotDistance = 15f;

    [Header("Showing")]
    [Tooltip("How near it must be for its outline to show through the camera at full strength, and how far it still shows faintly, in meters.")]
    [SerializeField] float clearDistance = 2f, faintDistance = 15f;

    [Tooltip("How near it must come before the view's edges start turning blue, in meters.")]
    [SerializeField] float dreadDistance = 14f;

    [Header("Caught")]
    [Tooltip("The pose whose face lunges into view when it catches the player, seen without the camera. Empty for none.")]
    [SerializeField] Mesh faceMesh;

    [Tooltip("The look of that face, drawn over everything.")]
    [SerializeField] Material faceLook;

    [Tooltip("Where its head is in that pose's own mesh, which is held right in front of the eyes.")]
    [SerializeField] Vector3 faceHead = new(0f, 1.75f, 0f);

    [Tooltip("Seconds the face stays in view before the lights go out.")]
    [SerializeField] float faceTime = 0.45f;

    [Tooltip("Seconds the lights stay out after the player is caught.")]
    [SerializeField] float darkTime = 2f;

    [Tooltip("Seconds it waits at its source after the lights come back, before setting out again.")]
    [SerializeField] float restTime = 3f;

    [Header("Let Loose")]
    [Tooltip("If set, it stays hidden at its source until this painting has fallen, then the lights cut out and it's let loose. Empty, it sets out once the player leaves the start.")]
    [SerializeField] FallingPainting releasedBy;

    [Tooltip("Seconds after the painting falls before the lights cut out, and seconds they stay out.")]
    [SerializeField] float releaseDelay = 4f, releaseDark = 1.5f;

    [Tooltip("Keeps its source orb hidden until it's let loose, so there's no orb before there's a spirit.")]
    [SerializeField] bool hideSourceUntilLoose;

    [Header("Coming Back")]
    [Tooltip("Seconds it stays gone after its orb is dispelled, at least and at most, before the orb forms again and it returns. 0 means dispelling ends it for good.")]
    [SerializeField] Vector2 banishedTime = Vector2.zero;

    [Tooltip("Spots on the floor where its orb may form again, out of the player's sight and not near them. Empty, it forms where it was.")]
    [SerializeField] Transform[] reformSpots;

    [Tooltip("How likely it is to slam an open door shut behind it as it passes through.")]
    [SerializeField, Range(0f, 1f)] float slamChance = 0f;

    [Header("Waves")]
    [Tooltip("Seconds it hunts before slipping back to its source, at least and at most. 0 hunts without a break.")]
    [SerializeField] Vector2 huntTime = Vector2.zero;

    [Tooltip("Seconds it stays away between hunts, and after catching the player, at least and at most.")]
    [SerializeField] Vector2 quietTime = new(25f, 45f);

    [Tooltip("While it's away, how near its orb the player may come, in meters, before it comes straight back to guard it. 0 leaves the orb unguarded.")]
    [SerializeField] float guardDistance = 4f;

    [Tooltip("Seconds it holds still on coming back to guard its orb, so the player can catch it in the camera.")]
    [SerializeField] float guardPause = 1.5f;

    [Header("Jumping")]
    [Tooltip("Jumps closer while unseen instead of drifting: just after the camera loses it, then every so often. Off, it drifts as before.")]
    [SerializeField] bool jumps;

    [Tooltip("How far each jump takes it, in meters, at least and at most.")]
    [SerializeField] Vector2 jumpDistance = new(1.2f, 2.4f);

    [Tooltip("Seconds between jumps while it goes unseen, at least and at most.")]
    [SerializeField] Vector2 jumpGap = new(2f, 4f);

    [Tooltip("Seconds after the camera loses sight of it before it jumps.")]
    [SerializeField] float blinkJump = 0.3f;

    [Tooltip("How far short of the player a jump stops, in meters. The jump after that catches them.")]
    [SerializeField] float standOff = 1f;

    [Tooltip("Follows the floor (the baked NavMesh) through doorways and aisles instead of passing through walls. A shut door in the way rattles first, then swings open; a locked one only rattles.")]
    [SerializeField] bool followsFloor;

    [Tooltip("Lights this near where it lands stutter, in meters. 0 for none.")]
    [SerializeField] float flickerDistance = 0f;

    [Header("Bolder")]
    [Tooltip("Once this lever book is pulled, it jumps further and more often.")]
    [SerializeField] LeverBook angeredBy;

    [Tooltip("How much further and more often it jumps once angered.")]
    [SerializeField] float anger = 1.5f;

    [Header("Hiding")]
    [Tooltip("Its outline only shows through walls this near, in meters. 0 shows it from any distance, as before.")]
    [SerializeField] float outlineDistance = 0f;

    [Tooltip("The trail back to its source only shows while the player is this near the source, in meters. 0 always shows it.")]
    [SerializeField] float trailDistance = 0f;

    [Header("Sound")]
    [Tooltip("A looping drone from the spirit while it hunts, higher as it nears. Heard through walls, as it moves through them.")]
    [SerializeField] AudioSource drone;

    [Tooltip("Played the moment it catches the player.")]
    [SerializeField] AudioSource caughtSound;

    Player player;
    Material look;
    Renderer dreadQuad;
    Material dreadLook;
    Vector3[] trailPoints;
    float hunted, restUntil, nextPulse, gone, unseenFor, nextJump, huntUntil, quietUntil, banishedUntil = -1f;
    bool awake, caught, releasing, wasSeen, away;
    Transform face;
    Door rattled;
    Door[] doors;
    readonly List<Light> lights = new();
    readonly List<Vector3> route = new();
    readonly List<(Door door, float at)> doorsOnRoute = new();
    NavMeshPath floorPath;

    // Whether it's out hunting the player
    public bool Hunting => awake && !caught && !away && source != null && !source.Dispelled;

    bool Waves => huntTime.y > 0f;

    bool Returns => banishedTime.y > 0f;

    void Awake()
    {
        if (body != null) look = body.material;
        trailPoints = new Vector3[24];
        if (trail != null)
        {
            trail.useWorldSpace = true;
            trail.positionCount = trailPoints.Length;
        }
    }

    void Start()
    {
        player = FindAnyObjectByType<Player>();
        Camera view = Camera.main;
        if (view != null && dread != null) dreadQuad = CreateDread(view.transform);
        GoHome();
        Show(false);
        if (hideSourceUntilLoose && releasedBy != null && source != null) source.gameObject.SetActive(false);
        if (faceMesh != null && faceLook != null && view != null) face = CreateFace(view.transform);
        doors = FindObjectsByType<Door>();
        floorPath = new NavMeshPath();
        nextJump = Random.Range(jumpGap.x, jumpGap.y);
        if (flickerDistance > 0f)
        {
            Lantern lantern = FindAnyObjectByType<Lantern>();
            foreach (Light light in FindObjectsByType<Light>())
                if (light.type != LightType.Directional && (lantern == null || !light.transform.IsChildOf(lantern.transform))) lights.Add(light);
        }
    }

    void OnDestroy()
    {
        if (look != null) Destroy(look);
        if (dreadLook != null) Destroy(dreadLook);
    }

    void Update()
    {
        Camera view = Camera.main;
        if (view == null || source == null || player == null) return;
        Transform head = view.transform;

        // Dispelling its source drives it off, fading away: for good, or until its source forms again somewhere
        if (source.Dispelled)
        {
            gone = Mathf.MoveTowards(gone, 1f, Time.deltaTime);
            LayOut(head, 1f - gone);
            if (!Returns)
            {
                if (gone >= 1f) gameObject.SetActive(false);
                return;
            }
            if (banishedUntil < 0f) banishedUntil = Time.time + Random.Range(banishedTime.x, banishedTime.y);
            if (gone >= 1f && body != null && body.enabled) Show(false);
            if (Time.time >= banishedUntil) Return(head);
            return;
        }

        // Switched off, it keeps out of the way until switched back on; its orb still appears once the painting falls
        if (!TestSwitches.SpiritAppears)
        {
            if (!awake && releasedBy != null && releasedBy.Fallen && !source.gameObject.activeSelf) source.gameObject.SetActive(true);
            Show(false);
            LayOut(head, 0f);
            return;
        }
        if (awake && !away && body != null && !body.enabled) Show(true);

        // It sets out once the player has left the start, or once the painting has fallen
        if (!awake)
        {
            if (releasedBy != null)
            {
                if (releasedBy.Fallen && !releasing) StartCoroutine(Release());
            }
            else
            {
                Vector3 fromStart = head.position - player.SpawnPoint;
                if (new Vector2(fromStart.x, fromStart.z).magnitude > wakeDistance)
                {
                    awake = true;
                    Show(true);
                    huntUntil = Time.time + Random.Range(huntTime.x, huntTime.y);
                }
            }
        }

        // Between hunts it's gone from the level, back at its source, until it comes again
        if (awake && !caught && Waves)
        {
            // Back once the quiet stretch is over, or at once if the player goes for its orb meanwhile
            bool guarding = away && guardDistance > 0f && Flat(head.position - source.Middle).magnitude < guardDistance;
            if (away && (Time.time >= quietUntil || guarding))
            {
                away = false;
                GoHome();
                Show(TestSwitches.SpiritAppears);
                if (guarding) restUntil = Time.time + guardPause;
                huntUntil = Time.time + Random.Range(huntTime.x, huntTime.y);
            }
            else if (!away && Time.time >= huntUntil && !InCamera()) GoAway();
        }

        if (awake && !caught && !away && Time.time >= restUntil)
        {
            // A lens fogged from being held up too long doesn't hold it still
            bool seen = InCamera() && !LensStrain.Blinded;
            if (jumps) Stalk(head, seen);
            else if (!seen) Drift(head);
            // Touching it catches the player, frozen or not
            Vector3 across = head.position - transform.position;
            if (new Vector2(across.x, across.z).magnitude < catchDistance) StartCoroutine(Catch());
        }
        LayOut(head, awake && !caught && !away ? 1f : 0f);
    }

    // Its orb forms again somewhere out of sight and away from the player, and it comes back from there after a moment
    void Return(Transform head)
    {
        Vector3 at = source.transform.position;
        if (reformSpots != null && reformSpots.Length > 0)
        {
            int count = 0;
            bool found = false;
            foreach (Transform spot in reformSpots)
            {
                if (spot == null || Flat(spot.position - head.position).magnitude < 6f || SpectralCamera.Sees(spot.position + Vector3.up * 1.3f, 40f)) continue;
                if (Random.Range(0, ++count) == 0)
                {
                    at = spot.position;
                    found = true;
                }
            }
            // Nowhere fits right now; tried again next frame
            if (!found) return;
        }
        source.Reform(at);
        banishedUntil = -1f;
        gone = 0f;
        away = false;
        wasSeen = false;
        rattled = null;
        GoHome();
        Show(TestSwitches.SpiritAppears);
        restUntil = Time.time + restTime * 3f;
        huntUntil = Time.time + Random.Range(huntTime.x, huntTime.y);
    }

    // Whether any part of its body is in the camera's frame, not just its middle, which drops below the frame once it's close
    bool InCamera() => body != null && body.enabled ? SpectralCamera.Sees(body.bounds, spotDistance) : SpectralCamera.Sees(transform.position, spotDistance);

    // Slips away to wait out a quiet stretch
    void GoAway()
    {
        away = true;
        Show(false);
        GoHome();
        wasSeen = false;
        unseenFor = 0f;
        float bolder = angeredBy != null && angeredBy.Pulled ? anger : 1f;
        quietUntil = Time.time + Random.Range(quietTime.x, quietTime.y) / bolder;
    }

    // Drifts straight at the player, through anything
    void Drift(Transform head)
    {
        Vector3 middle = transform.position;
        hunted += Time.deltaTime;
        float speed = Mathf.Lerp(startSpeed, topSpeed, hunted / Mathf.Max(speedUpTime, 0.001f));
        Vector3 target = head.position + Vector3.down * belowEyes;
        transform.position = Vector3.MoveTowards(middle, target, speed * Time.deltaTime);
        Vector3 facing = Vector3.ProjectOnPlane(head.position - transform.position, Vector3.up);
        if (facing.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 1f - Mathf.Exp(-3f * Time.deltaTime));
    }

    // Never seen moving: just after the camera loses it, and every so often while unseen, it's suddenly further along
    void Stalk(Transform head, bool seen)
    {
        if (seen)
        {
            wasSeen = true;
            unseenFor = 0f;
            return;
        }
        unseenFor += Time.deltaTime;
        if (unseenFor < (wasSeen ? blinkJump : nextJump)) return;
        wasSeen = false;
        unseenFor = 0f;
        float bolder = angeredBy != null && angeredBy.Pulled ? anger : 1f;
        nextJump = Random.Range(jumpGap.x, jumpGap.y) / bolder;
        JumpToward(head, Random.Range(jumpDistance.x, jumpDistance.y) * bolder);
    }

    void JumpToward(Transform head, float distance)
    {
        Vector3 from = transform.position, target = head.position + Vector3.down * belowEyes;
        Route(from, target);
        float total = 0f;
        for (int i = 1; i < route.Count; i++) total += Flat(route[i] - route[i - 1]).magnitude;
        // Stops short in front of the player, and only the jump after that reaches them
        float travel = total <= standOff + 0.05f ? total : Mathf.Min(distance, total - standOff);
        Vector3 to = Along(travel);

        // A shut door in the way rattles, and only swings open on the next jump; a locked one never opens
        DoorsAlong(travel);
        Door door = null;
        float doorAt = 0f;
        foreach (var (d, at) in doorsOnRoute)
            if (d.Shut)
            {
                door = d;
                doorAt = at;
                break;
            }
        if (door != null)
        {
            if (rattled != door || door.Locked)
            {
                door.Rattle();
                rattled = door;
                travel = Mathf.Max(doorAt - 0.6f, 0f);
                to = Along(travel);
            }
            else
            {
                door.Open(from);
                rattled = null;
            }
        }
        // An open door it passes through may slam shut behind it
        foreach (var (d, at) in doorsOnRoute)
            if (d != door && !d.Shut && !d.Locked && at < travel - 0.3f && Random.value < slamChance) d.Slam();

        transform.position = new Vector3(to.x, target.y, to.z);
        Vector3 facing = Flat(head.position - transform.position);
        if (facing.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(facing);
        if (flickerDistance > 0f) StartCoroutine(Flicker(transform.position));
    }

    // The way to the player: along the floor if it can, else straight through everything
    void Route(Vector3 from, Vector3 to)
    {
        route.Clear();
        // Looked for on the floor beneath, which lies about as far below its middle as the eyes are above it
        Vector3 down = Vector3.down * (player.EyeHeight - belowEyes);
        if (followsFloor && NavMesh.SamplePosition(from + down, out NavMeshHit start, 1.5f, NavMesh.AllAreas)
            && NavMesh.SamplePosition(to + down, out NavMeshHit end, 1.5f, NavMesh.AllAreas)
            && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, floorPath)
            && floorPath.status != NavMeshPathStatus.PathInvalid && floorPath.corners.Length > 1)
        {
            route.Add(from);
            for (int i = 1; i < floorPath.corners.Length; i++) route.Add(floorPath.corners[i]);
            // The floor ends a little short of the player, or well short on a partial path; the rest is straight on
            if (Flat(route[route.Count - 1] - to).magnitude > 0.05f) route.Add(to);
            return;
        }
        route.Add(from);
        route.Add(to);
    }

    // The point a given distance along the route, measured across the floor
    Vector3 Along(float distance)
    {
        for (int i = 1; i < route.Count; i++)
        {
            float step = Flat(route[i] - route[i - 1]).magnitude;
            if (distance <= step) return Vector3.Lerp(route[i - 1], route[i], step > 0f ? distance / step : 1f);
            distance -= step;
        }
        return route[route.Count - 1];
    }

    // The doors the route passes through within a distance along it, shut or not, nearest first, with how far along each is
    void DoorsAlong(float within)
    {
        doorsOnRoute.Clear();
        float walked = 0f;
        for (int i = 1; i < route.Count && walked <= within; i++)
        {
            Vector3 ab = Flat(route[i] - route[i - 1]);
            float step = ab.magnitude;
            foreach (Door door in doors)
            {
                if (door == null) continue;
                Vector3 toDoor = Flat(DoorMiddle(door) - route[i - 1]);
                float t = step > 1e-3f ? Mathf.Clamp01(Vector3.Dot(toDoor, ab) / (step * step)) : 0f;
                // An open door's middle has swung aside, so it counts from further off
                if ((toDoor - ab * t).magnitude > (door.Shut ? 0.7f : 1.1f)) continue;
                float along = walked + step * t;
                if (along <= within + 0.7f && !doorsOnRoute.Exists(d => d.door == door)) doorsOnRoute.Add((door, along));
            }
            walked += step;
        }
        doorsOnRoute.Sort((a, b) => a.at.CompareTo(b.at));
    }

    static Vector3 DoorMiddle(Door door)
    {
        Renderer body = door.GetComponentInChildren<Renderer>();
        return body != null ? body.bounds.center : door.transform.position;
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

    // Lights near where it lands stutter for a moment, while the level is fully lit
    IEnumerator Flicker(Vector3 at)
    {
        var near = new List<Light>();
        var was = new List<float>();
        foreach (Light light in lights)
            if (light != null && light.enabled && (light.transform.position - at).sqrMagnitude < flickerDistance * flickerDistance)
            {
                near.Add(light);
                was.Add(light.intensity);
            }
        if (near.Count == 0 || Blackout.Level < 1f) yield break;
        for (int f = 0; f < 6; f++)
        {
            float dim = f % 2 == 0 ? Random.Range(0.05f, 0.4f) : 1f;
            for (int i = 0; i < near.Count; i++) if (near[i] != null) near[i].intensity = was[i] * dim;
            yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
        }
        for (int i = 0; i < near.Count; i++) if (near[i] != null) near[i].intensity = was[i];
    }

    // The painting has fallen: a moment later every light goes out, and when they come back it's loose
    IEnumerator Release()
    {
        releasing = true;
        yield return new WaitForSeconds(releaseDelay);
        Blackout.Fade(false);
        yield return new WaitForSeconds(releaseDark);
        if (source != null && !source.gameObject.activeSelf) source.gameObject.SetActive(true);
        awake = true;
        Show(true);
        restUntil = Time.time + restTime;
        huntUntil = Time.time + Random.Range(huntTime.x, huntTime.y);
        Blackout.Fade(true);
    }

    // Lights out, the orb's dispelling undone, the player back at the start and the spirit at its source; then the lights come back, and it rests a moment
    IEnumerator Catch()
    {
        caught = true;
        Sfx.Play(caughtSound, 1f, 0f);
        LensStrain.Clear();
        if (face != null) yield return Lunge();
        Blackout.Fade(false);
        source.Undo();
        yield return new WaitForSeconds(0.35f);
        player.Respawn();
        GoHome();
        hunted = 0f;
        wasSeen = false;
        unseenFor = 0f;
        rattled = null;
        yield return new WaitForSeconds(Mathf.Max(darkTime - 0.35f, 0f));
        Blackout.Fade(true);
        restUntil = Time.time + 0.5f + restTime;
        caught = false;
        // Having caught the player, it leaves them be for a while
        if (Waves) GoAway();
    }

    // Its face, right in front of the eyes, seen without the camera: it rushes in, twitches, and holds there a moment
    IEnumerator Lunge()
    {
        face.gameObject.SetActive(true);
        Rumble(1f, faceTime);
        Vector3 rest = face.localPosition;
        for (float t = 0f; t < faceTime; t += Time.deltaTime)
        {
            float rush = Mathf.Clamp01(t / 0.12f);
            Vector3 twitch = Random.insideUnitSphere * 0.012f;
            face.localPosition = rest + new Vector3(0f, 0f, Mathf.Lerp(0.6f, 0f, rush * rush)) + twitch;
            yield return null;
        }
        face.localPosition = rest;
        face.gameObject.SetActive(false);
    }

    // The face, posed in front of the eyes with its head level with them, hidden until a catch
    Transform CreateFace(Transform head)
    {
        var go = new GameObject("Spirit Face", typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = LayerMask.NameToLayer("Viewfinder");
        go.GetComponent<MeshFilter>().sharedMesh = faceMesh;
        var look = go.GetComponent<MeshRenderer>();
        look.sharedMaterial = faceLook;
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        look.receiveShadows = false;
        Transform t = go.transform;
        t.SetParent(head, false);
        Vector3 size = new(0.92f, 1.12f, 0.92f);
        t.localScale = size;
        // Turned to face the eyes, its head right in front of them
        Quaternion turned = Quaternion.Euler(0f, 180f, 0f);
        t.SetLocalPositionAndRotation(new Vector3(0f, -0.05f, 0.38f) - turned * Vector3.Scale(faceHead, size), turned);
        go.SetActive(false);
        return t;
    }

    // Both controllers buzz at once
    static void Rumble(float amplitude, float seconds)
    {
        if (!UnityEngine.XR.XRSettings.isDeviceActive) return;
        UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand).SendHapticImpulse(0, amplitude, seconds);
        UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand).SendHapticImpulse(0, amplitude, seconds);
    }

    void GoHome()
    {
        if (source != null) transform.position = source.Middle;
    }

    void Show(bool shown)
    {
        if (body != null) body.enabled = shown;
        if (trail != null) trail.enabled = shown;
    }

    // How strongly it shows in the camera, the trail back to its source, the blue at the view's edges and the controllers' shiver, all by how near it is
    void LayOut(Transform head, float presence)
    {
        float distance = Vector3.Distance(head.position, transform.position);
        float near = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(clearDistance, faintDistance, distance));
        // Through walls, only near at hand when set so
        float outline = outlineDistance > 0f ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(outlineDistance * 0.6f, outlineDistance, distance)) : 1f;
        if (look != null)
        {
            look.SetFloat(SilhouetteId, Mathf.Lerp(0.15f, 1.3f, near) * presence * outline);
            look.SetFloat(ImageId, presence);
        }

        // Grows evenly the whole way in, so it's noticed well before it's alarming
        float dreadStrength = Mathf.Clamp01(Mathf.InverseLerp(dreadDistance, catchDistance, distance)) * presence;
        if (dreadLook != null)
        {
            dreadLook.SetFloat(StrengthId, dreadStrength);
            dreadQuad.enabled = dreadStrength > 0.001f;
        }
        Shiver(dreadStrength);
        Sfx.Loop(drone, presence, Mathf.Lerp(0.9f, 1.25f, dreadStrength), presence > 0f ? 2f : 12f);

        if (trail == null || !trail.enabled) return;
        Vector3 from = transform.position, to = source.Middle;
        Vector3 side = Vector3.Cross(to - from, Vector3.up).normalized;
        for (int i = 0; i < trailPoints.Length; i++)
        {
            float t = i / (trailPoints.Length - 1f);
            // A lazy wave along it that dies away at both ends
            float sway = Mathf.Sin(t * Mathf.PI) * (Mathf.Sin(t * 9f - Time.time * 1.3f) * 0.12f + Mathf.Sin(t * 4f + Time.time * 0.7f) * 0.18f);
            trailPoints[i] = Vector3.Lerp(from, to, t) + side * sway + Vector3.up * sway * 0.5f;
        }
        trail.SetPositions(trailPoints);
        float fromSource = Vector3.Distance(head.position, source.Middle);
        trail.widthMultiplier = presence * (trailDistance > 0f ? 1f - Mathf.InverseLerp(trailDistance * 0.7f, trailDistance, fromSource) : 1f);
    }

    // In a headset, the controllers rumble faster and harder as it nears
    void Shiver(float strength)
    {
        if (strength < 0.15f || !UnityEngine.XR.XRSettings.isDeviceActive || Time.time < nextPulse) return;
        nextPulse = Time.time + Mathf.Lerp(0.9f, 0.18f, strength);
        float amplitude = Mathf.Lerp(0.05f, 0.5f, strength);
        UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand).SendHapticImpulse(0, amplitude, 0.06f);
        UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand).SendHapticImpulse(0, amplitude, 0.06f);
    }

    // A quad in front of the eyes whose shader fills each eye's view, drawn just under the black fade
    Renderer CreateDread(Transform head)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Spirit Dread";
        Destroy(quad.GetComponent<Collider>());
        quad.layer = LayerMask.NameToLayer("Viewfinder");
        quad.transform.SetParent(head, false);
        quad.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.06f), Quaternion.identity);
        quad.transform.localScale = Vector3.one * 0.5f;
        MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
        dreadLook = new Material(dread) { renderQueue = 4400 };
        renderer.sharedMaterial = dreadLook;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.enabled = false;
        return renderer;
    }
}
