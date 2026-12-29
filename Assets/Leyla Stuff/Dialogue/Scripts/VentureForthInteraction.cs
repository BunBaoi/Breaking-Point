using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class VentureForthInteraction : MonoBehaviour
{
    [Header("Teleport Settings")]
    [SerializeField]
    private string sceneName;

    [SerializeField]
    private string teleportLocationTag = "";

    [Header("Set Bool")]
    [SerializeField]
    private string boolName;

    [Header("Interact Text Settings")]
    [SerializeField]
    private GameObject interactTextPrefab;

    [SerializeField]
    private float yAxis = -8f;

    [SerializeField]
    private float defaultYAxis = 1f;

    private GameObject interactTextInstance;

    private bool playerInRange;

    private Transform player;

    private SpriteRenderer spriteRenderer;

    private GameObject iconObject;

    [Header("Player Inputs")]
    [SerializeField]
    private string interactActionName = "Interact";

    [SerializeField]
    private InputActionAsset inputActions;

    private InputAction interactAction;

    [Header("UI Settings")]
    [SerializeField]
    private GameObject ventureForthPanel;

    [SerializeField]
    private Button ventureForthButton;

    [SerializeField]
    private Button cancelVentureForthButton;

    // Only the interaction that opened the panel can confirm or cancel it.
    private static VentureForthInteraction activeInteraction;
    private static int lastPanelClosedFrame = -1;

    [Header("Other Scripts")]
    [SerializeField]
    private InventoryManager inventoryManager;

    [SerializeField]
    private Canvas inventoryCanvas;

    [Header("Bool Conditions")]
    [SerializeField]
    private List<string> requiredBoolKeysTrue = new List<string>();

    [SerializeField]
    private List<string> requiredBoolKeysFalse = new List<string>();

    public static bool IsVentureForthPanelOpen { get; private set; }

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
        interactAction = inputActions.FindAction(interactActionName);
        if (interactAction != null)
        {
            interactAction.Enable();
        }
        else
        {
            Debug.LogError("Input action '" + interactActionName + "' not found in Input Action Asset!");
        }
        if (ventureForthButton != null)
        {
            ventureForthButton.onClick.AddListener(OnVentureForthButtonClicked);
        }
        if (cancelVentureForthButton != null)
        {
            cancelVentureForthButton.onClick.AddListener(HideVentureForthPanel);
        }
    }

    private void OnDestroy()
    {
        if (ventureForthButton != null)
        {
            ventureForthButton.onClick.RemoveListener(OnVentureForthButtonClicked);
        }
        if (cancelVentureForthButton != null)
        {
            cancelVentureForthButton.onClick.RemoveListener(HideVentureForthPanel);
        }

        if (activeInteraction == this)
        {
            activeInteraction = null;
            IsVentureForthPanelOpen = false;
            lastPanelClosedFrame = Time.frameCount;
            Time.timeScale = 1f;
        }
    }

    private void OnVentureForthButtonClicked()
    {
        if (!IsVentureForthPanelOpen || activeInteraction != this)
        {
            return;
        }

        if (PlayerManager.Instance == null)
        {
            Debug.LogError("[Venture Forth] PlayerManager not found.");
            return;
        }

        Debug.Log("[Venture Forth] Yes clicked.");

        // Resume gameplay and clear the confirmation panel BEFORE loading.
        HideVentureForthPanel();

        if (BoolManager.Instance != null && !string.IsNullOrEmpty(boolName))
        {
            BoolManager.Instance.SetBool(boolName, value: true);
        }

        Debug.Log("[Venture Forth] Teleporting to " + sceneName +
                  ". Time scale: " + Time.timeScale);
        PlayerManager.Instance.TeleportToScene(sceneName, teleportLocationTag);
    }

    private bool CanVentureForth()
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

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && CanVentureForth())
        {
            player = other.transform;
            playerInRange = true;
            ShowInteractText();
            if (interactTextInstance != null)
            {
                UpdateSprite(iconObject.gameObject, interactActionName);
            }
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player") && playerInRange && CanVentureForth() && interactTextInstance != null)
        {
            UpdateSprite(iconObject.gameObject, interactActionName);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            player = null;
            playerInRange = false;
            HideInteractText();
        }
    }

    private void ShowInteractText()
    {
        if (!(interactTextPrefab != null) || !(interactTextInstance == null))
        {
            return;
        }
        interactTextInstance = Object.Instantiate(interactTextPrefab);
        interactTextInstance.transform.SetParent(base.transform, worldPositionStays: false);
        Transform transform = base.transform.Find("Venture Forth");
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
        string text = "Venture Forth";
        KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(interactActionName);
        TextMeshPro component2 = interactTextInstance.GetComponent<TextMeshPro>();
        if (!(component2 != null))
        {
            return;
        }
        component2.text = "Venture Forth";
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
                text = "[" + text2 + "] Venture Forth";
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

    private void Update()
    {
        if (!IsVentureForthPanelOpen &&
            lastPanelClosedFrame != Time.frameCount &&
            playerInRange && interactAction != null &&
            interactAction.triggered && CanVentureForth())
        {
            OpenVentureForthPanel();
        }
        GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
        if (playerInRange && interactTextInstance != null && player != null && gameObject != null)
        {
            Vector3 vector = player.position - interactTextInstance.transform.position;
            vector.y = 0f;
            interactTextInstance.transform.forward = -vector.normalized;
            Vector3 eulerAngles = interactTextInstance.transform.eulerAngles;
            eulerAngles.x = gameObject.transform.eulerAngles.x;
            interactTextInstance.transform.eulerAngles = eulerAngles;
        }
    }

    private void OpenVentureForthPanel()
    {
        if (IsVentureForthPanelOpen || ventureForthPanel == null)
        {
            return;
        }

        activeInteraction = this;
        IsVentureForthPanelOpen = true;
        ventureForthPanel.SetActive(value: true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (!(gameObject != null))
        {
            return;
        }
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

    public void HideVentureForthPanel()
    {
        if (!IsVentureForthPanelOpen || activeInteraction != this)
        {
            return;
        }

        // Prevent the same controller press from reopening the panel.
        lastPanelClosedFrame = Time.frameCount;
        IsVentureForthPanelOpen = false;
        activeInteraction = null;

        if (ventureForthPanel != null)
        {
            ventureForthPanel.SetActive(value: false);
        }
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Debug.Log("[Venture Forth] Panel closed.");
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (!(gameObject != null))
        {
            return;
        }
        inventoryManager = gameObject.GetComponent<InventoryManager>();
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
}
