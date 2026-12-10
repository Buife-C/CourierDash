using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>The states the enemy can be in.</summary>
public enum EnemyState
{
    Dormant,      // powered down, waiting to be woken
    Patrol,       // walking between waypoints
    Alert,        // has spotted something: stops, stares, detection meter fills
    Investigate,  // walks to a noise or the last place the player was seen
    Chase,        // fully detected the player and runs after them
    Catch         // reached the player: the attack / game over
}

/// <summary>
/// Milestone 3: enum-based finite state machine for the enemy (the failed military project).
///
///  Dormant     -> Patrol       when WakeUp() is called (entrance trigger, or a bottle noise)
///  Patrol      -> Alert        when the player is inside the vision cone with a clear line of sight
///  Alert       -> Chase        when the detection meter fills up (faster when the player is close)
///  Alert       -> Investigate  when the player hides and the meter drains to zero
///  Chase       -> Catch        when it reaches the player
///  Chase       -> Investigate  when sight of the player has been lost for a few seconds
///  Investigate -> Patrol       after reaching the spot and looking around
///  Patrol / Investigate -> Investigate  when a bottle noise is heard
///
/// Telegraphing: the eye changes colour per state, a ? or ! icon floats above it,
/// Detection01 drives the on-screen detection meter, and gizmos draw the cone.
/// Off-mesh links (NavMesh Link) are crossed with a jump arc.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Leave empty to find the player automatically.")]
    [SerializeField] private Transform player;

    [Header("Dormant / wake up")]
    [Tooltip("Start powered down and wait for WakeUp().")]
    [SerializeField] private bool startDormant = true;
    [Tooltip("Seconds it takes to power up before patrolling.")]
    [SerializeField] private float wakeUpTime = 1.5f;
    [Tooltip("Can a bottle noise wake it up?")]
    [SerializeField] private bool wakeOnNoise = true;

    [Header("Patrol")]
    [SerializeField] private Transform[] waypoints;
    [Tooltip("Which waypoint it walks to first (e.g. the one nearest the dead drop).")]
    [SerializeField] private int startWaypoint = 0;
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float waitAtWaypoint = 1.5f;

    [Header("Alert (detection meter)")]
    [Tooltip("Seconds to fill the meter when the player is at the edge of its sight.")]
    [SerializeField] private float alertTimeFar = 1.2f;
    [Tooltip("Seconds to fill the meter when the player is right next to it.")]
    [SerializeField] private float alertTimeNear = 0.3f;
    [Tooltip("How fast the meter empties when it can't see the player (per second).")]
    [SerializeField] private float detectionDrainRate = 0.5f;
    [SerializeField] private float alertTurnSpeed = 6f;

    [Header("Chase")]
    [SerializeField] private float chaseSpeed = 4.5f;
    [Tooltip("How often the chase destination is refreshed, in seconds.")]
    [SerializeField] private float repathInterval = 0.2f;
    [Tooltip("How long it keeps chasing after losing sight of the player.")]
    [SerializeField] private float loseSightTime = 3f;
    [Tooltip("Close enough to catch the player.")]
    [SerializeField] private float catchDistance = 1.3f;

    [Header("Investigate")]
    [SerializeField] private float investigateSpeed = 2.5f;
    [Tooltip("How long it looks around once it reaches the spot.")]
    [SerializeField] private float investigateWait = 3f;
    [Tooltip("Lets the enemy hear bottles. Found automatically if it's on this object.")]
    [SerializeField] private NoiseListener noiseListener;

    [Header("Off-mesh link jump")]
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float jumpDuration = 0.6f;

    [Header("Vision")]
    [SerializeField] private float viewDistance = 12f;
    [Range(10f, 180f)]
    [Tooltip("Full width of the vision cone, in degrees.")]
    [SerializeField] private float viewAngle = 90f;
    [SerializeField] private float eyeHeight = 1.6f;
    [SerializeField] private float standingTargetHeight = 1.4f;
    [SerializeField] private float crouchedTargetHeight = 0.5f;
    [Range(0.1f, 1f)]
    [Tooltip("A crouching player is only seen from this fraction of the view distance.")]
    [SerializeField] private float crouchViewMultiplier = 0.5f;
    [Tooltip("What can block the enemy's line of sight (walls, crates...).")]
    [SerializeField] private LayerMask visionBlockers = Physics.DefaultRaycastLayers;

    [Header("Telegraphing (what the player sees)")]
    [Tooltip("The eye / front cube. Its colour changes with the state.")]
    [SerializeField] private Renderer eyeRenderer;
    [Tooltip("A 3D TextMeshPro above the enemy that shows ? or !")]
    [SerializeField] private TMP_Text statusIcon;
    [SerializeField] private Color dormantColor = new Color(0.12f, 0.12f, 0.12f);
    [SerializeField] private Color patrolColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color alertColor = new Color(1f, 0.5f, 0f);
    [SerializeField] private Color chaseColor = new Color(1f, 0.1f, 0.1f);
    [Tooltip("How strongly the eye glows (works with Bloom).")]
    [SerializeField] private float eyeGlow = 3f;

    [Header("Events (sounds, flashes, win/loss...)")]
    public UnityEvent onWake;
    public UnityEvent onAlerted;
    public UnityEvent onSpotted;
    public UnityEvent onLostPlayer;
    public UnityEvent onCaught;

    public EnemyState State { get; private set; } = EnemyState.Dormant;

    /// <summary>0 = hasn't noticed the player, 1 = fully detected. Read by DetectionMeterUI.</summary>
    public float Detection01 { get; private set; }

    private NavMeshAgent agent;
    private PlayerController playerController;
    private Material eyeMaterial;

    private bool waking;
    private float wakeTimer;

    private int waypointIndex;
    private bool waiting;
    private float waitTimer;

    private float repathTimer;
    private float timeSinceSeen;
    private Vector3 lastKnownPosition;

    private Vector3 investigatePoint;
    private bool arrivedAtInvestigatePoint;
    private float investigateTimer;

    private bool jumping;
    private float lastSeenDistance;
    private float lastSeenRange = 1f;

    // ---------- Setup ----------

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.autoTraverseOffMeshLink = false;   // we cross links ourselves, with a jump arc

        if (player == null)
        {
            PlayerController found = FindAnyObjectByType<PlayerController>();
            if (found != null) player = found.transform;
            else Debug.LogError($"{name}: No player assigned and no PlayerController found.");
        }
        if (player != null) playerController = player.GetComponent<PlayerController>();

        if (noiseListener == null) noiseListener = GetComponent<NoiseListener>();
        if (eyeRenderer != null) eyeMaterial = eyeRenderer.material;   // our own copy of the material
    }

    private void OnEnable()
    {
        if (noiseListener != null) noiseListener.Heard += HandleNoise;
    }

    private void OnDisable()
    {
        if (noiseListener != null) noiseListener.Heard -= HandleNoise;
    }

    private void Start()
    {
        if (!agent.isOnNavMesh)
        {
            Debug.LogError($"{name}: The enemy is not on the NavMesh. Move it onto the blue area and rebake.");
            enabled = false;
            return;
        }

        waypointIndex = (waypoints != null && waypoints.Length > 0)
            ? Mathf.Clamp(startWaypoint, 0, waypoints.Length - 1) : 0;

        ChangeState(startDormant ? EnemyState.Dormant : EnemyState.Patrol);
    }

    // ---------- Main loop ----------

    private void Update()
    {
        if (agent.isOnOffMeshLink && !jumping) StartCoroutine(JumpAcrossLink());
        if (jumping) return;

        bool active = State != EnemyState.Dormant && State != EnemyState.Catch;
        bool seesPlayer = active && CanSeePlayer();

        switch (State)
        {
            case EnemyState.Dormant:
                UpdateDormant();
                break;

            case EnemyState.Patrol:
                if (seesPlayer) { ChangeState(EnemyState.Alert); break; }
                DrainDetection();
                UpdatePatrol();
                break;

            case EnemyState.Alert:
                UpdateAlert(seesPlayer);
                break;

            case EnemyState.Investigate:
                if (seesPlayer) { ChangeState(EnemyState.Alert); break; }
                DrainDetection();
                UpdateInvestigate();
                break;

            case EnemyState.Chase:
                UpdateChase(seesPlayer);
                break;

            case EnemyState.Catch:
                break;   // game over: GameManager takes it from here
        }
    }

    private void LateUpdate()
    {
        // Keep the ? / ! icon facing the camera.
        if (statusIcon != null && Camera.main != null)
            statusIcon.transform.rotation = Camera.main.transform.rotation;
    }

    // ---------- Public ----------

    /// <summary>Powers the enemy up. Called by EnemyWakeTrigger (or a bottle noise).</summary>
    public void WakeUp()
    {
        if (State != EnemyState.Dormant || waking) return;

        waking = true;
        wakeTimer = wakeUpTime;
        SetTelegraph(patrolColor, "?");
        onWake.Invoke();
    }

    // ---------- State changes ----------

    private void ChangeState(EnemyState newState)
    {
        EnemyState previous = State;
        State = newState;

        switch (newState)
        {
            case EnemyState.Dormant:
                agent.isStopped = true;
                Detection01 = 0f;
                SetTelegraph(dormantColor, "");
                break;

            case EnemyState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                GoToWaypoint(waypointIndex);
                SetTelegraph(patrolColor, "");
                break;

            case EnemyState.Alert:
                agent.isStopped = true;               // stop and stare
                if (player != null) lastKnownPosition = player.position;
                SetTelegraph(alertColor, "?");
                onAlerted.Invoke();
                break;

            case EnemyState.Investigate:
                agent.isStopped = false;
                agent.speed = investigateSpeed;
                arrivedAtInvestigatePoint = false;
                agent.SetDestination(investigatePoint);
                SetTelegraph(alertColor, "?");
                break;

            case EnemyState.Chase:
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                Detection01 = 1f;
                timeSinceSeen = 0f;
                repathTimer = 0f;
                SetTelegraph(chaseColor, "!");
                if (previous != EnemyState.Chase) onSpotted.Invoke();
                break;

            case EnemyState.Catch:
                agent.isStopped = true;
                agent.ResetPath();
                SetTelegraph(chaseColor, "!");
                onCaught.Invoke();
                break;
        }
    }

    // ---------- State behaviour ----------

    private void UpdateDormant()
    {
        if (!waking) return;

        wakeTimer -= Time.deltaTime;
        if (wakeTimer <= 0f)
        {
            waking = false;
            ChangeState(EnemyState.Patrol);
        }
    }

    private void UpdatePatrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (agent.pathPending) return;

        if (!waiting && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            waiting = true;
            waitTimer = waitAtWaypoint;
        }

        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
                GoToWaypoint(waypointIndex);
            }
        }
    }

    private void GoToWaypoint(int index)
    {
        waiting = false;
        if (waypoints == null || waypoints.Length == 0) return;

        index %= waypoints.Length;
        if (waypoints[index] != null)
            agent.SetDestination(waypoints[index].position);
    }

    private void UpdateAlert(bool seesPlayer)
    {
        if (seesPlayer)
        {
            lastKnownPosition = player.position;
            FaceTowards(player.position);

            // Closer player = meter fills faster.
            float closeness = Mathf.Clamp01(lastSeenDistance / Mathf.Max(lastSeenRange, 0.01f));
            float fillTime = Mathf.Lerp(alertTimeNear, alertTimeFar, closeness);
            Detection01 = Mathf.Min(1f, Detection01 + Time.deltaTime / fillTime);

            if (Detection01 >= 1f || FlatDistanceToPlayer() <= catchDistance)
                ChangeState(EnemyState.Chase);
        }
        else
        {
            DrainDetection();
            if (Detection01 <= 0f)
            {
                // Lost them before being sure: go and check where they were.
                SetInvestigatePoint(lastKnownPosition);
                ChangeState(EnemyState.Investigate);
            }
        }
    }

    private void UpdateChase(bool seesPlayer)
    {
        if (player == null) return;

        if (seesPlayer)
        {
            timeSinceSeen = 0f;
            lastKnownPosition = player.position;
        }
        else
        {
            timeSinceSeen += Time.deltaTime;
        }

        // Refresh the destination a few times a second instead of every frame.
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            agent.SetDestination(seesPlayer ? player.position : lastKnownPosition);
            repathTimer = repathInterval;
        }

        if (seesPlayer && FlatDistanceToPlayer() <= catchDistance)
        {
            ChangeState(EnemyState.Catch);
            return;
        }

        if (timeSinceSeen >= loseSightTime)
        {
            SetInvestigatePoint(lastKnownPosition);
            onLostPlayer.Invoke();
            ChangeState(EnemyState.Investigate);   // meter stays high and drains while it searches
        }
    }

    private void UpdateInvestigate()
    {
        if (agent.pathPending) return;

        if (!arrivedAtInvestigatePoint && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            arrivedAtInvestigatePoint = true;
            investigateTimer = investigateWait;
        }

        if (arrivedAtInvestigatePoint)
        {
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);   // slowly look around
            investigateTimer -= Time.deltaTime;
            if (investigateTimer <= 0f) ChangeState(EnemyState.Patrol);
        }
    }

    private void HandleNoise(Vector3 position)
    {
        if (State == EnemyState.Dormant)
        {
            if (wakeOnNoise) WakeUp();
            return;
        }

        // Already focused on the player, or the game is over.
        if (State == EnemyState.Chase || State == EnemyState.Alert || State == EnemyState.Catch) return;

        if (!SetInvestigatePoint(position)) return;
        ChangeState(EnemyState.Investigate);
    }

    // ---------- Helpers ----------

    private bool SetInvestigatePoint(Vector3 position)
    {
        // Snap the point onto the NavMesh so the agent can reach it.
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            investigatePoint = hit.position;
            return true;
        }
        investigatePoint = transform.position;
        return false;
    }

    private void DrainDetection()
    {
        Detection01 = Mathf.Max(0f, Detection01 - detectionDrainRate * Time.deltaTime);
    }

    private float FlatDistanceToPlayer()
    {
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        return flat.magnitude;
    }

    private void FaceTowards(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir),
                                              1f - Mathf.Exp(-alertTurnSpeed * Time.deltaTime));
    }

    private void SetTelegraph(Color color, string icon)
    {
        if (eyeMaterial != null)
        {
            if (eyeMaterial.HasProperty("_BaseColor")) eyeMaterial.SetColor("_BaseColor", color);
            if (eyeMaterial.HasProperty("_Color")) eyeMaterial.SetColor("_Color", color);
            if (eyeMaterial.HasProperty("_EmissionColor"))
            {
                eyeMaterial.EnableKeyword("_EMISSION");
                Color glow = State == EnemyState.Dormant && !waking ? Color.black : color * eyeGlow;
                eyeMaterial.SetColor("_EmissionColor", glow);
            }
        }

        if (statusIcon != null)
        {
            statusIcon.text = icon;
            statusIcon.color = color;
        }
    }

    // Crosses a NavMesh Link with a parabola instead of sliding straight across.
    private IEnumerator JumpAcrossLink()
    {
        jumping = true;

        OffMeshLinkData data = agent.currentOffMeshLinkData;
        Vector3 start = transform.position;
        Vector3 end = data.endPos + Vector3.up * agent.baseOffset;

        Vector3 flatDir = end - start;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flatDir);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / jumpDuration;
            float height = jumpHeight * 4f * t * (1f - t);   // 0 at the ends, jumpHeight in the middle
            transform.position = Vector3.Lerp(start, end, t) + Vector3.up * height;
            yield return null;
        }

        agent.CompleteOffMeshLink();
        jumping = false;
    }

    // ---------- Vision ----------

    private bool CanSeePlayer()
    {
        if (player == null) return false;

        bool crouched = playerController != null && playerController.IsCrouching;
        float range = viewDistance * (crouched ? crouchViewMultiplier : 1f);

        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * (crouched ? crouchedTargetHeight : standingTargetHeight);

        Vector3 toTarget = target - eye;
        float distance = toTarget.magnitude;
        if (distance > range || distance < 0.01f) return false;

        // 1. Is the player inside the vision cone? (angle on the flat ground plane)
        Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
        if (Vector3.Angle(transform.forward, flatToTarget) > viewAngle * 0.5f) return false;

        // 2. Is there a clear line of sight? The first thing the ray hits must be the player.
        if (Physics.Raycast(eye, toTarget / distance, out RaycastHit hit, distance,
                            visionBlockers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<PlayerController>() != null)
            {
                lastSeenDistance = distance;
                lastSeenRange = range;
                return true;
            }
        }

        return false;
    }

    // ---------- Debug drawing ----------

    private void OnDrawGizmos()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;

        Gizmos.color = State == EnemyState.Chase || State == EnemyState.Catch ? Color.red
                     : State == EnemyState.Alert || State == EnemyState.Investigate ? new Color(1f, 0.6f, 0f)
                     : State == EnemyState.Dormant ? Color.gray
                     : Color.yellow;

        float half = viewAngle * 0.5f;
        Vector3 previous = eye + Quaternion.Euler(0f, -half, 0f) * transform.forward * viewDistance;
        Gizmos.DrawLine(eye, previous);

        const int segments = 16;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -half + viewAngle * i / segments;
            Vector3 point = eye + Quaternion.Euler(0f, angle, 0f) * transform.forward * viewDistance;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
        Gizmos.DrawLine(eye, previous);

        if (waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawSphere(waypoints[i].position, 0.2f);

                Transform next = waypoints[(i + 1) % waypoints.Length];
                if (next != null) Gizmos.DrawLine(waypoints[i].position, next.position);
            }
        }
    }
}