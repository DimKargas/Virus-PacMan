using System.Collections.Generic;
using UnityEngine;

public class GhostMovement : MonoBehaviour
{
    public float speed = 1.7f;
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

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        PickDirection(forceChange: true);
        lastDecisionPosition = GetCurrentPosition();
        lastFramePosition = GetCurrentPosition();
    }

    void FixedUpdate()
    {
        UpdateStuckState();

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

        if (blockedAhead)
        {
            PickDirection(forceChange: true);
        }
        else if (!inTunnel && atIntersection && reachedStepGoal)
        {
            PickDirection(forceChange: false);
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
        if (collision.gameObject.CompareTag("wall"))
        {
            PickDirection(forceChange: true);
            return;
        }

        if (collision.gameObject.CompareTag("ghost") || collision.gameObject.CompareTag("vaccine"))
        {
            PickDirection(forceChange: true);
            stuckTimer = 0f;
        }
    }

    void PickDirection(bool forceChange)
    {
        List<Vector2> availableDirections = GetAvailableDirections();
        Vector2 nextDirection = ChooseDirection(availableDirections, forceChange);

        if (nextDirection != Vector2.zero)
        {
            previousDirection = direction;
            direction = nextDirection;
            lastDecisionPosition = GetCurrentPosition();
        }
    }

    Vector2 ChooseDirection(List<Vector2> availableDirections, bool forceChange)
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
            PickDirection(forceChange: true);
            stuckTimer = 0f;
        }

        lastFramePosition = currentPosition;
    }

    Vector2 GetCurrentPosition()
    {
        return rb != null ? rb.position : (Vector2)transform.position;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        float dist = Vector2.Distance(transform.position, other.transform.position);

        if (CompareTag("ghost") && other.CompareTag("trail") && dist < 0.5f)
        {
            Destroy(gameObject);
        }

        if (CompareTag("vaccine") && other.CompareTag("trail") && dist < 0.5f)
        {
            Destroy(other.gameObject);
        }
    }
}
