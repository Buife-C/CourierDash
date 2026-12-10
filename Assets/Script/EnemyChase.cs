using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Lab 9: the simplest NavMesh AI. The agent always heads for the player by
/// calling agent.SetDestination() with the player's position.
/// (Lab 10 replaces this with the EnemyAI state machine.)
///
/// Put this on a Capsule that has a NavMeshAgent. Leave Target empty to find the player automatically.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyChase : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("How often the destination is refreshed, in seconds. 0 = every frame.")]
    [SerializeField] private float repathInterval = 0.2f;

    private NavMeshAgent agent;
    private float timer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (target == null)
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null) target = player.transform;
            else Debug.LogError($"{name}: No target assigned and no PlayerController found.");
        }
    }

    private void Update()
    {
        if (target == null || !agent.isOnNavMesh) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            agent.SetDestination(target.position);
            timer = repathInterval;
        }
    }

    private void OnDrawGizmos()
    {
        // Draws the path the agent is following, for debugging.
        if (!Application.isPlaying || agent == null || !agent.hasPath) return;

        Gizmos.color = Color.magenta;
        Vector3[] corners = agent.path.corners;
        for (int i = 0; i < corners.Length - 1; i++)
            Gizmos.DrawLine(corners[i], corners[i + 1]);
    }
}
