using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class BedManager : MonoBehaviour
{
    [Header("Bed Settings")]
    [SerializeField]
    private Transform player;

    [SerializeField]
    private Transform bed;

    [SerializeField]
    private string bedTag = "Bed";

    [SerializeField]
    private string playerTag = "Player";

    [SerializeField]
    private float rotationSpeed = 2f;

    [SerializeField]
    private float zPositionOffset = 1f;

    [SerializeField]
    private float xPositionOffset = 1f;

    [SerializeField]
    private float yPositionOffset = 0.1f;

    [Header("UI Settings")]
    [SerializeField]
    private CanvasGroup fadeCanvas;

    [SerializeField]
    private float fadeDuration = 0.5f;

    [Header("Interact Text Settings")]
    [SerializeField]
    private float yAxis = 0.2f;

    [SerializeField]
    private float defaultYAxis = 0.2f;

    [Header("Cinematic Sequence")]
    [SerializeField]
    private string cinematicSequenceTag = "";

    [SerializeField]
    private CinematicSequence cinematicSequence;

    // Keep the exact sequence that the bed subscribed to.
    private CinematicSequence activeBedCinematic;

    [SerializeField]
    private CameraController cameraController;

    [Header("Keybinds")]
    [SerializeField]
    private InputActionAsset inputActions;

    [SerializeField]
    private string interactActionName = "Interact";

    [SerializeField]
    private GameObject interactTextPrefab;

    private GameObject interactTextInstance;

    private GameObject iconObject;

    private InputAction interactAction;

    private SpriteRenderer spriteRenderer;

    [Header("Bool Conditions")]
    [SerializeField]
    private List<string> requiredBoolKeysTrue = new List<string>();

    [SerializeField]
    private List<string> requiredBoolKeysFalse = new List<string>();

    [SerializeField]
    private string boolKey = "SleptInBed";

    [SerializeField]
    private bool hasSetTime;

    [SerializeField]
    private bool isInteracting;

    [SerializeField]
    private bool inTrigger;

    [Header("Other Scripts")]
    [SerializeField]
    private PlayerMovement playerMovement;

    [SerializeField]
    private DayNightCycle dayNightCycle;

    [Header("Inventory Setups")]
    [SerializeField]
    private InventoryManager inventoryManager;

    [SerializeField]
    private Canvas inventoryCanvas;

    private Camera playerCamera;

    private void Awake()
    {
        if (inputActions == null)
        {
            inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
            if (inputActions == null)
            {
                Debug.LogError("PlayerInputs asset not found in Resources/Keybinds folder!");
            }
        }
    }

    private void Start()
    {
        playerCamera = GameObject.FindGameObjectWithTag("PlayerCamera")?.GetComponent<Camera>();
        if (playerCamera == null)
        {
            Debug.LogError("PlayerCamera not found! Make sure the camera is tagged correctly.");
        }
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag(playerTag)?.transform;
        }
        interactAction = inputActions.FindAction(interactActionName);
        if (interactAction != null)
        {
            interactAction.Enable();
        }
        else
        {
            Debug.LogError("Input action '" + interactActionName + "' not found in Input Action Asset!");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !isInteracting)
        {
            inTrigger = true;
            player = GameObject.FindGameObjectWithTag(playerTag)?.transform;
        }
    }

    private void ShowInteractText()
    {
        if (!(interactTextInstance == null) || !(interactTextPrefab != null))
        {
            return;
        }
        interactTextInstance = Object.Instantiate(interactTextPrefab);
        interactTextInstance.transform.SetParent(base.transform, worldPositionStays: false);
        Transform transform = base.transform.Find("Bed Mesh");
        if (transform != null)
        {
            Collider component = transform.GetComponent<Collider>();
            if (component != null)
            {
                Vector3 max = component.bounds.max;
                Vector3 vector = interactTextInstance.transform.InverseTransformPoint(max);
                interactTextInstance.transform.localPosition = new Vector3(0f, vector.y + yAxis, 0f);
            }
            else
            {
                interactTextInstance.transform.localPosition = new Vector3(0f, defaultYAxis, 0f);
            }
        }
        else
        {
            interactTextInstance.transform.localPosition = new Vector3(0f, defaultYAxis, 0f);
        }
        string text = "Sleep";
        KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(interactActionName);
        TextMeshPro component2 = interactTextInstance.GetComponent<TextMeshPro>();
        if (!(component2 != null))
        {
            return;
        }
        component2.text = "Sleep";
        if (keybinding == null)
        {
            return;
        }
        Sprite sprite = (KeyBindingManager.Instance.IsUsingController() ? keybinding.controllerSprite : keybinding.keySprite);
        if (sprite != null)
        {
            iconObject = new GameObject("KeybindIcon");
            iconObject.transform.SetParent(interactTextInstance.transform);
            float x = (0f - component2.preferredWidth) / 2f - 0.04f;
            iconObject.transform.localPosition = new Vector3(x, 0f, 0f);
            iconObject.transform.rotation = interactTextInstance.transform.rotation;
            spriteRenderer = iconObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = 1;
            UpdateSpriteScale();
            UpdateSprite(iconObject.gameObject, interactActionName);
        }
        else
        {
            string text2 = "";
            InputAction inputAction = inputActions.FindAction(interactActionName);
            if (inputAction != null)
            {
                text2 = ((!KeyBindingManager.Instance.IsUsingController()) ? inputAction.bindings[0].ToDisplayString() : inputAction.bindings[1].ToDisplayString());
                text2 = text2.Replace("Press ", "").Trim();
                text = "[" + text2 + "] Sleep";
            }
            else
            {
                Debug.LogError("Interact action not found in InputActionAsset");
            }
        }
        component2.text = text;
    }

    private void HideInteractText()
    {
        if (interactTextInstance != null)
        {
            Object.Destroy(interactTextInstance);
            interactTextInstance = null;
        }
    }

    private void UpdateSprite(GameObject iconObject, string actionName)
    {
        if (KeyBindingManager.Instance == null || iconObject == null || inputActions == null)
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
        bool flag = KeyBindingManager.Instance.IsUsingController();
        KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(actionName);
        if (keybinding != null)
        {
            iconObject.GetComponent<SpriteRenderer>().sprite = (KeyBindingManager.Instance.IsUsingController() ? keybinding.controllerSprite : keybinding.keySprite);
            Animator animator = iconObject.GetComponent<Animator>();
            if (animator == null)
            {
                animator = iconObject.AddComponent<Animator>();
            }
            animator.enabled = true;
            string text = (flag ? "UI/Controller/" : "UI/Keyboard/");
            string text2 = KeyBindingManager.Instance.GetSanitisedKeyName(sanitisedKeyName) + ".sprite";
            RuntimeAnimatorController runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(text + text2);
            if (runtimeAnimatorController != null)
            {
                animator.runtimeAnimatorController = runtimeAnimatorController;
                Debug.Log("Assigned animator '" + text2 + "' to " + iconObject.name);
            }
            else
            {
                Debug.LogError("Animator '" + text2 + "' not found in " + text);
            }
        }
    }

    private void UpdateSpriteScale()
    {
        if (spriteRenderer == null)
        {
            return;
        }
        InputAction inputAction = inputActions.FindAction(interactActionName);
        if (inputAction == null)
        {
            return;
        }
        int num = (KeyBindingManager.Instance.IsUsingController() ? 1 : 0);
        if (inputAction.bindings.Count > num)
        {
            InputBinding inputBinding = inputAction.bindings[num];
            string sanitisedKeyName = KeyBindingManager.Instance.GetSanitisedKeyName(inputBinding.effectivePath);
            if (string.IsNullOrEmpty(sanitisedKeyName))
            {
                Debug.LogWarning("No key binding found for action: " + interactActionName);
                return;
            }
            Debug.Log("Bound Key or Button for action '" + interactActionName + "': " + sanitisedKeyName);
            float num2 = ((sanitisedKeyName.Contains("Mouse") || sanitisedKeyName.Contains("Click") || sanitisedKeyName.Contains("Scroll") || sanitisedKeyName.Contains("leftStick") || sanitisedKeyName.Contains("rightStick")) ? 0.2f : 0.08f);
            spriteRenderer.transform.localScale = new Vector3(num2, num2, num2);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player") && inTrigger && interactTextInstance != null)
        {
            UpdateSprite(iconObject.gameObject, interactActionName);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            inTrigger = false;
            if (interactTextInstance != null)
            {
                HideInteractText();
            }
        }
    }

    private void Update()
    {
        if (inTrigger && interactTextInstance != null && player != null)
        {
            GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
            if (gameObject != null)
            {
                Vector3 vector = player.position - interactTextInstance.transform.position;
                vector.y = 0f;
                interactTextInstance.transform.forward = -vector.normalized;
                Vector3 eulerAngles = interactTextInstance.transform.eulerAngles;
                eulerAngles.x = gameObject.transform.eulerAngles.x;
                interactTextInstance.transform.eulerAngles = eulerAngles;
            }
        }
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        Debug.DrawRay(ray.origin, ray.direction * 3f, Color.red, 1f);
        int layerMask = ~LayerMask.GetMask("Ignore Raycast");
        if (Physics.Raycast(ray, out var hitInfo, 3f, layerMask, QueryTriggerInteraction.Ignore))
        {
            if (hitInfo.collider.CompareTag(bedTag) && inTrigger)
            {
                ShowInteractText();
            }
            else
            {
                HideInteractText();
            }
            if (interactAction.triggered && inTrigger)
            {
                if (hitInfo.collider.CompareTag(bedTag) && !isInteracting &&
                    !CinematicSequence.IsCinematicActive &&
                    (SaveManager.Instance == null || !SaveManager.Instance.IsLoadingGame))
                {
                    Debug.Log("Bed detected! Starting interaction.");
                    bed = hitInfo.collider.transform;
                    HideInteractText();
                    StartCoroutine(HandleBedInteraction());
                }
                else
                {
                    Debug.Log("Raycast hit, but not a bed.");
                }
            }
        }
        else
        {
            Debug.Log("Raycast hit nothing, hiding text");
            HideInteractText();
        }
        if (spriteRenderer != null)
        {
            UpdateSpriteScale();
        }
    }

    private IEnumerator HandleBedInteraction()
    {
        isInteracting = true;
        GameObject gameObject = GameObject.FindGameObjectWithTag(playerTag);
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
            GameObject gameObject2 = GameObject.FindGameObjectWithTag("PlayerCamera");
            cameraController = gameObject2.GetComponent<CameraController>();
            if (cameraController != null)
            {
                cameraController.SetLookState(state: false);
            }
            playerMovement = gameObject.GetComponent<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.SetMovementState(state: false);
            }
            PlayerStats.Instance.FadeOut();
        }
        Collider component = bed.GetComponent<Collider>();
        if (component == null)
        {
            Debug.LogError("No collider found on the bed object!");
            yield break;
        }
        Vector3 vector = component.bounds.center + bed.transform.up * (component.bounds.extents.y + yPositionOffset) + bed.transform.right * xPositionOffset + bed.transform.forward * zPositionOffset;
        player.transform.position = vector;
        player.transform.rotation = bed.transform.rotation;
        Debug.Log($"Teleporting player to: {vector}");
        CharacterController characterController = player.GetComponent<CharacterController>();
        if (characterController != null)
        {
            characterController.enabled = false;
        }
        player.position = vector;
        player.rotation = Quaternion.Euler(player.eulerAngles.x, bed.rotation.eulerAngles.y, player.eulerAngles.z);
        Quaternion targetRotation = Quaternion.Euler(-90f, player.rotation.eulerAngles.y, player.rotation.eulerAngles.z);
        while (Quaternion.Angle(player.rotation, targetRotation) > 0.1f)
        {
            player.rotation = Quaternion.Slerp(player.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            yield return null;
        }
        yield return StartCoroutine(BlinkScreen());

        yield return new WaitForSeconds(0.5f);

        bool canStartCinematic = CanStartCinematic();
        Debug.Log("[Bed] Blink finished. Bed cinematic conditions met: " + canStartCinematic);

        // Beds without an assigned cinematic can still set their normal sleep bool.
        if (canStartCinematic &&
            string.IsNullOrEmpty(cinematicSequenceTag) && cinematicSequence == null)
        {
            if (!string.IsNullOrEmpty(boolKey) && !BoolManager.Instance.GetBool(boolKey))
            {
                BoolManager.Instance.SetBool(boolKey, value: true);
            }
        }

        // The bed's bool conditions AND the cinematic's completion must allow playback.
        if (canStartCinematic && StartCinematicByTag(cinematicSequenceTag))
        {
            Debug.Log("[Bed] Cinematic started. Waiting for completion.");
            yield break;
        }
        else
        {
            Debug.Log("[Bed] No cinematic started. Continuing normal wake-up.");
            yield return StartCoroutine(FadeScreen(fadeToBlack: false));
            Quaternion uprightRotation = Quaternion.Euler(0f, player.eulerAngles.y, 0f);
            while (Quaternion.Angle(player.rotation, uprightRotation) > 0.1f)
            {
                if (inventoryManager != null)
                {
                    inventoryManager.enabled = false;
                    inventoryCanvas.gameObject.SetActive(value: false);
                }
                cameraController.SetLookState(state: false);
                playerMovement.SetMovementState(state: false);
                player.rotation = Quaternion.Slerp(player.rotation, uprightRotation, rotationSpeed * Time.deltaTime);
                yield return null;
            }
            PlayerStats.Instance.ReplenishEnergy(100f);
            PlayerStats.Instance.FadeIn();
            SaveManager.Instance.SaveGame();
            DayNightCycle.Instance.StartTime();
            cameraController.SetLookState(state: true);
            playerMovement.SetMovementState(state: true);
            if (characterController != null)
            {
                characterController.enabled = true;
            }
            if (inventoryManager != null)
            {
                inventoryManager.enabled = true;
                inventoryCanvas.gameObject.SetActive(value: true);
            }
        }
        hasSetTime = false;
        isInteracting = false;
        Debug.Log("[Bed] Normal wake-up finished.");
    }

    private bool StartCinematicByTag(string tag)
    {
        if (CinematicSequence.IsCinematicActive ||
            (SaveManager.Instance != null && SaveManager.Instance.IsLoadingGame))
        {
            return false;
        }

        // Preserve the tag-based lookup, with the existing Inspector reference as a
        // fallback when no tag is assigned.
        CinematicSequence component = cinematicSequence;
        if (!string.IsNullOrEmpty(tag))
        {
            GameObject cinematicObject = GameObject.FindWithTag(tag);
            component = cinematicObject != null
                ? cinematicObject.GetComponent<CinematicSequence>()
                : null;
        }

        if (component == null || !component.isActiveAndEnabled)
        {
            if (!string.IsNullOrEmpty(tag) || cinematicSequence != null)
            {
                Debug.LogWarning("[Bed] No active CinematicSequence found for this bed.");
            }
            return false;
        }

        // Never write a cinematic trigger bool or start a cinematic that is complete.
        if (!component.CanTrackCompletion)
        {
            Debug.LogWarning("[Bed] Assign a cinematic ID and ensure CutsceneTracker exists.");
            return false;
        }

        if (component.HasCompleted)
        {
            Debug.Log("[Bed] Cinematic already completed. Waking up normally.");
            return false;
        }

        if (string.IsNullOrEmpty(boolKey))
        {
            Debug.LogWarning("[Bed] The cinematic trigger Bool Key is not assigned.");
            return false;
        }

        // Subscribe before setting the trigger bool, in case setting it starts
        // this same cinematic through another event.
        activeBedCinematic = component;
        component.OnCinematicFinished -= RotatePlayerUpright;
        component.OnCinematicStarted -= FadeOutBlack;
        component.OnCinematicFinished += RotatePlayerUpright;
        component.OnCinematicStarted += FadeOutBlack;

        if (!BoolManager.Instance.GetBool(boolKey))
        {
            BoolManager.Instance.SetBool(boolKey, value: true);
        }

        // The cinematic may require the bed's trigger bool to be true, so check
        // its own conditions after setting that bool.
        if (!component.IsPlaying &&
            BoolManager.Instance.GetBool(boolKey) &&
            !CinematicSequence.IsCinematicActive &&
            component.AreConditionsMet())
        {
            component.StartCinematic();
        }

        // Only wait if this exact sequence started, not another cinematic.
        if (component.IsPlaying)
        {
            return true;
        }

        ClearCinematicCallbacks();
        Debug.Log("[Bed] Cinematic did not start. Waking up normally.");
        return false;
    }

    private void ClearCinematicCallbacks()
    {
        if (activeBedCinematic != null)
        {
            activeBedCinematic.OnCinematicFinished -= RotatePlayerUpright;
            activeBedCinematic.OnCinematicStarted -= FadeOutBlack;
        }

        activeBedCinematic = null;
    }

    private bool CanStartCinematic()
    {
        foreach (string item in requiredBoolKeysTrue)
        {
            if (!BoolManager.Instance.GetBool(item))
            {
                return false;
            }
        }
        foreach (string item2 in requiredBoolKeysFalse)
        {
            if (BoolManager.Instance.GetBool(item2))
            {
                return false;
            }
        }
        return true;
    }

    private void FadeOutBlack()
    {
        if (activeBedCinematic != null)
        {
            activeBedCinematic.OnCinematicStarted -= FadeOutBlack;
        }

        StartCoroutine(FadeOutBlackCoroutine());
    }

    private IEnumerator FadeOutBlackCoroutine()
    {
        yield return StartCoroutine(FadeScreen(fadeToBlack: false));
    }

    private void RotatePlayerUpright()
    {
        ClearCinematicCallbacks();
        StartCoroutine(RotatePlayerUprightCoroutine());
    }

    private IEnumerator RotatePlayerUprightCoroutine()
    {
        if (fadeCanvas.alpha > 0f)
        {
            yield return StartCoroutine(FadeScreen(fadeToBlack: false));
        }

        Quaternion uprightRotation = Quaternion.Euler(0f, player.eulerAngles.y, 0f);
        while (Quaternion.Angle(player.rotation, uprightRotation) > 0.1f)
        {
            cameraController.SetLookState(state: false);
            playerMovement.SetMovementState(state: false);
            player.rotation = Quaternion.Slerp(player.rotation, uprightRotation, rotationSpeed * Time.deltaTime);
            yield return null;
        }
        PlayerStats.Instance.ReplenishEnergy(100f);
        PlayerStats.Instance.FadeIn();
        if (inventoryManager != null)
        {
            inventoryManager.enabled = true;
            inventoryCanvas.gameObject.SetActive(value: true);
        }
        CharacterController component2 = player.GetComponent<CharacterController>();
        if (component2 != null)
        {
            component2.enabled = true;
        }
        SaveManager.Instance.SaveGame();
        cameraController.SetLookState(state: true);
        playerMovement.SetMovementState(state: true);
        DayNightCycle.Instance.StartTime();
        hasSetTime = false;
        isInteracting = false;
    }

    private void OnDestroy()
    {
        ClearCinematicCallbacks();
    }

    private IEnumerator BlinkScreen()
    {
        yield return StartCoroutine(FadeScreen(fadeToBlack: true));
        yield return new WaitForSeconds(0.2f);
        yield return StartCoroutine(FadeScreen(fadeToBlack: false));
        yield return new WaitForSeconds(0.2f);
        yield return StartCoroutine(FadeScreen(fadeToBlack: true));
        yield return new WaitForSeconds(1f);
        if (!hasSetTime)
        {
            DayNightCycle.Instance.SetTime(6, 0, newDay: true);
            DayNightCycle.Instance.StopTime();
            hasSetTime = true;
        }
    }

    private IEnumerator FadeScreen(bool fadeToBlack)
    {
        float targetAlpha = (fadeToBlack ? 1f : 0f);
        float startAlpha = fadeCanvas.alpha;
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            fadeCanvas.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / fadeDuration);
            yield return null;
        }
        fadeCanvas.alpha = targetAlpha;
    }
}
