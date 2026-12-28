using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [SerializeField] private CinematicSequence chapter1CinematicSequence;
    [SerializeField] private CinematicSequence chapter2CinematicSequence;
    [SerializeField] private CinematicSequence chapter3CinematicSequence;
    [SerializeField] private CinematicSequence level3Flashback;

    [SerializeField] private SceneTransitionController sceneTransition;
   [SerializeField] private string sceneToLoad = "MainMenu";
    [SerializeField] private string boolName = "";
    [SerializeField] private bool returnToMainMenuTriggered = false;

   [SerializeField] private GameObject loadPanel;
    [SerializeField] private Image loadImage;
    [SerializeField] private float rotationSpeed = 100f;

    [Header("UI Reset Settings")]
    [SerializeField]
    private List<RectTransform> uiRootsToReset =
    new List<RectTransform>();

    private List<RectTransform> capturedUIRoots =
        new List<RectTransform>();
    private class UIState
    {
        public RectTransform rectTransform;
        public bool isActive;

        public Vector3 position;
        public Vector3 scale;
        public Quaternion rotation;

        public Canvas canvas;
        public bool canvasEnabled;

        public CanvasGroup canvasGroup;
        public float alpha;
        public bool interactable;
        public bool blocksRaycasts;

        public Graphic graphic;
        public Color graphicColor;
        public bool graphicEnabled;

        public Selectable selectable;
        public bool selectableInteractable;
    }

    private List<UIState> initialUIStates = new List<UIState>();

    private HashSet<Transform> initialUIHierarchy =
    new HashSet<Transform>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            CaptureInitialUIState();
        }
        else
        {
            Destroy(gameObject);
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        switch (scene.name)
        {
            case "MainMenu":

                // Cancel dialogue before removing generated UI.
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.CancelDialogue();
                    // Clear unsaved dialogue progress from memory.
                    DialogueManager.Instance.ClearDialogueProgress();
                }
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.ChangeState("Main Menu Soundtrack");
                }

                    RestoreInitialUIState();

                Time.timeScale = 1f;

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                returnToMainMenuTriggered = false;

                break;

            case "Level1":

                LoadLevel1Cinematic();

                break;
        }
    }

    public void ShowLoadingPanel()
    {
        StartCoroutine(ShowLoadPanelAndStartRotation());
    }

    public void HideLoadingPanel()
    {
        StartCoroutine(HideLoadPanel());
    }

    private void CaptureInitialUIState()
    {
        initialUIStates.Clear();
        initialUIHierarchy.Clear();
        capturedUIRoots.Clear();

        foreach (RectTransform root in uiRootsToReset)
        {
            if (root == null ||
                root.gameObject == gameObject ||
                capturedUIRoots.Contains(root))
            {
                continue;
            }

            capturedUIRoots.Add(root);

            // Recursively capture the assigned root and all
            // of its descendants, including inactive objects.
            foreach (Transform child in
                     root.GetComponentsInChildren<Transform>(true))
            {
                // Avoid capturing the same object twice.
                if (!initialUIHierarchy.Add(child))
                {
                    continue;
                }

                if (!(child is RectTransform ui))
                {
                    continue;
                }

                Canvas canvas = ui.GetComponent<Canvas>();
                CanvasGroup canvasGroup = ui.GetComponent<CanvasGroup>();
                Graphic graphic = ui.GetComponent<Graphic>();
                Selectable selectable = ui.GetComponent<Selectable>();

                UIState state = new UIState
                {
                    rectTransform = ui,
                    isActive = ui.gameObject.activeSelf,

                    position = ui.anchoredPosition3D,
                    scale = ui.localScale,
                    rotation = ui.localRotation,

                    canvas = canvas,
                    canvasEnabled = canvas != null &&
                                    canvas.enabled,

                    canvasGroup = canvasGroup,
                    alpha = canvasGroup != null
                        ? canvasGroup.alpha : 1f,

                    interactable = canvasGroup != null &&
                                   canvasGroup.interactable,

                    blocksRaycasts = canvasGroup != null &&
                                     canvasGroup.blocksRaycasts,

                    graphic = graphic,
                    graphicColor = graphic != null
                        ? graphic.color : Color.white,

                    graphicEnabled = graphic != null &&
                                     graphic.enabled,

                    selectable = selectable,
                    selectableInteractable = selectable != null &&
                                             selectable.interactable
                };

                initialUIStates.Add(state);
            }
        }

        Debug.Log("Captured " + initialUIStates.Count +
                  " UI objects from assigned UI roots.");
    }

    private void RemoveDynamicUI(Transform parent, bool insideCanvas)
    {
        // Search backwards so children can safely be removed.
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);

            // Check whether we are inside a Canvas hierarchy.
            bool isUI = insideCanvas ||
                        child.GetComponent<Canvas>() != null;

            // Check whether this object was created after the snapshot.
            if (isUI && !initialUIHierarchy.Contains(child))
            {
                // Protect original objects that may have been
                // reparented underneath a dynamically created object.
                bool containsOriginalObjects = false;

                foreach (Transform descendant in
                         child.GetComponentsInChildren<Transform>(true))
                {
                    if (initialUIHierarchy.Contains(descendant))
                    {
                        containsOriginalObjects = true;
                        break;
                    }
                }

                if (!containsOriginalObjects)
                {
                    Debug.Log("Removing dynamically created UI: " +
                              child.name);

                    // Hide immediately because Destroy is deferred.
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);

                    continue;
                }
            }

            // Recursively search every child of this object.
            RemoveDynamicUI(child, isUI);
        }
    }

    public void RestoreInitialUIState()
    {
        Debug.LogWarning(
    $"UI RESTORE CALLED | " +
    $"Scene: {SceneManager.GetActiveScene().name} | " +
    $"Frame: {Time.frameCount}"
);
        // Only remove generated UI from the assigned hierarchies.
        foreach (RectTransform root in capturedUIRoots)
        {
            if (root == null)
            {
                continue;
            }

            // Avoid cleaning a nested root twice if one of its
            // parents was also assigned to the Inspector list.
            bool coveredByAnotherRoot = false;

            foreach (RectTransform otherRoot in capturedUIRoots)
            {
                if (otherRoot != null &&
                    otherRoot != root &&
                    root.IsChildOf(otherRoot))
                {
                    coveredByAnotherRoot = true;
                    break;
                }
            }

            if (!coveredByAnotherRoot)
            {
                RemoveDynamicUI(root, true);
            }
        }

        // Restore visual properties.
        foreach (UIState state in initialUIStates)
        {
            if (state.rectTransform == null)
            {
                continue;
            }

            state.rectTransform.anchoredPosition3D =
                state.position;

            state.rectTransform.localScale =
                state.scale;

            state.rectTransform.localRotation =
                state.rotation;

            if (state.canvas != null)
            {
                state.canvas.enabled = state.canvasEnabled;
            }

            if (state.canvasGroup != null)
            {
                state.canvasGroup.alpha = state.alpha;

                state.canvasGroup.interactable =
                    state.interactable;

                state.canvasGroup.blocksRaycasts =
                    state.blocksRaycasts;
            }

            if (state.graphic != null)
            {
                state.graphic.color = state.graphicColor;
                state.graphic.enabled = state.graphicEnabled;
            }

            if (state.selectable != null)
            {
                state.selectable.interactable =
                    state.selectableInteractable;
            }
        }

        // Restore active states, starting with the children.
        for (int i = initialUIStates.Count - 1; i >= 0; i--)
        {
            UIState state = initialUIStates[i];

            if (state.rectTransform != null)
            {
                state.rectTransform.gameObject.SetActive(
                    state.isActive
                );
            }
        }

        Debug.Log("Assigned UI restored to its initial state.");
    }

    private IEnumerator ShowLoadPanelAndStartRotation()
    {
        loadPanel.SetActive(true);

        float fadeDuration = 1f;
        float timeElapsed = 0f;
        CanvasGroup panelCanvasGroup = loadPanel.GetComponent<CanvasGroup>();
        while (timeElapsed < fadeDuration)
        {
            panelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timeElapsed / fadeDuration);
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        panelCanvasGroup.alpha = 1f;

        while (true)
        {
            loadImage.transform.Rotate(Vector3.forward, rotationSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    private IEnumerator HideLoadPanel()
    {
        float fadeDuration = 1f;
        float timeElapsed = 0f;
        CanvasGroup panelCanvasGroup = loadPanel.GetComponent<CanvasGroup>();
        while (timeElapsed < fadeDuration)
        {
            panelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timeElapsed / fadeDuration);
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        panelCanvasGroup.alpha = 0f;

        loadPanel.SetActive(false);
    }

    void Start()
    {
      
    }

    void Update()
    {
        // Reset when returning to the Main Menu
        if (SceneManager.GetActiveScene().name == (sceneToLoad))
        {
            returnToMainMenuTriggered = false;
            return;
        }

        if (BoolManager.Instance != null &&
            BoolManager.Instance.GetBool(boolName) &&
            !returnToMainMenuTriggered)
        {
            if (sceneTransition != null)
            {
                returnToMainMenuTriggered = true;
                sceneTransition.StartTransition(sceneToLoad);
            }
        }
    }

    public void LoadLevel1Cinematic()
    {
        chapter1CinematicSequence.StartCinematic();
    }

    public void LoadLevel2Cinematic()
    {
        chapter2CinematicSequence.StartCinematic();
    }

    public void LoadLevel3Cinematic()
    {
        chapter3CinematicSequence.StartCinematic();
    }
    public void StartLevel3Flashback()
    {
        level3Flashback.StartCinematic();
    }
}
