using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.AI; // Required for NavMeshAgent

[DefaultExecutionOrder(100)]
public class CrawlerAI : MonoBehaviour
{
    [SerializeField] private VisionSensor visionSensor;
    [SerializeField] private NavMeshAgent agent;       // Reference to the NavMeshAgent

    [SerializeField] private float rotationSpeed = 5.0f;
    [SerializeField] private float aggroRange = 10.0f;
    [SerializeField, Min(0.1f)] private float lostTargetTimeout = 3.0f;
    [SerializeField, Tooltip("Give up after Lost Target Timeout without seeing the player; search their last seen position first.")]
    private bool giveUpWithoutSight;

    [SerializeField] private List<Transform> patrolNodes;
    [SerializeField] private float timeBeforeIdle = 5.0f;
    [SerializeField, Min(0f), Tooltip("Scales the wait set on each PatrolNode. 0.1 turns a five-second pause into half a second.")]
    private float patrolWaitMultiplier = 1f;
    [SerializeField, Tooltip("Visit every patrol node once per round, without immediately revisiting the last node.")]
    private bool visitAllPatrolNodes;
    //[SerializeField] private FMODUnity.StudioEventEmitter walkEmitter;

    private bool playerInAggroRange = false;
    private bool huntMode = false;
    private bool playerHuntingEnabled = true;
    private Transform currentDestination = null;
    private bool isWaiting = false;
    private float timeOutsideWalkableZone = 0f;
    private float timeWithoutSight;
    private Vector3 lastSeenPosition;
    private Transform lastPatrolNode;
    private readonly List<Transform> patrolRound = new();

    void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            agent.updateRotation = false; 
            agent.updateUpAxis = false;    
        }
    }

    public void SetPlayerHuntingEnabled(bool value)
    {
        playerHuntingEnabled = value;

        StopAllCoroutines();

        huntMode = false;
        playerInAggroRange = false;
        currentDestination = null;
        isWaiting = false;
        timeOutsideWalkableZone = 0f;
        timeWithoutSight = 0f;

        if (agent != null &&
            agent.isActiveAndEnabled &&
            agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = false;
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0f || agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
    {
        return;
    }

        bool playerDetected =
            playerHuntingEnabled &&
            visionSensor != null &&
            visionSensor.IsPlayerDetected;

        Transform targetPlayer =
            visionSensor != null
                ? visionSensor.DetectedPlayer
                : null;

        if (playerDetected && targetPlayer != null)
        {
            if (!huntMode)
            {
                StopAllCoroutines();

                isWaiting = false;
                currentDestination = null;
                huntMode = true;
                timeOutsideWalkableZone = 0f;
            }
            lastSeenPosition = targetPlayer.position;
            timeWithoutSight = 0f;
        }

        if (playerHuntingEnabled && huntMode && targetPlayer != null)
        {
            HuntPlayer(targetPlayer);
        }
        else
        {
            Patrol();
        }

        // Handle continuous footstep/walk audio based on movement
        //HandleWalkAudio();
    }

    public void Patrol()
    {
        if (agent == null || isWaiting) return;

        if (currentDestination == null)
        {
            currentDestination = PickRandomNode();

            if (currentDestination == null)
            {
                agent.isStopped = true;
                return;
            }

            agent.isStopped = false;
            agent.SetDestination(currentDestination.position);
        }

        if (currentDestination != null)
        {
            MoveTo(currentDestination);

            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                StartCoroutine(WaitAndClearDestination());
            }
        }
    }

    private IEnumerator WaitAndClearDestination()
    {
        isWaiting = true;
        agent.isStopped = true; 
        lastPatrolNode = currentDestination;

        float waitTime = 2f;
        if (currentDestination != null && currentDestination.TryGetComponent<PatrolNode>(out var node))
        {
            waitTime = node.waitTime;
        }

        yield return new WaitForSeconds(Mathf.Max(0f, waitTime * patrolWaitMultiplier));

        currentDestination = null;
        isWaiting = false;
    }

    public Transform PickRandomNode()
    {
        if (patrolNodes == null || patrolNodes.Count == 0) return null;
        List<Transform> nodes = patrolNodes;
        if (visitAllPatrolNodes)
        {
            if (patrolRound.Count == 0)
                foreach (Transform node in patrolNodes)
                    if (node != null && !patrolRound.Contains(node))
                        patrolRound.Add(node);
            nodes = patrolRound;
        }

        var choices = new List<Transform>();
        foreach (Transform node in nodes)
            if (node != null && (!visitAllPatrolNodes || node != lastPatrolNode || nodes.Count == 1))
                choices.Add(node);
        if (choices.Count == 0) return null;

        Transform next = choices[Random.Range(0, choices.Count)];
        if (visitAllPatrolNodes) patrolRound.Remove(next);
        return next;
    }

    public void HuntPlayer(Transform targetPlayer)
    {
        if (giveUpWithoutSight)
        {
            bool visible = visionSensor != null && visionSensor.IsPlayerDetected;
            timeWithoutSight = visible ? 0f : timeWithoutSight + Time.deltaTime;
            if (visible) lastSeenPosition = targetPlayer.position;
            if (!visible && timeWithoutSight >= lostTargetTimeout)
            {
                ReturnToPatrol();
                return;
            }
        }

        // Check if player is physically off the NavMesh or if the path is entirely invalid
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        bool isPlayerOffMesh = !NavMesh.SamplePosition(targetPlayer.position, out _, 1f, filter);
        bool isPathInvalid = agent.pathStatus == NavMeshPathStatus.PathInvalid;

        if (isPlayerOffMesh || isPathInvalid || !PlayerInAggro(targetPlayer))
        {
            timeOutsideWalkableZone += Time.deltaTime;

            // If the player stays outside the walkable zone longer than the timeout, give up pursuit
            if (timeOutsideWalkableZone >= lostTargetTimeout)
            {
                ReturnToPatrol();
                return;
            }
        }
        else
        {
            // Reset timer if the player is safely back inside the walkable bounds / reachable
            timeOutsideWalkableZone = 0f;
        }

        // Continue pursuing
        agent.isStopped = false;
        Vector3 destination = giveUpWithoutSight ? lastSeenPosition : targetPlayer.position;
        agent.SetDestination(destination);
        RotateTowards(destination);
    }

    private void ReturnToPatrol()
    {
        huntMode = false;
        playerInAggroRange = false;
        timeOutsideWalkableZone = 0f;
        timeWithoutSight = 0f;
        currentDestination = null;
        isWaiting = false;
        agent.ResetPath();
        agent.isStopped = false;
    }

    public bool PlayerInAggro(Transform targetPlayer)
    {
        if (targetPlayer == null) return false;

        float distance = Vector2.Distance(transform.position, targetPlayer.position);

        if (distance <= aggroRange && !playerInAggroRange)
        {
            playerInAggroRange = true;
            return true;
        }
        else if (distance > aggroRange && playerInAggroRange)
        {
            playerInAggroRange = false;
            return false;
        }

        return playerInAggroRange;
    }

    public void MoveTo(Transform target)
    {
        if (agent == null || target == null) return;
        RotateTowards(target.position);
    }

    private void RotateTowards(Vector3 destination)
    {
        Vector2 moveDir = agent.velocity.sqrMagnitude > 0.01f ? (Vector2)agent.velocity.normalized : ((Vector2)(destination - transform.position)).normalized;

        if (moveDir != Vector2.zero)
        {
            float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg + 90f;
            Quaternion targetRotation = Quaternion.Euler(0, 0, angle);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    /*private void HandleWalkAudio()
    {
        if (walkEmitter == null || agent == null) return;

        // Check if the agent is actively moving (not stopped and has physical velocity)
        bool isMoving = !agent.isStopped && agent.velocity.sqrMagnitude > 0.01f;

        if (isMoving)
        {
            if (!walkEmitter.IsPlaying())
            {
                walkEmitter.Play();
            }
        }
        else
        {
            if (walkEmitter.IsPlaying())
            {
                walkEmitter.Stop();
            }
        }
    }*/

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
    }
}
