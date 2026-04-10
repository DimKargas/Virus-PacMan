using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameModeSelector : MonoBehaviour
{
    private GameObject manualPlayer;
    private GameObject agentPlayer;
    private GameObject gameOverText;
    private GameObject winText;
    private GameObject selectionCanvas;
    private TextMeshProUGUI selectionText;
    private bool selectionMade;
    private float blinkTimer;
    private const float BlinkInterval = 0.55f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        GameObject selectorObject = new GameObject("GameModeSelector");
        DontDestroyOnLoad(selectorObject);
        selectorObject.AddComponent<GameModeSelector>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        SetupScene();
    }

    void Update()
    {
        if (selectionMade)
        {
            return;
        }

        UpdateSelectionBlink();

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            SelectManualMode();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            SelectAgentMode();
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        selectionMade = false;
        SetupScene();
    }

    void SetupScene()
    {
        manualPlayer = FindSceneObject("Player");
        agentPlayer = FindSceneObject("PlayerAI");
        gameOverText = FindSceneObject("GameOverText");
        winText = FindSceneObject("WinText");

        if (manualPlayer == null && agentPlayer == null)
        {
            return;
        }

        if (manualPlayer != null)
        {
            manualPlayer.SetActive(false);
        }

        if (agentPlayer != null)
        {
            agentPlayer.SetActive(false);
        }

        if (gameOverText != null)
        {
            gameOverText.SetActive(false);
        }

        if (winText != null)
        {
            winText.SetActive(false);
        }

        CreateOrUpdateSelectionUI();
        SetSelectionUIVisible(true);

        Time.timeScale = 0f;
    }

    void SelectManualMode()
    {
        selectionMade = true;

        if (manualPlayer == null)
        {
            manualPlayer = FindSceneObject("Player");
        }

        if (agentPlayer == null)
        {
            agentPlayer = FindSceneObject("PlayerAI");
        }

        if (manualPlayer != null)
        {
            manualPlayer.SetActive(true);
        }

        if (agentPlayer != null)
        {
            agentPlayer.SetActive(false);
        }

        if (gameOverText != null)
        {
            gameOverText.SetActive(false);
        }

        if (winText != null)
        {
            winText.SetActive(false);
        }

        SetSelectionUIVisible(false);
        Time.timeScale = 1f;
    }

    void SelectAgentMode()
    {
        selectionMade = true;

        if (manualPlayer == null)
        {
            manualPlayer = FindSceneObject("Player");
        }

        if (agentPlayer == null)
        {
            agentPlayer = FindSceneObject("PlayerAI");
        }

        if (manualPlayer != null)
        {
            manualPlayer.SetActive(false);
        }

        if (agentPlayer != null)
        {
            agentPlayer.SetActive(true);
        }

        if (gameOverText != null)
        {
            gameOverText.SetActive(false);
        }

        if (winText != null)
        {
            winText.SetActive(false);
        }

        SetSelectionUIVisible(false);
        Time.timeScale = 1f;
    }

    void CreateOrUpdateSelectionUI()
    {
        if (selectionCanvas == null)
        {
            selectionCanvas = new GameObject("ModeSelectionCanvas");
            DontDestroyOnLoad(selectionCanvas);

            Canvas canvas = selectionCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            CanvasScaler scaler = selectionCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            selectionCanvas.AddComponent<GraphicRaycaster>();

            GameObject textObject = new GameObject("ModeSelectionText");
            textObject.transform.SetParent(selectionCanvas.transform, false);

            selectionText = textObject.AddComponent<TextMeshProUGUI>();
            selectionText.alignment = TextAlignmentOptions.Center;
            selectionText.fontSize = 44f;
            selectionText.text = "Press 1 to play\nPress 2 for agent";
            selectionText.color = Color.white;

            RectTransform rectTransform = selectionText.rectTransform;
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = new Vector2(900f, 200f);
        }

        if (selectionText != null)
        {
            selectionText.text = "Press 1 to play\nPress 2 for agent";
            selectionText.fontSize = 44f;
            selectionText.alpha = 1f;
        }
    }

    void SetSelectionUIVisible(bool isVisible)
    {
        if (selectionCanvas != null)
        {
            selectionCanvas.SetActive(isVisible);
        }

        if (isVisible)
        {
            blinkTimer = 0f;

            if (selectionText != null)
            {
                selectionText.alpha = 1f;
            }
        }
    }

    void UpdateSelectionBlink()
    {
        if (selectionText == null || !selectionText.gameObject.activeInHierarchy)
        {
            return;
        }

        blinkTimer += Time.unscaledDeltaTime;
        if (blinkTimer < BlinkInterval)
        {
            return;
        }

        blinkTimer = 0f;
        selectionText.alpha = selectionText.alpha > 0.5f ? 0.25f : 1f;
    }

    GameObject FindSceneObject(string objectName)
    {
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (GameObject obj in allObjects)
        {
            if (obj.name != objectName)
            {
                continue;
            }

            if (!obj.scene.IsValid())
            {
                continue;
            }

            return obj;
        }

        return null;
    }
}
