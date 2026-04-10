using System.Collections.Generic;
using UnityEngine;

public class VaccineMovement : MonoBehaviour
{
    public float speed = 1.4f;
    public float playerDetectionRange = 6f;
    public float trailDetectionRange = 3.5f;
    public float tileStepDistance = 0.7f;
    public int stepsBeforeTurn = 3;
    public float forwardCheckDistance = 0.55f;
    public float turnCheckDistance = 0.28f;
    public float wallCheckRadius = 0.12f;
    public float stuckCheckTime = 0.35f;
    public float stuckMoveThreshold = 0.03f;

    private Vector2 direction;
    private Vector2 previousDirection;
    private Vector2 lastDecisionPosition;
    private Vector2 lastFramePosition;
    private float stuckTimer;
    private Rigidbody2D rb;
    private Transform player;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        FindPlayer();
        PickDirection(forceChange: true);
        lastDecisionPosition = GetCurrentPosition();
        lastFramePosition = GetCurrentPosition();
    }

    void FixedUpdate()
    {
        UpdateStuckState();

        if (player == null)
        {
            FindPlayer();
        }

        List<Vector2> availableDirections = GetAvailableDirections();
        if (availableDirections.Count == 0)
        {
            MoveInCurrentDirection();
            return;
        }

        bool blockedAhead = direction == Vector2.zero || !availableDirections.Contains(direction);
        bool atIntersection = HasPerpendicularChoice(availableDirections);
        bool inTunnel = IsTunnel(availableDirections);
        bool reachedStepGoal = DistanceSinceDecision() >= tileStepDistance * stepsBeforeTurn;

        Transform trailTarget = FindNearestTrail();
        bool chasingTrail = trailTarget != null;
        bool chasingPlayer = !chasingTrail && player != null &&
                             Vector2.Distance(transform.position, player.position) < playerDetectionRange;

        if (blockedAhead || (!inTunnel && atIntersection && (reachedStepGoal || chasingTrail || chasingPlayer)))
        {
            Vector2 nextDirection;

            if (chasingTrail)
            {
                nextDirection = ChooseBestDirection(trailTarget.position, availableDirections, blockedAhead);
            }
            else if (chasingPlayer)
            {
                nextDirection = ChooseBestDirection(player.position, availableDirections, blockedAhead);
            }
            else
            {
                nextDirection = ChooseRoamingDirection(availableDirections, blockedAhead);
            }

            if (nextDirection != Vector2.zero)
            {
                previousDirection = direction;
                direction = nextDirection;
                lastDecisionPosition = GetCurrentPosition();
            }
        }

        if (direction == Vector2.zero)
        {
            direction = availableDirections[0];
        }

        if (rb != null)
        {
            rb.linearVelocity = direction * speed;
            rb.WakeUp();
        }
    }

    void MoveInCurrentDirection()
    {
        if (direction == Vector2.zero)
        {
            direction = Vector2.left;
        }

        if (rb != null)
        {
            rb.linearVelocity = direction * speed;
            rb.WakeUp();
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("wall"))
        {
            if (collision.gameObject.CompareTag("ghost") || collision.gameObject.CompareTag("vaccine"))
            {
                List<Vector2> nonBlockedDirections = GetAvailableDirections();
                Vector2 collisionEscapeDirection = ChooseRoamingDirection(nonBlockedDirections, true);
                if (collisionEscapeDirection != Vector2.zero)
                {
                    previousDirection = direction;
                    direction = collisionEscapeDirection;
                    lastDecisionPosition = GetCurrentPosition();
                }

                stuckTimer = 0f;
            }

            return;
        }

        List<Vector2> availableDirections = GetAvailableDirections();
        Vector2 nextDirection = ChooseRoamingDirection(availableDirections, true);
        if (nextDirection != Vector2.zero)
        {
            previousDirection = direction;
            direction = nextDirection;
            lastDecisionPosition = GetCurrentPosition();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("trail"))
        {
            Destroy(other.gameObject);
        }
    }

    void FindPlayer()
    {
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null && playerObject.activeInHierarchy)
        {
            player = playerObject.transform;
            return;
        }

        GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
        if (taggedPlayer != null && taggedPlayer.activeInHierarchy)
        {
            player = taggedPlayer.transform;
        }
    }

    void PickDirection(bool forceChange)
    {
        List<Vector2> availableDirections = GetAvailableDirections();
        direction = ChooseRoamingDirection(availableDirections, forceChange);

        if (direction == Vector2.zero && availableDirections.Count > 0)
        {
            direction = availableDirections[0];
        }
    }

    List<Vector2> GetAvailableDirections()
    {
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        List<Vector2> availableDirections = new List<Vector2>();

        foreach (Vector2 testDirection in directions)
        {
            if (!IsWallAhead(testDirection, GetCheckDistanceForDirection(testDirection)))
            {
                availableDirections.Add(testDirection);
            }
        }

        return availableDirections;
    }

    float GetCheckDistanceForDirection(Vector2 testDirection)
    {
        if (direction == Vector2.zero)
        {
            return forwardCheckDistance;
        }

        if (testDirection == direction || testDirection == -direction)
        {
            return forwardCheckDistance;
        }

        return turnCheckDistance;
    }

    bool IsWallAhead(Vector2 testDirection, float checkDistance)
    {
        Vector2 checkPoint = GetCurrentPosition() + (testDirection * checkDistance);
        Collider2D hit = Physics2D.OverlapCircle(checkPoint, wallCheckRadius);
        return hit != null && hit.CompareTag("wall");
    }

    bool HasPerpendicularChoice(List<Vector2> availableDirections)
    {
        if (direction == Vector2.zero)
        {
            return availableDirections.Count > 1;
        }

        foreach (Vector2 candidate in availableDirections)
        {
            if (candidate != direction && candidate != -direction)
            {
                return true;
            }
        }

        return false;
    }

    bool IsTunnel(List<Vector2> availableDirections)
    {
        if (direction == Vector2.zero || availableDirections.Count != 2)
        {
            return false;
        }

        return availableDirections.Contains(direction) && availableDirections.Contains(-direction);
    }

    Vector2 ChooseBestDirection(Vector3 targetPosition, List<Vector2> availableDirections, bool forceChange)
    {
        if (availableDirections.Count == 0)
        {
            return Vector2.zero;
        }

        Vector2 toTarget = ((Vector2)targetPosition - GetCurrentPosition()).normalized;
        Vector2 bestDirection = Vector2.zero;
        float bestScore = float.NegativeInfinity;

        foreach (Vector2 candidate in availableDirections)
        {
            if (forceChange && candidate == -direction && availableDirections.Count > 1)
            {
                continue;
            }

            float score = Vector2.Dot(candidate, toTarget);

            if (candidate == direction)
            {
                score += 0.2f;
            }

            if (candidate == previousDirection)
            {
                score += 0.05f;
            }

            if (candidate == -direction)
            {
                score -= 0.4f;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestDirection = candidate;
            }
        }

        if (bestDirection == Vector2.zero)
        {
            bestDirection = ChooseRoamingDirection(availableDirections, forceChange);
        }

        return bestDirection;
    }

    Vector2 ChooseRoamingDirection(List<Vector2> availableDirections, bool forceChange)
    {
        if (availableDirections.Count == 0)
        {
            return Vector2.zero;
        }

        List<Vector2> forwardChoices = new List<Vector2>();
        List<Vector2> perpendicularChoices = new List<Vector2>();
        List<Vector2> reverseChoices = new List<Vector2>();

        foreach (Vector2 candidate in availableDirections)
        {
            if (candidate == direction)
            {
                forwardChoices.Add(candidate);
                continue;
            }

            if (candidate == -direction)
            {
                reverseChoices.Add(candidate);
                continue;
            }

            perpendicularChoices.Add(candidate);
        }

        if (!forceChange && forwardChoices.Count > 0)
        {
            return forwardChoices[Random.Range(0, forwardChoices.Count)];
        }

        if (perpendicularChoices.Count > 0)
        {
            return perpendicularChoices[Random.Range(0, perpendicularChoices.Count)];
        }

        if (forwardChoices.Count > 0)
        {
            return forwardChoices[Random.Range(0, forwardChoices.Count)];
        }

        if (reverseChoices.Count > 0)
        {
            return reverseChoices[0];
        }

        return availableDirections[Random.Range(0, availableDirections.Count)];
    }

    float DistanceSinceDecision()
    {
        return Vector2.Distance(GetCurrentPosition(), lastDecisionPosition);
    }

    void UpdateStuckState()
    {
        Vector2 currentPosition = GetCurrentPosition();
        float movedDistance = Vector2.Distance(currentPosition, lastFramePosition);

        if (movedDistance <= stuckMoveThreshold)
        {
            stuckTimer += Time.fixedDeltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }

        if (stuckTimer >= stuckCheckTime)
        {
            List<Vector2> availableDirections = GetAvailableDirections();
            Vector2 nextDirection = ChooseRoamingDirection(availableDirections, true);
            if (nextDirection != Vector2.zero)
            {
                previousDirection = direction;
                direction = nextDirection;
                lastDecisionPosition = currentPosition;
            }

            stuckTimer = 0f;
        }

        lastFramePosition = currentPosition;
    }

    Vector2 GetCurrentPosition()
    {
        return rb != null ? rb.position : (Vector2)transform.position;
    }

    Transform FindNearestTrail()
    {
        GameObject[] trails = GameObject.FindGameObjectsWithTag("trail");
        Transform closestTrail = null;
        float closestDistance = trailDetectionRange;

        foreach (GameObject trail in trails)
        {
            float distance = Vector2.Distance(transform.position, trail.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestTrail = trail.transform;
            }
        }

        return closestTrail;
    }
}
