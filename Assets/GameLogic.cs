using TMPro;
using UnityEngine;

public class GameLogic : MonoBehaviour
{
    public float explosionRadius = 2f;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI livesText;
    public GameObject gameOverText;
    public GameObject WinText;
    public int lives = 3;
    public GameObject trailPrefab;
    public float trailDuration = 2f;
    public TextMeshProUGUI abilityText;
    public GameObject middleWall;
    public float trailSpawnInterval = 0.3f;

    private int score;
    private bool level2Started;
    private bool canUseExplosion;
    private bool explosionUsed;
    private bool gameEnded;
    private bool isImmune;
    private float trailTimer;
    private float immunityTimer;
    private Vector3 lastTrailPosition;

    void Start()
    {
        if (gameOverText != null)
        {
            gameOverText.SetActive(false);
        }

        if (WinText != null)
        {
            WinText.SetActive(false);
        }

        UpdateLives();
        UpdateScore();
        lastTrailPosition = transform.position;
    }

    void Update()
    {
        if (gameEnded)
        {
            return;
        }

        UpdateAbilityState();
        UpdateImmunity();
        HandleExplosionInput();
        HandleTrailSpawning();
        CheckLevelProgress();
        CheckWin();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("pellet"))
        {
            Destroy(other.gameObject);
            AddScore(1);
            return;
        }

        if (other.CompareTag("goldenpellet"))
        {
            Destroy(other.gameObject);
            AddScore(10);
            return;
        }

        if (other.CompareTag("ghost"))
        {
            Destroy(other.gameObject);
            AddScore(5);
            return;
        }

        if (other.CompareTag("bomb"))
        {
            Explode();
            Destroy(other.gameObject);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("vaccine"))
        {
            if (isImmune)
            {
                return;
            }

            lives--;
            UpdateLives();
            isImmune = true;
            immunityTimer = 1f;

            if (lives <= 0)
            {
                GameOver();
            }

            return;
        }

        if (collision.gameObject.CompareTag("ghost"))
        {
            Destroy(collision.gameObject);
            AddScore(5);
        }
    }

    void UpdateAbilityState()
    {
        if (score >= 80 && !explosionUsed)
        {
            canUseExplosion = true;
        }

        if (score >= 200 && explosionUsed)
        {
            explosionUsed = false;
        }

        if (abilityText == null)
        {
            return;
        }

        abilityText.text = score >= 80 && canUseExplosion && !explosionUsed
            ? "Press SPACE for outbreak"
            : string.Empty;
    }

    void HandleExplosionInput()
    {
        if (!canUseExplosion || explosionUsed || !Input.GetKeyDown(KeyCode.Space))
        {
            return;
        }

        Explode();
        explosionUsed = true;
        canUseExplosion = false;

        if (abilityText != null)
        {
            abilityText.text = string.Empty;
        }
    }

    void UpdateImmunity()
    {
        if (!isImmune)
        {
            return;
        }

        immunityTimer -= Time.deltaTime;
        if (immunityTimer <= 0f)
        {
            immunityTimer = 0f;
            isImmune = false;
        }
    }

    void HandleTrailSpawning()
    {
        trailTimer += Time.deltaTime;

        float distanceFromLastTrail = Vector3.Distance(transform.position, lastTrailPosition);
        bool isMoving = distanceFromLastTrail > 0.05f;

        if (!isMoving || trailTimer < trailSpawnInterval || trailPrefab == null)
        {
            return;
        }

        SpawnTrail();
        trailTimer = 0f;
        lastTrailPosition = transform.position;
    }

    void SpawnTrail()
    {
        GameObject trail = Instantiate(trailPrefab, transform.position, Quaternion.identity);
        float scale = 1f + Mathf.Min(score, 120) * 0.02f;
        trail.transform.localScale = new Vector3(scale, scale, 1f);
        Destroy(trail, trailDuration);
    }

    void Explode()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);

        foreach (Collider2D hit in hits)
        {
            if (hit.CompareTag("ghost"))
            {
                Destroy(hit.gameObject);
                AddScore(5);
                continue;
            }

            if (hit.CompareTag("goldenpellet"))
            {
                Destroy(hit.gameObject);
                AddScore(10);
                continue;
            }

            if (hit.CompareTag("pellet"))
            {
                Destroy(hit.gameObject);
                AddScore(1);
                continue;
            }

            if (hit.CompareTag("vaccine"))
            {
                Destroy(hit.gameObject);
                AddScore(10);
            }
        }
    }

    void AddScore(int amount)
    {
        int previousMilestone = score / 20;
        score += amount;

        if ((score / 20) > previousMilestone)
        {
            trailDuration += 0.5f;
        }

        UpdateScore();
    }

    void UpdateScore()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }

        if (score > 150)
        {
            trailSpawnInterval = 0.1f;
        }
        else if (score > 100)
        {
            trailSpawnInterval = 0.15f;
        }
        else if (score > 50)
        {
            trailSpawnInterval = 0.2f;
        }
        else if (score > 20)
        {
            trailSpawnInterval = 0.25f;
        }
        else
        {
            trailSpawnInterval = 0.3f;
        }
    }

    void UpdateLives()
    {
        if (livesText != null)
        {
            livesText.text = "Lives: " + lives;
        }
    }

    void CheckLevelProgress()
    {
        GameObject[] ghosts = GameObject.FindGameObjectsWithTag("ghost");

        if (ghosts.Length == 3 && !level2Started)
        {
            StartLevel2();
        }
    }

    void StartLevel2()
    {
        level2Started = true;

        if (middleWall != null)
        {
            Destroy(middleWall);
        }
    }

    void CheckWin()
    {
        GameObject[] ghosts = GameObject.FindGameObjectsWithTag("ghost");
        GameObject[] pellets = GameObject.FindGameObjectsWithTag("pellet");
        GameObject[] goldenPellets = GameObject.FindGameObjectsWithTag("goldenpellet");

        if (ghosts.Length != 0 || pellets.Length != 0 || goldenPellets.Length != 0)
        {
            return;
        }

        WinGame();
    }

    void GameOver()
    {
        if (gameEnded)
        {
            return;
        }

        gameEnded = true;

        if (gameOverText != null)
        {
            gameOverText.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    void WinGame()
    {
        if (gameEnded)
        {
            return;
        }

        gameEnded = true;

        if (WinText != null)
        {
            WinText.SetActive(true);
        }

        Time.timeScale = 0f;
    }
}
