using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using FMODUnity;

public class QTEManager : MonoBehaviour
{
    public static QTEManager Instance;

    [Header("Input Settings")]
    [SerializeField] private InputActionAsset inputActions;

    [SerializeField] private string ignoredActionMapName = "Player Movement";

    [SerializeField]
    private List<string> qteActionNames =
        new List<string>
        {
            "QTEButton1",
            "QTEButton2",
            "QTEButton3",
            "QTEButton4"
        };

    [Header("UI")]
    [SerializeField] private GameObject qteIconPrefab;
    [SerializeField] private Transform iconSpawnPoint;

    [Header("Timing")]
    [SerializeField] private float qteTimeLimit = 5f;

    [Header("QTE Animation Audio")]
    [SerializeField]
    private List<EventReference> qteAnimationSounds =
        new List<EventReference>();

    private int qteSoundIndex;

    private GameObject currentIcon;
    private string currentActionName;
    private string expectedBindingPath;

    private bool qteActive;
    private bool qteSequenceActive;
    private bool qteUsesController;

    private Coroutine qteRoutine;

    private PlayerMovement playerMovement;
    private Image fillImage;
    private Transform targetLocation;
    private QTETrigger nextQTETrigger;

    private enum QTEInputResult
    {
        None,
        Correct,
        Wrong
    }

    private QTEInputResult pendingInput;
    private string wrongButtonName;

    public bool IsQTEActive => qteActive;
    public bool IsQTESequenceActive => qteSequenceActive;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void OnEnable()
    {
        if (Instance == this)
        {
            InputSystem.onEvent += OnInputEvent;
        }
    }

    private void OnDisable()
    {
        InputSystem.onEvent -= OnInputEvent;

        StopAllCoroutines();

        if (qteSequenceActive && playerMovement != null)
        {
            playerMovement.SetAnimationSpeedOverride(false);
            playerMovement.SetMovementState(true);
        }

        ClearPrompt();
        qteSequenceActive = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private bool IsIgnoredMovementInput(InputControl control)
    {
        if (inputActions == null)
        {
            return false;
        }

        InputActionMap movementMap =
            inputActions.FindActionMap(ignoredActionMapName);

        if (movementMap == null)
        {
            return false;
        }

        foreach (InputAction action in movementMap.actions)
        {
            // Do not exclude the QTE actions themselves.
            if (qteActionNames.Contains(action.name))
            {
                continue;
            }

            foreach (InputBinding binding in action.bindings)
            {
                // Skip composite roots, but check their individual bindings.
                if (binding.isComposite ||
                    string.IsNullOrEmpty(binding.effectivePath))
                {
                    continue;
                }

                if (InputControlPath.MatchesPrefix(
                    binding.effectivePath, control))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void OnInputEvent(
    InputEventPtr eventPtr,
    InputDevice device)
    {
        if (!qteActive ||
            string.IsNullOrEmpty(expectedBindingPath) ||
            pendingInput == QTEInputResult.Wrong)
        {
            return;
        }

        if (!(device is Keyboard) &&
            !(device is Mouse) &&
            !(device is Gamepad))
        {
            return;
        }

        bool correctButtonPressed = false;

        foreach (InputControl control in
                 eventPtr.GetAllButtonPresses(buttonControlsOnly: true))
        {
            // Ignore buttons that are already being held.
            if (control is ButtonControl button && button.isPressed)
            {
                continue;
            }

            // Always prioritise the correct QTE button.
            if (InputControlPath.Matches(expectedBindingPath, control))
            {
                correctButtonPressed = true;
                continue;
            }

            // Ignore controls assigned to the Player Movement action map.
            if (IsIgnoredMovementInput(control))
            {
                continue;
            }

            // Any other button causes QTE failure.
            wrongButtonName = control.displayName;

            Debug.Log("QTE failed from input: " + control.path);

            pendingInput = QTEInputResult.Wrong;
            return;
        }

        if (correctButtonPressed)
        {
            pendingInput = QTEInputResult.Correct;
        }
    }

    private void Update()
    {
        if (!qteActive)
        {
            return;
        }

        if (pendingInput == QTEInputResult.Wrong)
        {
            Debug.Log("Wrong button pressed: " + wrongButtonName);
            FailQTE();
        }
        else if (pendingInput == QTEInputResult.Correct)
        {
            SucceedQTE();
        }
    }

    public void StartQTE(
        Transform destination,
        QTETrigger nextTrigger = null)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerMovement = player.GetComponent<PlayerMovement>();
        }

        // Reset the audio sequence only when starting a new chain.
        if (!qteSequenceActive)
        {
            qteSoundIndex = 0;
            qteSequenceActive = true;
        }

        targetLocation = destination;
        nextQTETrigger = nextTrigger;

        if (nextQTETrigger != null)
        {
            nextQTETrigger.DisableAutoTrigger();
        }

        if (qteRoutine != null)
        {
            StopCoroutine(qteRoutine);
        }

        ClearPrompt();

        qteRoutine = StartCoroutine(QTERoutine());
    }

    private IEnumerator QTERoutine()
    {
        if (inputActions == null || qteActionNames.Count == 0)
        {
            Debug.LogError("QTE input actions are not configured.");
            nextQTETrigger = null;
            EndQTE();
            yield break;
        }

        currentActionName =
            qteActionNames[Random.Range(0, qteActionNames.Count)];

        InputAction inputAction =
            inputActions.FindAction(currentActionName);

        if (inputAction == null)
        {
            Debug.LogError(
                "Input Action '" + currentActionName + "' not found!"
            );

            nextQTETrigger = null;
            EndQTE();
            yield break;
        }

        // Remember which device was used when displaying the icon.
        qteUsesController =
            KeyBindingManager.Instance != null &&
            KeyBindingManager.Instance.IsUsingController();

        int bindingIndex = qteUsesController ? 1 : 0;

        if (inputAction.bindings.Count <= bindingIndex ||
            string.IsNullOrEmpty(
                inputAction.bindings[bindingIndex].effectivePath))
        {
            Debug.LogError("QTE binding could not be found.");

            nextQTETrigger = null;
            EndQTE();
            yield break;
        }

        expectedBindingPath =
            inputAction.bindings[bindingIndex].effectivePath;

        if (playerMovement != null)
        {
            playerMovement.SetMovementState(false);
        }

        pendingInput = QTEInputResult.None;

        currentIcon = Instantiate(qteIconPrefab, iconSpawnPoint);

        Transform fillTransform = currentIcon.transform.Find("Fill");

        if (fillTransform != null)
        {
            fillImage = fillTransform.GetComponent<Image>();

            if (fillImage != null)
            {
                fillImage.fillAmount = 1f;
            }
        }
        else
        {
            Debug.LogWarning("Fill image not found in QTE icon prefab.");
        }

        UpdateSprite(currentIcon, currentActionName);

        qteActive = true;

        float timer = 0f;

        while (timer < qteTimeLimit)
        {
            if (!qteActive)
            {
                yield break;
            }

            timer += Time.deltaTime;

            if (fillImage != null)
            {
                fillImage.fillAmount =
                    Mathf.Clamp01(1f - timer / qteTimeLimit);
            }

            yield return null;
        }

        FailQTE();
    }

    private void SucceedQTE()
    {
        if (!qteActive)
        {
            return;
        }

        Debug.Log("QTE SUCCESS!");

        ClearPrompt();

        StartCoroutine(MovePlayerToTarget());
    }

    private IEnumerator MovePlayerToTarget()
    {
        if (playerMovement != null)
        {
            playerMovement.SetMovementState(false);
            playerMovement.SetAnimationSpeedOverride(true, 0.5f);
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null || targetLocation == null)
        {
            nextQTETrigger = null;
            EndQTE();
            yield break;
        }

        float duration = 1.5f;
        float elapsed = 0f;

        Vector3 startPos = player.transform.position;
        Vector3 endPos = targetLocation.position;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            player.transform.position =
                Vector3.Lerp(startPos, endPos, t);

            yield return null;
        }

        player.transform.position = endPos;

        QTETrigger nextTrigger = nextQTETrigger;

        EndQTE();

        if (nextTrigger != null)
        {
            yield return new WaitForSeconds(0.2f);

            if (qteSequenceActive)
            {
                nextTrigger.TriggerManually();
            }
        }
    }

    private void FailQTE()
    {
        if (!qteActive)
        {
            return;
        }

        Debug.Log("QTE FAILED! Player dies.");

        // End the sequence without restoring player movement.
        EndQTE(true);

        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.PlayerDeath();
        }
        else
        {
            Debug.LogError("PlayerStats instance could not be found.");
        }
    }

    private void ClearPrompt()
    {
        qteActive = false;
        pendingInput = QTEInputResult.None;
        expectedBindingPath = null;

        if (currentIcon != null)
        {
            Destroy(currentIcon);
            currentIcon = null;
        }

        fillImage = null;
    }

    private void EndQTE(bool failed = false)
    {
        ClearPrompt();

        if (playerMovement != null)
        {
            playerMovement.SetAnimationSpeedOverride(false);

            if (!failed && nextQTETrigger == null)
            {
                playerMovement.SetMovementState(true);
            }
        }

        // Keep the sequence active between chained QTEs.
        if (failed || nextQTETrigger == null)
        {
            qteSequenceActive = false;
        }
    }

    // Called from the player's existing animation sound event.
    public bool TryPlayQTEAnimationSound(GameObject soundSource)
    {
        if (!qteSequenceActive ||
            qteAnimationSounds == null ||
            qteAnimationSounds.Count == 0 ||
            soundSource == null)
        {
            return false;
        }

        qteSoundIndex %= qteAnimationSounds.Count;

        EventReference sound = qteAnimationSounds[qteSoundIndex];

        // Advance through the list in order.
        qteSoundIndex =
            (qteSoundIndex + 1) % qteAnimationSounds.Count;

        if (sound.IsNull)
        {
            return false;
        }

        RuntimeManager.PlayOneShotAttached(sound, soundSource);

        return true;
    }

    public void UpdateSprite(GameObject iconObject, string actionName)
    {
        if (KeyBindingManager.Instance == null ||
            iconObject == null ||
            inputActions == null)
        {
            return;
        }

        InputAction inputAction = inputActions.FindAction(actionName);

        if (inputAction == null)
        {
            return;
        }

        int bindingIndex = qteUsesController ? 1 : 0;

        if (inputAction.bindings.Count <= bindingIndex)
        {
            return;
        }

        InputBinding inputBinding =
            inputAction.bindings[bindingIndex];

        string sanitisedKeyName =
            KeyBindingManager.Instance.GetSanitisedKeyName(
                inputBinding.effectivePath
            );

        if (string.IsNullOrEmpty(sanitisedKeyName))
        {
            Debug.LogWarning(
                "No key binding found for action: " + actionName
            );

            return;
        }

        KeyBinding keybinding =
            KeyBindingManager.Instance.GetKeybinding(actionName);

        if (keybinding != null)
        {
            Image image = iconObject.GetComponent<Image>();

            if (image == null)
            {
                image = iconObject.AddComponent<Image>();
            }

            image.sprite = qteUsesController
                ? keybinding.controllerSprite
                : keybinding.keySprite;

            Animator animator = iconObject.GetComponent<Animator>();

            if (animator == null)
            {
                animator = iconObject.AddComponent<Animator>();
            }

            animator.enabled = true;

            string resourcePath = qteUsesController
                ? "UI/Controller/"
                : "UI/Keyboard/";

            RuntimeAnimatorController controller =
                Resources.Load<RuntimeAnimatorController>(
                    resourcePath + sanitisedKeyName
                );

            if (controller != null)
            {
                animator.runtimeAnimatorController = controller;
            }
            else
            {
                Debug.LogError(
                    "Animator '" + sanitisedKeyName +
                    "' not found in " + resourcePath
                );
            }
        }
    }
}
