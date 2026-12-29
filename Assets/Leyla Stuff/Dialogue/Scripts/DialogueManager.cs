using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("Dialogue Settings")]
    [SerializeField]
    private TMP_Text dialogueTextUI;

    [SerializeField]
    private GameObject dialoguePanel;

    [SerializeField]
    private GameObject backgroundPanel;

    [SerializeField]
    private Canvas dialogueCanvas;

    [SerializeField]
    private GameObject buttonPrefab;

    [SerializeField]
    private Transform buttonParent;

    [SerializeField]
    private Image nextDialogueIndicatorImage;

    [SerializeField]
    private CanvasGroup nextDialogueIndicatorCanvasGroup;

    [SerializeField]
    private Camera mainCamera;

    [SerializeField]
    private float scrollSpeed = 0.03f;

    public Dictionary<string, bool> dialogueTreeProgress = new Dictionary<string, bool>();

    [Header("NPC Dialogue Settings")]
    [SerializeField]
    private GameObject npcDialogueTextPrefab;

    private GameObject activeNPCBubble;

    [Header("Colour Settings")]
    [SerializeField]
    private string npcNameColorHex = "#D95959";

    [SerializeField]
    private string dialogueTextColorHex = "#4DB7C0";

    [Header("Option Button Settings")]
    [SerializeField]
    private Color originalColor = Color.white;

    [SerializeField]
    private Color hoverColor = Color.yellow;

    [SerializeField]
    private Color pressedColor = Color.red;

    [SerializeField]
    private float hoverScaleMultiplier = 1.2f;

    [SerializeField]
    private Transform optionIndicatorParent;

    [SerializeField]
    private Transform switchOptionsIndicatorParent;

    [SerializeField]
    private float optionIndicatorOffset;

    [SerializeField]
    private float scrollIndicatorOffset;

    private bool isOptionKeyPressed;

    [Header("Keybinds")]
    [SerializeField]
    private InputActionAsset inputActions;

    [SerializeField]
    private KeybindSettings keybindSettings;

    [SerializeField]
    private string advanceDialogueName = "Advance Dialogue";

    [SerializeField]
    private string selectOptionName = "Select Option";

    [SerializeField]
    private string scrollName = "Interaction Scroll";

    [Header("Testing Purposes")]
    [SerializeField]
    private bool isTextScrolling;

    [SerializeField]
    private bool isFullTextShown;

    [SerializeField]
    private bool optionsAreVisible;

    [SerializeField]
    private bool isDialogueActive;

    [Header("Inventory Setups")]
    [SerializeField]
    private InventoryManager inventoryManager;

    [SerializeField]
    private Canvas inventoryCanvas;

    [SerializeField]
    private GameObject[] playerHands;

    [Header("Automatic Dialogue")]
    public bool isAutomaticDialogueActive;

    [Header("Cooldown Settings")]
    [SerializeField]
    private float cooldownTime = 1f;

    private float cooldownTimer;

    public bool canStartDialogue = true;

    private InputAction advanceDialogue;

    private InputAction selectOption;

    private InputAction scroll;

    private int selectedOptionIndex;

    [SerializeField]
    private GameObject scrollIndicatorPrefab;

    [SerializeField]
    private GameObject selectOptionIndicatorPrefab;

    private GameObject instantiatedScrollIndicator;

    private GameObject instantiatedSelectOptionIndicator;

    private Coroutine currentLookAtNpcCoroutine;

    private Coroutine scrollingCoroutine;

    private Coroutine indicatorCoroutine;

    private string currentNpcTag;

    private List<GameObject> instantiatedButtons = new List<GameObject>();

    private EventInstance currentDialogueEvent;

    private EventInstance currentSound;

    // Track trees in this conversation without prematurely saving them.
    private readonly HashSet<string> pendingDialogueIDs = new HashSet<string>();
    private readonly Stack<KeyValuePair<DialogueTree, int>> dialogueReturnStack =
        new Stack<KeyValuePair<DialogueTree, int>>();

    private DialogueTree currentDialogueTree;

    private int currentIndex;

    private PlayerMovement playerMovement;

    public bool IsAutomaticDialogueActive => isAutomaticDialogueActive;

    public bool IsTextScrolling()
    {
        return isTextScrolling;
    }

    public bool IsFullTextShown()
    {
        return isFullTextShown;
    }

    public bool OptionsAreVisible()
    {
        return optionsAreVisible;
    }

    public bool IsDialogueActive()
    {
        return isDialogueActive;
    }

    private void Awake()
    {
        advanceDialogue = inputActions.FindAction(advanceDialogueName);
        selectOption = inputActions.FindAction(selectOptionName);
        scroll = inputActions.FindAction(scrollName);
        if (advanceDialogue != null)
        {
            advanceDialogue.Enable();
        }
        else
        {
            Debug.LogError("Input action '" + advanceDialogueName + "' not found in Input Action Asset!");
        }
        if (selectOption != null)
        {
            selectOption.Enable();
        }
        else
        {
            Debug.LogError("Input action '" + selectOptionName + "' not found in Input Action Asset!");
        }
        if (scroll != null)
        {
            scroll.Enable();
        }
        else
        {
            Debug.LogError("Input action '" + scrollName + "' not found in Input Action Asset!");
        }
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Object.Destroy(base.gameObject);
        }
        if (inputActions == null)
        {
            inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
            if (inputActions == null)
            {
                Debug.LogError("PlayerInputs asset not found in Resources/Keybinds folder!");
            }
        }
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(value: false);
        }
        if (backgroundPanel != null)
        {
            backgroundPanel.SetActive(value: false);
        }
    }

    private void Start()
    {
        if (SettingsManager.Instance != null)
        {
            scrollSpeed = SettingsManager.Instance.GetScrollSpeed();
        }
    }

    private void OnEnable()
    {
        KeyBindingManager.OnInputDeviceChanged += UpdateAllIndicatorSprites;
        KeybindSettings.OnKeyBindingsChanged += (string _, string _) =>
        {
            UpdateAllIndicatorSprites();
        };
    }

    private void OnDisable()
    {
        KeyBindingManager.OnInputDeviceChanged -= UpdateAllIndicatorSprites;
        KeybindSettings.OnKeyBindingsChanged -= (string _, string _) =>
        {
            UpdateAllIndicatorSprites();
        };
    }

    private void UpdateAllIndicatorSprites()
    {
        UpdateAdvanceDialogueIndicatorSprite();
        UpdateScrollIndicatorSprite();
        UpdateSelectOptionIndicatorSprite();
    }

    public void SetBackgroundPanelActive(bool state)
    {
        if (backgroundPanel != null)
        {
            backgroundPanel.SetActive(state);
        }
    }

    public void SetInventoryActive(bool isActive)
    {
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (gameObject != null)
        {
            inventoryManager = gameObject.GetComponent<InventoryManager>();
            if (inventoryManager != null)
            {
                inventoryManager.enabled = isActive;
            }
            Transform transform = gameObject.transform.Find("Inventory Canvas");
            if (transform != null)
            {
                inventoryCanvas = transform.GetComponent<Canvas>();
                if (inventoryCanvas != null)
                {
                    inventoryCanvas.gameObject.SetActive(isActive);
                }
            }
        }
        GameObject gameObject2 = GameObject.Find("Left Hand");
        if (gameObject2 != null)
        {
            playerHands[0] = gameObject2;
        }
        GameObject gameObject3 = GameObject.Find("Right Hand");
        if (gameObject3 != null)
        {
            playerHands[1] = gameObject3;
        }
        GameObject[] array = playerHands;
        foreach (GameObject gameObject4 in array)
        {
            if (gameObject4 != null)
            {
                gameObject4.SetActive(isActive);
            }
        }
    }

    public void SetDialogueProgress(string treeID, bool isCompleted)
    {
        dialogueTreeProgress[treeID] = isCompleted;
    }

    public bool GetDialogueProgress(string treeID)
    {
        if (dialogueTreeProgress.ContainsKey(treeID))
        {
            return dialogueTreeProgress[treeID];
        }
        return false;
    }

    public List<string> GetAllDialogueIDs()
    {
        return new List<string>(dialogueTreeProgress.Keys);
    }

    public void ClearDialogueProgress()
    {
        dialogueTreeProgress.Clear();
    }

    private void Update()
    {
        foreach (KeyValuePair<string, bool> item in dialogueTreeProgress)
        {
            // Debug.Log($"Key: {item.Key}, Value: {item.Value}");
        }
        if (SettingsManager.Instance != null && SettingsManager.Instance.isMenuOpen)
        {
            return;
        }
        if (!canStartDialogue && !isDialogueActive)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0f)
            {
                canStartDialogue = true;
            }
        }
        if (isFullTextShown && indicatorCoroutine == null && !isAutomaticDialogueActive)
        {
            indicatorCoroutine = StartCoroutine(FadeInAndOutIndicator());
        }
        else if (!isFullTextShown && indicatorCoroutine != null)
        {
            StopCoroutine(indicatorCoroutine);
            indicatorCoroutine = null;
            nextDialogueIndicatorCanvasGroup.alpha = 0f;
        }
        if (optionsAreVisible)
        {
            HandleOptionSelection();
            if (!isOptionKeyPressed)
            {
                UpdateSelectOptionIndicatorPosition();
                UpdateScrollIndicatorPosition();
            }
        }
        if (isDialogueActive)
        {
            SetInventoryActive(isActive: false);
        }
        if (!isAutomaticDialogueActive && !optionsAreVisible && advanceDialogue.triggered && isDialogueActive)
        {
            if (isTextScrolling)
            {
                StopCoroutine(scrollingCoroutine);
                dialogueTextUI.text = "<color=" + npcNameColorHex + ">" + currentDialogueTree.dialogueNodes[currentIndex - 1].npcName + ":</color> <color=" + dialogueTextColorHex + ">" + currentDialogueTree.dialogueNodes[currentIndex - 1].dialogueText + "</color>";
                isTextScrolling = false;
                isFullTextShown = true;
                if (currentSound.isValid())
                {
                    currentSound.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                    currentSound.release();
                }
                ShowOptions(currentDialogueTree.dialogueNodes[currentIndex - 1]);
            }
            else if (isFullTextShown)
            {
                ShowNextDialogue();
            }
        }
        if (SettingsManager.Instance != null)
        {
            scrollSpeed = SettingsManager.Instance.GetScrollSpeed();
        }
    }

    private void UpdateIndicator(GameObject indicatorObject, string actionName)
    {
        if (KeyBindingManager.Instance == null || indicatorObject == null || inputActions == null)
        {
            return;
        }
        InputAction inputAction = inputActions.FindAction(actionName);
        if (inputAction == null)
        {
            return;
        }
        int num = (KeyBindingManager.Instance.IsUsingController() ? 1 : 0);
        if (inputAction.bindings.Count <= num)
        {
            return;
        }
        InputBinding inputBinding = inputAction.bindings[num];
        string sanitisedKeyName = KeyBindingManager.Instance.GetSanitisedKeyName(inputBinding.effectivePath);
        if (string.IsNullOrEmpty(sanitisedKeyName))
        {
            Debug.LogWarning("No key binding found for action: " + actionName);
            return;
        }
        KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(actionName);
        if (keybinding == null)
        {
            return;
        }
        Image component = indicatorObject.GetComponent<Image>();
        if (!(component == null))
        {
            component.sprite = (KeyBindingManager.Instance.IsUsingController() ? keybinding.controllerSprite : keybinding.keySprite);
            Animator animator = indicatorObject.GetComponent<Animator>();
            if (animator == null)
            {
                animator = indicatorObject.AddComponent<Animator>();
            }
            animator.enabled = true;
            string text = (KeyBindingManager.Instance.IsUsingController() ? "UI/Controller/" : "UI/Keyboard/");
            string sanitisedKeyName2 = KeyBindingManager.Instance.GetSanitisedKeyName(sanitisedKeyName);
            RuntimeAnimatorController runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(text + sanitisedKeyName2);
            if (runtimeAnimatorController != null)
            {
                animator.runtimeAnimatorController = runtimeAnimatorController;
                Debug.Log("Assigned animator '" + sanitisedKeyName2 + "' to " + indicatorObject.name);
            }
            else
            {
                Debug.LogError("Animator '" + sanitisedKeyName2 + "' not found in " + text);
            }
        }
    }

    private void UpdateAdvanceDialogueIndicatorSprite()
    {
        UpdateIndicator(nextDialogueIndicatorImage.gameObject, advanceDialogueName);
    }

    private void UpdateScrollIndicatorSprite()
    {
        UpdateIndicator(instantiatedScrollIndicator, scrollName);
    }

    private void UpdateSelectOptionIndicatorSprite()
    {
        UpdateIndicator(instantiatedSelectOptionIndicator, selectOptionName);
    }

    private void HandleOptionSelection()
    {
        if (instantiatedButtons.Count == 0)
        {
            return;
        }
        _ = selectedOptionIndex;
        float num = scroll.ReadValue<float>();
        if (Mathf.Abs(num) > 0.1f)
        {
            if (num > 0f)
            {
                if (selectedOptionIndex > 0)
                {
                    selectedOptionIndex--;
                    Debug.Log($"Scroll Up! New Index: {selectedOptionIndex}");
                    UpdateHighlightedOption();
                }
            }
            else if (num < 0f && selectedOptionIndex < instantiatedButtons.Count - 1)
            {
                selectedOptionIndex++;
                Debug.Log($"Scroll Down! New Index: {selectedOptionIndex}");
                UpdateHighlightedOption();
            }
        }
        if (selectOption.WasPressedThisFrame())
        {
            isOptionKeyPressed = true;
            instantiatedButtons[selectedOptionIndex].GetComponentInChildren<TMP_Text>().color = pressedColor;
            InstantiateSelectOptionIndicator();
        }
        if (isOptionKeyPressed && selectOption.WasReleasedThisFrame())
        {
            if (selectedOptionIndex >= 0 && selectedOptionIndex < instantiatedButtons.Count)
            {
                instantiatedButtons[selectedOptionIndex].GetComponent<Button>().onClick.Invoke();
            }
            isOptionKeyPressed = false;
            DestroyAllIndicatorChildren();
            UpdateHighlightedOption();
        }
    }

    private void UpdateHighlightedOption()
    {
        if (instantiatedButtons.Count == 0)
        {
            return;
        }
        for (int i = 0; i < instantiatedButtons.Count; i++)
        {
            TMP_Text componentInChildren = instantiatedButtons[i].GetComponentInChildren<TMP_Text>();
            RectTransform component = instantiatedButtons[i].GetComponent<RectTransform>();
            if (i == selectedOptionIndex)
            {
                if (!isOptionKeyPressed)
                {
                    componentInChildren.color = hoverColor;
                    component.localScale = Vector3.one * hoverScaleMultiplier;
                    if (instantiatedSelectOptionIndicator == null)
                    {
                        InstantiateSelectOptionIndicator();
                    }
                    else
                    {
                        UpdateSelectOptionIndicatorPosition();
                    }
                }
                else
                {
                    componentInChildren.color = pressedColor;
                    component.localScale = Vector3.one * hoverScaleMultiplier;
                }
            }
            else
            {
                componentInChildren.color = originalColor;
                component.localScale = Vector3.one;
            }
        }
    }

    private void InstantiateSelectOptionIndicator()
    {
        if (selectedOptionIndex < 0 ||
            selectedOptionIndex >= instantiatedButtons.Count)
        {
            return;
        }

        if (instantiatedSelectOptionIndicator != null)
        {
            Object.Destroy(instantiatedSelectOptionIndicator);
        }

        // Instantiate directly underneath the UI parent
        // without preserving world-space scale.
        instantiatedSelectOptionIndicator = Object.Instantiate(
            selectOptionIndicatorPrefab,
            optionIndicatorParent,
            false
        );

        // Preserve the prefab's original local scale.
        instantiatedSelectOptionIndicator.transform.localScale =
            selectOptionIndicatorPrefab.transform.localScale;

        // Set the correct position after parenting.
        UpdateSelectOptionIndicatorPosition();

        UpdateSelectOptionIndicatorSprite();
    }

    private void UpdateSelectOptionIndicatorPosition()
    {
        if (instantiatedSelectOptionIndicator == null ||
            selectedOptionIndex < 0 ||
            selectedOptionIndex >= instantiatedButtons.Count ||
            instantiatedButtons[selectedOptionIndex] == null)
        {
            return;
        }

        RectTransform component =
            instantiatedButtons[selectedOptionIndex]
            .GetComponent<RectTransform>();

        if (component != null)
        {
            Vector3 localPosition = new Vector3(
                component.localPosition.x + optionIndicatorOffset,
                component.localPosition.y,
                component.localPosition.z
            );

            instantiatedSelectOptionIndicator.transform.localPosition =
                localPosition;
        }
    }

    public void OnButtonHover(int index)
    {
        selectedOptionIndex = index;
        UpdateHighlightedOption();
    }

    public void OnButtonPressed()
    {
        if (selectedOptionIndex >= 0 && selectedOptionIndex < instantiatedButtons.Count)
        {
            instantiatedButtons[selectedOptionIndex].GetComponentInChildren<TMP_Text>().color = pressedColor;
        }
    }

    private void DestroyAllIndicatorChildren()
    {
        foreach (Transform item in optionIndicatorParent)
        {
            Object.Destroy(item.gameObject);
        }
        foreach (Transform item2 in switchOptionsIndicatorParent)
        {
            Object.Destroy(item2.gameObject);
        }
    }

    public void StartDialogue(DialogueTree dialogueTree)
    {
        DebugHandReferences();
        if (isDialogueActive || dialogueTree == null ||
            dialogueTree.dialogueNodes == null || dialogueTree.dialogueNodes.Count == 0 ||
            string.IsNullOrEmpty(dialogueTree.treeID))
        {
            return;
        }

        if (SettingsManager.Instance != null && SettingsManager.Instance.isMenuOpen)
        {
            return;
        }
        if (GetDialogueProgress(dialogueTree.treeID))
        {
            Debug.Log("Dialogue with treeID " + dialogueTree.treeID + " has already been completed.");
            return;
        }
        // Starting a dialogue is not completion.
        if (backgroundPanel != null)
        {
            backgroundPanel.SetActive(value: true);
        }
        pendingDialogueIDs.Clear();
        dialogueReturnStack.Clear();
        pendingDialogueIDs.Add(dialogueTree.treeID);
        canStartDialogue = false;
        PlayerStats.Instance.FadeOut();
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (gameObject != null)
        {
            inventoryManager = gameObject.GetComponent<InventoryManager>();
            if (inventoryManager != null)
            {
                inventoryManager.enabled = false;
                Debug.Log("InventoryManager disabled.");
            }
            Transform transform = gameObject.transform.Find("Inventory Canvas");
            if (transform != null)
            {
                inventoryCanvas = transform.GetComponent<Canvas>();
                if (inventoryCanvas != null)
                {
                    inventoryCanvas.gameObject.SetActive(value: false);
                    Debug.Log("Inventory Canvas disabled.");
                }
            }
        }
        GameObject gameObject2 = GameObject.Find("Left Hand");
        if (gameObject2 != null)
        {
            playerHands[0] = gameObject2;
        }
        GameObject gameObject3 = GameObject.Find("Right Hand");
        if (gameObject3 != null)
        {
            playerHands[1] = gameObject3;
        }
        if (playerHands != null)
        {
            GameObject[] array = playerHands;
            for (int i = 0; i < array.Length; i++)
            {
                array[i].SetActive(value: false);
            }
        }
        if (gameObject != null)
        {
            playerMovement = gameObject.GetComponent<PlayerMovement>();
            if (playerMovement != null)
            {
                Debug.Log("Disabling movement");
                playerMovement.SetMovementState(state: false);
            }
            else
            {
                Debug.LogWarning("PlayerMovement component not found on Player.");
            }
        }
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(value: true);
        }
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        isDialogueActive = true;
        nextDialogueIndicatorCanvasGroup.alpha = 0f;
        currentDialogueTree = dialogueTree;
        currentIndex = 0;
        dialogueCanvas.enabled = true;
        ShowNextDialogue();
    }

    public void ShowNextDialogue()
    {
        if (!isDialogueActive || currentDialogueTree == null ||
            (PlayerStats.Instance != null && !PlayerStats.Instance.IsAlive))
        {
            return;
        }

        // Wait for the displayed line and its choice, if any, to finish.
        if (currentIndex > 0 && (!isFullTextShown || optionsAreVisible))
        {
            return;
        }

        if (SettingsManager.Instance != null && SettingsManager.Instance.isMenuOpen)
        {
            return;
        }
        StopCoroutine(FadeInAndOutIndicator());
        nextDialogueIndicatorCanvasGroup.alpha = 0f;
        ClearOptions();

        // Mark the entire conversation only after its final line is acknowledged.
        // Do this before the final dialogue events, in case they save the game.
        if (IsAtEndOfDialogueSequence())
        {
            foreach (string treeID in pendingDialogueIDs)
            {
                SetDialogueProgress(treeID, isCompleted: true);
                Debug.Log("Dialogue completed: " + treeID);
            }
            pendingDialogueIDs.Clear();
        }

        if (currentIndex > 0 && currentIndex <= currentDialogueTree.dialogueNodes.Count)
        {
            foreach (string eventId in currentDialogueTree.dialogueNodes[currentIndex - 1].eventIds)
            {
                if (!string.IsNullOrEmpty(eventId))
                {
                    DialogueEventManager.Instance?.TriggerDialogueEvent(eventId);
                }
            }
        }
        if (currentDialogueTree != null && currentIndex < currentDialogueTree.dialogueNodes.Count)
        {
            isFullTextShown = false;
            DisplayDialogue(currentDialogueTree.dialogueNodes[currentIndex]);
            currentIndex++;
            return;
        }
        if (dialogueReturnStack.Count > 0)
        {
            KeyValuePair<DialogueTree, int> parent = dialogueReturnStack.Pop();
            currentDialogueTree = parent.Key;
            currentIndex = parent.Value;
            ShowNextDialogue();
            return;
        }

        pendingDialogueIDs.Clear();
        dialogueReturnStack.Clear();
        isFullTextShown = false;
        isTextScrolling = false;
        StartCooldown();
        isDialogueActive = false;
        isAutomaticDialogueActive = false;
        nextDialogueIndicatorCanvasGroup.alpha = 0f;
        nextDialogueIndicatorImage.gameObject.SetActive(value: false);
        dialogueCanvas.enabled = false;
        PlayerStats.Instance.FadeIn();
        if (currentLookAtNpcCoroutine != null)
        {
            StopCoroutine(currentLookAtNpcCoroutine);
        }
        if (playerMovement != null)
        {
            playerMovement.SetMovementState(state: true);
        }
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (gameObject != null)
        {
            if (inventoryManager != null)
            {
                inventoryManager.enabled = true;
            }
            Transform transform = gameObject.transform.Find("Inventory Canvas");
            if (transform != null)
            {
                inventoryCanvas = transform.GetComponent<Canvas>();
                if (inventoryCanvas != null)
                {
                    inventoryCanvas.gameObject.SetActive(value: true);
                }
            }
        }
        if (playerHands != null)
        {
            GameObject[] array = playerHands;
            for (int i = 0; i < array.Length; i++)
            {
                array[i].SetActive(value: true);
            }
        }
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(value: false);
        }
    }

    public void CancelDialogue()
    {
        // Immediately prevent the dialogue from advancing.
        isDialogueActive = false;
        isAutomaticDialogueActive = false;
        isTextScrolling = false;
        isFullTextShown = false;
        optionsAreVisible = false;
        isOptionKeyPressed = false;

        // Stop all dialogue coroutines.
        StopAllCoroutines();

        scrollingCoroutine = null;
        indicatorCoroutine = null;
        currentLookAtNpcCoroutine = null;

        // Discard unfinished dialogue progress.
        pendingDialogueIDs.Clear();
        dialogueReturnStack.Clear();

        currentDialogueTree = null;
        currentIndex = 0;
        selectedOptionIndex = 0;
        currentNpcTag = null;

        // Reset cooldown.
        cooldownTimer = 0f;
        canStartDialogue = true;

        // Remove dialogue choices.
        ClearOptions();

        // Remove generated indicators.
        if (instantiatedScrollIndicator != null)
        {
            Destroy(instantiatedScrollIndicator);
            instantiatedScrollIndicator = null;
        }

        if (instantiatedSelectOptionIndicator != null)
        {
            Destroy(instantiatedSelectOptionIndicator);
            instantiatedSelectOptionIndicator = null;
        }

        // Remove any active NPC dialogue bubble.
        if (activeNPCBubble != null)
        {
            Destroy(activeNPCBubble);
            activeNPCBubble = null;
        }

        // Stop dialogue audio.
        if (currentDialogueEvent.isValid())
        {
            currentDialogueEvent.stop(
                FMOD.Studio.STOP_MODE.IMMEDIATE);

            currentDialogueEvent.release();
        }

        currentDialogueEvent = default;

        if (currentSound.isValid())
        {
            currentSound.stop(
                FMOD.Studio.STOP_MODE.IMMEDIATE);

            currentSound.release();
        }

        currentSound = default;

        // Clear dialogue UI.
        if (dialogueTextUI != null)
        {
            dialogueTextUI.text = string.Empty;
        }

        if (nextDialogueIndicatorCanvasGroup != null)
        {
            nextDialogueIndicatorCanvasGroup.alpha = 0f;
        }

        if (nextDialogueIndicatorImage != null)
        {
            nextDialogueIndicatorImage.gameObject.SetActive(false);
        }

        if (dialogueCanvas != null)
        {
            dialogueCanvas.enabled = false;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (backgroundPanel != null)
        {
            backgroundPanel.SetActive(value: false);
        }

        Debug.Log("Dialogue cancelled without completing it.");
    }

    private bool IsAtEndOfDialogueSequence()
    {
        if (currentDialogueTree == null ||
            currentIndex < currentDialogueTree.dialogueNodes.Count)
        {
            return false;
        }

        foreach (KeyValuePair<DialogueTree, int> parent in dialogueReturnStack)
        {
            if (parent.Value < parent.Key.dialogueNodes.Count)
            {
                return false;
            }
        }

        return true;
    }

    private void StartCooldown()
    {
        cooldownTimer = cooldownTime;
        canStartDialogue = false;
    }

    private void DisplayDialogue(DialogueNode node)
    {
        if (scrollingCoroutine != null)
        {
            StopCoroutine(scrollingCoroutine);
        }
        scrollingCoroutine = StartCoroutine(ScrollText(node));
        if (ColorUtility.TryParseHtmlString(npcNameColorHex, out var color))
        {
            dialogueTextUI.color = color;
        }
        if (ColorUtility.TryParseHtmlString(dialogueTextColorHex, out var color2))
        {
            dialogueTextUI.color = color2;
        }
        if (currentDialogueEvent.isValid())
        {
            currentDialogueEvent.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            currentDialogueEvent.release();
        }
        if (!node.useDialogueAudio && !node.fmodSoundEvent.IsNull)
        {
            currentDialogueEvent = RuntimeManager.CreateInstance(node.fmodSoundEvent);
            currentDialogueEvent.start();
        }
        TriggerCameraLookAtNpc(node);
    }

    private void TriggerCameraLookAtNpc(DialogueNode node)
    {
        if (!string.IsNullOrEmpty(node.npcTag))
        {
            currentNpcTag = node.npcTag;
            GameObject[] array = GameObject.FindGameObjectsWithTag(node.npcTag);
            if (array.Length == 0)
            {
                return;
            }
            GameObject gameObject = null;
            float num = float.PositiveInfinity;
            GameObject gameObject2 = GameObject.FindGameObjectWithTag("Player");
            GameObject[] array2 = array;
            foreach (GameObject gameObject3 in array2)
            {
                if (gameObject3 != null && gameObject2 != null)
                {
                    Vector3 position = gameObject3.transform.position;
                    float num2 = Vector3.Distance(gameObject2.transform.position, position);
                    if (num2 < num)
                    {
                        num = num2;
                        gameObject = gameObject3;
                    }
                }
            }
            if (gameObject != null)
            {
                if (currentLookAtNpcCoroutine != null)
                {
                    StopCoroutine(currentLookAtNpcCoroutine);
                }
                currentLookAtNpcCoroutine = StartCoroutine(SmoothLookAtNpc(gameObject, currentNpcTag));
            }
        }
        else
        {
            currentNpcTag = null;
            if (currentLookAtNpcCoroutine != null)
            {
                StopCoroutine(currentLookAtNpcCoroutine);
                currentLookAtNpcCoroutine = null;
            }
        }
    }

    private IEnumerator SmoothLookAtNpc(GameObject npc, string tagAtStart)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
        if (gameObject != null)
        {
            mainCamera = gameObject.GetComponent<Camera>();
        }
        if (npc != null && mainCamera != null && player != null)
        {
            CameraController cameraController = mainCamera.GetComponent<CameraController>();
            float smoothSpeed = 2f;
            while (currentNpcTag == tagAtStart && !string.IsNullOrEmpty(currentNpcTag))
            {
                Transform transform = npc.transform.Find("Head");
                Quaternion quaternion = Quaternion.LookRotation(((transform != null) ? transform.position : (npc.transform.position + Vector3.up * 1f)) - mainCamera.transform.position);
                float y = Mathf.LerpAngle(mainCamera.transform.rotation.eulerAngles.y, quaternion.eulerAngles.y, Time.deltaTime * smoothSpeed);
                float num = Mathf.LerpAngle(cameraController.xRotation, quaternion.eulerAngles.x, Time.deltaTime * smoothSpeed);
                mainCamera.transform.rotation = Quaternion.Euler(num, y, 0f);
                player.transform.rotation = Quaternion.Euler(0f, y, 0f);
                cameraController.xRotation = num;
                yield return null;
            }
        }
    }

    private IEnumerator ScrollText(DialogueNode node)
    {
        isTextScrolling = true;
        dialogueTextUI.text = "";
        string fullTextWithRichText = "<color=" + npcNameColorHex + ">" + node.npcName + ":</color> " + node.dialogueText;
        string text = node.npcName + ": " + node.dialogueText;
        dialogueTextUI.text = fullTextWithRichText;
        dialogueTextUI.ForceMeshUpdate();
        if (dialogueTextUI.textInfo.lineCount == 1)
        {
            TMP_TextInfo textInfo = dialogueTextUI.textInfo;
            int num = text.Length + 2;
            if (num > 0)
            {
                int num2 = Mathf.Clamp(num / 2, 0, textInfo.characterCount - 1);
                float origin = textInfo.characterInfo[num2].origin;
                RectTransform component = dialogueTextUI.GetComponent<RectTransform>();
                component.localPosition = new Vector3(0f - origin, component.localPosition.y, component.localPosition.z);
            }
        }
        else
        {
            RectTransform component2 = dialogueTextUI.GetComponent<RectTransform>();
            component2.localPosition = new Vector3(0f, component2.localPosition.y, component2.localPosition.z);
        }
        DialogueAudio audioSettings = node.dialogueAudio;
        int validCharCount = 0;
        int npcHash = node.npcName.GetHashCode();
        bool hasPlayedFirstSound = false;
        for (int i = 0; i < node.dialogueText.Length; i++)
        {
            dialogueTextUI.text = "<color=" + npcNameColorHex + ">" + node.npcName + ":</color> " + node.dialogueText.Substring(0, i + 1);
            char c = node.dialogueText[i];
            if (char.IsLetter(c))
            {
                validCharCount++;
                if (audioSettings != null && node.useDialogueAudio && (!hasPlayedFirstSound || validCharCount % audioSettings.frequency == 0))
                {
                    hasPlayedFirstSound = true;
                    if (currentSound.isValid())
                    {
                        currentSound.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                        currentSound.release();
                    }
                    int value = char.ToLower(c) - 97;
                    value = Mathf.Clamp(value, 0, audioSettings.fmodSoundEvents.Length - 1);
                    EventReference eventReference = audioSettings.fmodSoundEvents[value];
                    currentSound = RuntimeManager.CreateInstance(eventReference);
                    float pitch = Mathf.Lerp(audioSettings.minPitch, audioSettings.maxPitch, (float)Mathf.Abs(npcHash % 100) / 100f);
                    currentSound.setPitch(pitch);
                    GameObject gameObject = null;
                    if (!string.IsNullOrEmpty(node.npcName))
                    {
                        gameObject = GameObject.Find(node.npcName);
                    }
                    if (gameObject == null)
                    {
                        gameObject = GameObject.FindWithTag("PlayerCamera");
                    }
                    if (gameObject != null)
                    {
                        currentSound.set3DAttributes(gameObject.transform.To3DAttributes());
                    }
                    currentSound.start();
                }
            }
            yield return new WaitForSeconds(scrollSpeed);
        }
        dialogueTextUI.text = fullTextWithRichText;
        isTextScrolling = false;
        isFullTextShown = true;
        ShowOptions(node);
    }

    private IEnumerator FadeInAndOutIndicator()
    {
        nextDialogueIndicatorCanvasGroup.alpha = 1f;
        nextDialogueIndicatorImage.gameObject.SetActive(value: true);
        UpdateAdvanceDialogueIndicatorSprite();
        while (true)
        {
            yield return FadeCanvasGroup(nextDialogueIndicatorCanvasGroup, 1f, 0f, 1f);
            yield return FadeCanvasGroup(nextDialogueIndicatorCanvasGroup, 0f, 1f, 1f);
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup canvasGroup, float fromAlpha, float toAlpha, float duration)
    {
        float timeElapsed = 0f;
        while (timeElapsed < duration)
        {
            canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, timeElapsed / duration);
            timeElapsed += Time.deltaTime;
            yield return null;
        }
        canvasGroup.alpha = toAlpha;
    }

    private void ShowOptions(DialogueNode node)
    {
        if (node.options.Count <= 0)
        {
            return;
        }
        optionsAreVisible = true;
        foreach (DialogueOption option in node.options)
        {
            GameObject gameObject = Object.Instantiate(buttonPrefab, buttonParent);
            gameObject.GetComponentInChildren<TMP_Text>().text = option.optionText;
            gameObject.GetComponent<Button>().onClick.AddListener(() =>
            {
                optionsAreVisible = false;
                if (option.nextDialogueTree != null)
                {
                    DialogueTree branch = option.nextDialogueTree;
                    if (branch.dialogueNodes == null || branch.dialogueNodes.Count == 0)
                    {
                        Debug.LogWarning("Selected dialogue branch has no nodes.");
                        optionsAreVisible = true;
                        return;
                    }

                    dialogueReturnStack.Push(
                        new KeyValuePair<DialogueTree, int>(currentDialogueTree, currentIndex));
                    if (!string.IsNullOrEmpty(branch.treeID))
                    {
                        pendingDialogueIDs.Add(branch.treeID);
                    }

                    // Continue the existing conversation instead of starting a new one.
                    currentDialogueTree = branch;
                    currentIndex = 0;
                    ShowNextDialogue();
                }
                else
                {
                    ShowNextDialogue();
                }
            });
            instantiatedButtons.Add(gameObject);
        }
        GameObject gameObject2 = Object.Instantiate(scrollIndicatorPrefab, Vector3.zero, Quaternion.identity);
        gameObject2.transform.SetParent(switchOptionsIndicatorParent, worldPositionStays: false);
        gameObject2.transform.localPosition = Vector3.zero;
        instantiatedScrollIndicator = gameObject2;
        UpdateScrollIndicatorSprite();
        selectedOptionIndex = 0;
        UpdateHighlightedOption();
        UpdateSelectOptionIndicatorPosition();
        UpdateScrollIndicatorPosition();
    }

    private void UpdateScrollIndicatorPosition()
    {
        if (selectedOptionIndex >= 0 && selectedOptionIndex < instantiatedButtons.Count)
        {
            RectTransform component = instantiatedButtons[selectedOptionIndex].GetComponent<RectTransform>();
            Vector3 localPosition = new Vector3(component.localPosition.x + scrollIndicatorOffset, component.localPosition.y, component.localPosition.z);
            instantiatedScrollIndicator.transform.localPosition = localPosition;
        }
    }

    private void ClearOptions()
    {
        foreach (GameObject instantiatedButton in instantiatedButtons)
        {
            Object.Destroy(instantiatedButton);
        }
        instantiatedButtons.Clear();
        optionsAreVisible = false;
    }

    public void SelectOption(int optionIndex)
    {
        if (optionsAreVisible && optionIndex >= 0 && optionIndex < instantiatedButtons.Count)
        {
            selectedOptionIndex = optionIndex;
            UpdateHighlightedOption();
            instantiatedButtons[selectedOptionIndex].GetComponent<Button>().onClick.Invoke();
        }
    }

    public void SetAutomaticDialogueState(bool isAutomatic)
    {
        isAutomaticDialogueActive = isAutomatic;
    }

    public void StartNPCDialogue(DialogueTree dialogueTree, Transform npcTransform)
    {
        // Avoid overlapping or repeatedly restarting an unfinished speech bubble.
        if (activeNPCBubble != null)
        {
            return;
        }
        if (dialogueTree == null || dialogueTree.dialogueNodes == null ||
            dialogueTree.dialogueNodes.Count == 0 || string.IsNullOrEmpty(dialogueTree.treeID))
        {
            Debug.LogWarning("Dialogue tree is empty or null.");
            return;
        }
        if (GetDialogueProgress(dialogueTree.treeID))
        {
            Debug.Log("Dialogue with treeID " + dialogueTree.treeID + " has already been completed.");
            return;
        }
        DialogueNode dialogueNode = dialogueTree.dialogueNodes[0];
        GameObject gameObject = GameObject.Find(dialogueNode.npcName);
        if (gameObject == null)
        {
            Debug.LogWarning("NPC not found: " + dialogueNode.npcName);
            return;
        }
        Collider component = gameObject.GetComponent<Collider>();
        if (component == null)
        {
            Debug.LogWarning("NPC collider not found.");
            return;
        }
        Vector3 position = component.bounds.center + Vector3.up * 1.3f;
        activeNPCBubble = Object.Instantiate(npcDialogueTextPrefab, position, Quaternion.identity);
        activeNPCBubble.transform.SetParent(npcTransform);
        TMP_Text componentInChildren = activeNPCBubble.GetComponentInChildren<TMP_Text>();
        StartCoroutine(PlayNPCDialogueSequence(dialogueTree, componentInChildren));
    }

    private IEnumerator PlayNPCDialogueSequence(DialogueTree tree, TMP_Text textField)
    {
        EventInstance currentSound = default;
        bool allNodesPlayed = true;
        foreach (DialogueNode node in tree.dialogueNodes)
        {
            if (textField == null || activeNPCBubble == null ||
                (PlayerStats.Instance != null && !PlayerStats.Instance.IsAlive))
            {
                allNodesPlayed = false;
                break;
            }
            string fullText = node.dialogueText;
            textField.text = "";
            GameObject gameObject = GameObject.Find(node.npcName);
            if (gameObject == null)
            {
                Debug.LogWarning("NPC not found: " + node.npcName);
                allNodesPlayed = false;
                continue;
            }
            Collider component = gameObject.GetComponent<Collider>();
            if (component == null)
            {
                Debug.LogWarning("NPC collider not found.");
                allNodesPlayed = false;
                continue;
            }
            Vector3 position = component.bounds.center + Vector3.up * 1.3f;
            activeNPCBubble.transform.position = position;
            DialogueAudio audioSettings = node.dialogueAudio;
            int validCharCount = 0;
            int npcHash = node.npcName.GetHashCode();
            bool hasPlayedFirstSound = false;
            if (!node.useDialogueAudio)
            {
                if (currentSound.isValid())
                {
                    currentSound.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                    currentSound.release();
                }
                if (!node.fmodSoundEvent.IsNull)
                {
                    currentSound = RuntimeManager.CreateInstance(node.fmodSoundEvent);
                    currentSound.start();
                }
            }
            for (int i = 0; i < fullText.Length; i++)
            {
                if (textField == null || activeNPCBubble == null ||
                    (PlayerStats.Instance != null && !PlayerStats.Instance.IsAlive))
                {
                    allNodesPlayed = false;
                    break;
                }
                textField.text = fullText.Substring(0, i + 1);
                char c = fullText[i];
                if (node.useDialogueAudio && char.IsLetter(c))
                {
                    validCharCount++;
                    if (audioSettings != null && (!hasPlayedFirstSound || validCharCount % audioSettings.frequency == 0))
                    {
                        hasPlayedFirstSound = true;
                        if (currentSound.isValid())
                        {
                            currentSound.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                            currentSound.release();
                        }
                        int value = char.ToLower(c) - 97;
                        value = Mathf.Clamp(value, 0, audioSettings.fmodSoundEvents.Length - 1);
                        EventReference eventReference = audioSettings.fmodSoundEvents[value];
                        currentSound = RuntimeManager.CreateInstance(eventReference);
                        float pitch = Mathf.Lerp(audioSettings.minPitch, audioSettings.maxPitch, (float)Mathf.Abs(npcHash % 100) / 100f);
                        currentSound.setPitch(pitch);
                        GameObject gameObject2 = null;
                        if (!string.IsNullOrEmpty(node.npcName))
                        {
                            gameObject2 = GameObject.Find(node.npcName);
                        }
                        if (gameObject2 == null)
                        {
                            gameObject2 = GameObject.FindWithTag("PlayerCamera");
                        }
                        if (gameObject2 != null)
                        {
                            currentSound.set3DAttributes(gameObject2.transform.To3DAttributes());
                        }
                        currentSound.start();
                    }
                }
                yield return new WaitForSeconds(scrollSpeed);
            }
            if (textField == null || activeNPCBubble == null ||
                (PlayerStats.Instance != null && !PlayerStats.Instance.IsAlive))
            {
                allNodesPlayed = false;
                break;
            }
            yield return new WaitForSeconds(3f);
        }
        if (currentSound.isValid())
        {
            currentSound.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            currentSound.release();
        }
        if (allNodesPlayed && textField != null && activeNPCBubble != null &&
            (PlayerStats.Instance == null || PlayerStats.Instance.IsAlive))
        {
            SetDialogueProgress(tree.treeID, isCompleted: true);
            Debug.Log("NPC dialogue completed: " + tree.treeID);
        }
        Object.Destroy(activeNPCBubble);
        activeNPCBubble = null;
    }
    public void DebugHandReferences()
    {
        if (playerHands == null)
        {
            Debug.LogWarning("[Dialogue] Player Hands array is null.");
            return;
        }

        for (int i = 0; i < playerHands.Length; i++)
        {
            GameObject hand = playerHands[i];

            if (hand == null)
            {
                bool wasDestroyed =
                    !object.ReferenceEquals(hand, null);

                Debug.LogWarning(
                    "[Dialogue] Hand " + i +
                    (wasDestroyed
                        ? " is a DESTROYED REFERENCE!"
                        : " is NULL!")
                );

                continue;
            }

            Debug.Log(
                "[Dialogue] Hand " + i +
                " | Name: " + hand.name +
                " | ID: " + hand.GetInstanceID() +
                " | Root: " + hand.transform.root.name +
                " | Root ID: " + hand.transform.root.GetInstanceID() +
                " | Active: " + hand.activeInHierarchy
            );
        }
    }
}

