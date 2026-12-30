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

    private bool failureInProgress;

    private HashSet<QTETrigger> activeChainTriggers =
        new HashSet<QTETrigger>();

    // No SaveManager dependency. Death and paused gameplay block new QTEs.
    public bool CanStartQTE =>
        isActiveAndEnabled &&
        !failureInProgress &&
        Time.timeScale > 0f &&
        PlayerStats.Instance != null &&
        PlayerStats.Instance.IsAlive;

    private enum QTEInputResult
    {
        None,
        Correct,
        Wrong,
        TimedOut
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
        bool wasActive = qteSequenceActive;
        PlayerMovement movement = playerMovement;
        CancelQTE();

        if (wasActive && movement != null &&
            PlayerStats.Instance != null && PlayerStats.Instance.IsAlive)
        {
            movement.SetMovementState(true);
        }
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
        if (!qteActive || !CanStartQTE ||
            string.IsNullOrEmpty(expectedBindingPath) ||
            pendingInput == QTEInputResult.Wrong ||
            pendingInput == QTEInputResult.TimedOut)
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

            // NEW: Opening Settings should never fail a QTE.
            if (SettingsManager.Instance != null &&
                SettingsManager.Instance.IsPauseInput(control))
            {
                continue;
            }

            // Prioritise the correct QTE button.
            if (InputControlPath.Matches(expectedBindingPath, control))
            {
                correctButtonPressed = true;
                continue;
            }

            // Ignore controls assigned to Player Movement.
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
        // Also cancel if the player dies for another reason mid-sequence.
        if (qteSequenceActive &&
            (PlayerStats.Instance == null || !PlayerStats.Instance.IsAlive))
        {
            CancelQTE();
            return;
        }

        if (!qteActive || !CanStartQTE)
        {
            return;
        }

        if (pendingInput == QTEInputResult.Wrong)
        {
            Debug.Log("Wrong button pressed: " + wrongButtonName);
            FailQTE();
        }
        else if (pendingInput == QTEInputResult.TimedOut)
        {
            FailQTE();
        }
        else if (pendingInput == QTEInputResult.Correct)
        {
            SucceedQTE();
        }
    }

    public void StartQTE(
    Transform destination,
    QTETrigger nextTrigger = null,
    QTETrigger sourceTrigger = null)
    {
        if (!CanStartQTE || qteActive)
        {
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerMovement = player.GetComponent<PlayerMovement>();
        }

        // Start a completely new QTE sequence.
        if (!qteSequenceActive)
        {
            activeChainTriggers.Clear();

            qteSoundIndex = 0;
            qteSequenceActive = true;
        }

        if (sourceTrigger != null)
        {
            activeChainTriggers.Add(sourceTrigger);
        }

        targetLocation = destination;
        nextQTETrigger = nextTrigger;

        if (nextQTETrigger != null)
        {
            activeChainTriggers.Add(nextQTETrigger);

            nextQTETrigger.DisableAutoTrigger();
        }

        if (qteRoutine != null)
        {
            StopCoroutine(qteRoutine);
        }

        ClearPrompt();

        Coroutine routine = StartCoroutine(QTERoutine());
        qteRoutine = qteActive ? routine : null;
    }

    private IEnumerator QTERoutine()
    {
        if (inputActions == null || qteActionNames == null ||
            qteActionNames.Count == 0 || qteIconPrefab == null ||
            iconSpawnPoint == null || qteTimeLimit <= 0f)
        {
            Debug.LogError("QTE input actions are not configured.");
            AbortQTE();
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

            AbortQTE();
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

            AbortQTE();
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

        // Let Update handle failure, outside the countdown coroutine.
        qteRoutine = null;
        if (qteActive && pendingInput == QTEInputResult.None)
        {
            pendingInput = QTEInputResult.TimedOut;
        }
    }

    private void SucceedQTE()
    {
        if (!qteActive)
        {
            return;
        }

        Debug.Log("QTE SUCCESS!");

        if (qteRoutine != null)
        {
            StopCoroutine(qteRoutine);
            qteRoutine = null;
        }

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
            AbortQTE();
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

            // NEW: Wait until the game is unpaused before
            // attempting to start the next QTE.
            while (qteSequenceActive && Time.timeScale <= 0f)
            {
                yield return null;
            }

            if (qteSequenceActive &&
                (nextTrigger == null || !nextTrigger.TryTriggerManually()))
            {
                AbortQTE();
            }
        }
    }

    private void FailQTE()
    {
        if (!qteActive || failureInProgress)
        {
            return;
        }

        failureInProgress = true;

        try
        {
            Debug.Log("QTE FAILED! Player dies.");

            // Finish all QTE cleanup and reset the unfinished chain
            // BEFORE PlayerDeath opens the game-over menu.
            CancelQTE();

            if (PlayerStats.Instance != null && PlayerStats.Instance.IsAlive)
            {
                PlayerStats.Instance.PlayerDeath();
            }
        }
        finally
        {
            failureInProgress = false;
        }
    }

    public void CancelQTE()
    {
        bool wasActive = qteSequenceActive || qteActive;

        // Stop countdown, movement and delayed starts of chained QTEs.
        StopAllCoroutines();
        qteRoutine = null;

        ClearPrompt();
        qteSequenceActive = false;
        currentActionName = null;
        wrongButtonName = null;
        targetLocation = null;
        nextQTETrigger = null;
        qteSoundIndex = 0;

        // Only the unfinished chain is tracked here.
        // Completed, unrelated QTE sequences are not reset.
        foreach (QTETrigger trigger in activeChainTriggers)
        {
            if (trigger != null)
            {
                trigger.ResetTrigger();
            }
        }

        activeChainTriggers.Clear();

        // Do not re-enable movement while the player is dying.
        if (playerMovement != null && wasActive)
        {
            playerMovement.SetAnimationSpeedOverride(false);
        }

        playerMovement = null;

        if (wasActive)
        {
            Debug.Log("QTE sequence cancelled and unfinished triggers reset.");
        }
    }

    // Optional compatibility for any old checkpoint calls.
    // Failure now resets the chain immediately, so there is nothing to do.
    public void ResetQTEAfterCheckpoint()
    {
    }

    private void AbortQTE()
    {
        PlayerMovement movement = playerMovement;
        CancelQTE();

        if (movement != null &&
            PlayerStats.Instance != null && PlayerStats.Instance.IsAlive)
        {
            movement.SetMovementState(true);
        }
    }

    private void ClearPrompt()
    {
        qteActive = false;
        pendingInput = QTEInputResult.None;
        expectedBindingPath = null;

        if (currentIcon != null)
        {
            currentIcon.SetActive(false);
            Destroy(currentIcon);
            currentIcon = null;
        }

        fillImage = null;
    }

    private void EndQTE()
    {
        ClearPrompt();

        if (playerMovement != null)
        {
            playerMovement.SetAnimationSpeedOverride(false);
        }

        // Keep tracking the chain until its FINAL step succeeds.
        if (nextQTETrigger != null)
        {
            return;
        }

        qteSequenceActive = false;
        activeChainTriggers.Clear();
        qteSoundIndex = 0;
        targetLocation = null;
        currentActionName = null;

        if (playerMovement != null)
        {
            playerMovement.SetMovementState(true);
        }

        playerMovement = null;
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
