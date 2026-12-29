using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour
{
    public enum PlayerStatus
    {
        FreeRoam = 0,
        QTEBridge = 1,
        RClimbing = 2,
        OxygenZone = 3,
        QTE = 4
    }

    public static PlayerStats Instance;

    [Header("Oxygen Stats")]
    public float Oxygen = 100f;

    [SerializeField]
    private float OxygenDeductionRate = 2f;

    [SerializeField]
    private float SprintOxygenDrainRate = 12f;

    public float OxygenTankRefillRate;

    [SerializeField]
    private bool isInOxygenDrainZone;

    [SerializeField]
    private Item oxygenTankItem;

    [Header("Oxygen FMOD Audio")]
    [SerializeField]
    private EventReference oxygenRange100_75;

    [SerializeField]
    private EventReference oxygenRange74_50;

    [SerializeField]
    private EventReference oxygenRange49_25;

    [SerializeField]
    private EventReference oxygenRange24_15;

    [SerializeField]
    private EventReference oxygenRange14_10;

    [SerializeField]
    private EventReference oxygenRange9_0;

    private EventInstance oxygenLoopInstance;

    private int currentOxygenRange = -1;

    [Header("Energy Stats")]
    [SerializeField]
    private float previousEnergy;

    public float Energy = 100f;

    [SerializeField]
    private float EnergyDrainRate = 5f;

    [SerializeField]
    private float SprintEnergyDrainRate = 10f;

    [SerializeField]
    private bool isInEnergyDrainZone;

    [SerializeField]
    private bool energyChanged;

    [Header("UI Elements")]
    [SerializeField]
    private CanvasGroup transitionCanvasGroup;

    [SerializeField]
    private CanvasGroup canvasGroup;

    [SerializeField]
    private CanvasGroup oxygenUIParent;

    [SerializeField]
    private CanvasGroup energyUIParent;

    [SerializeField]
    private CanvasGroup connectorImage;

    [SerializeField]
    private float fadeDuration = 1f;

    [SerializeField]
    private Image oxygenRadialFill;

    [SerializeField]
    private Image energyRadialFill;

    [SerializeField]
    private TMP_Text oxygenText;

    private Coroutine oxygenFadeCoroutine;

    private Coroutine energyFadeCoroutine;

    private Coroutine connectorFadeCoroutine;

    [Header("Player Status")]
    public bool IsAlive = true;
    public bool IsInCamp => isInCamp;

    [SerializeField]
    private bool isInCamp;

    private readonly HashSet<Collider> activeCampTriggers = new HashSet<Collider>();

    public bool QTEState;

    public PlayerStatus stateOfPlayer;

    private PlayerMovement playerMovement;

    [SerializeField]
    private CameraController cameraController;

    private InventoryManager inventoryManager;

    [SerializeField]
    private Canvas inventoryCanvas;

    [SerializeField]
    private GameObject[] playerHands;

    public QTEvent qTEvent;

    public Vector3 targetPosition;

    [Header("Timer")]
    [SerializeField]
    private const float TickMax = 1f;

    private int Tick;

    private float TickTimer;

    private CharacterController controller;

    private bool HasOxygenTank =>
        inventoryManager != null &&
        oxygenTankItem != null &&
        inventoryManager.HasItem(oxygenTankItem);

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void Start()
    {
        previousEnergy = Energy;
        controller = GetComponent<CharacterController>();
        playerMovement = GetComponent<PlayerMovement>();
        // Use this player's own inventory, not an arbitrary inventory in the scene.
        inventoryManager = GetComponent<InventoryManager>();
        if (inventoryManager == null)
        {
            inventoryManager = GetComponentInChildren<InventoryManager>(true);
        }

        if (inventoryManager == null || oxygenTankItem == null)
        {
            Debug.LogError("[Oxygen] The player inventory or Oxygen Tank Item is not assigned.");
        }
        controller.slopeLimit = 45f;
        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.gameObject.SetActive(value: false);
        }
    }

    private void Update()
    {
        if (Energy != previousEnergy)
        {
            energyChanged = true;
        }
        else
        {
            energyChanged = false;
        }
        previousEnergy = Energy;
        HandleEnergyDrain();
        HandleOxygenDrain();
        UpdateUIElements();
        HandleUITransitions();
    }

    private void FixedUpdate()
    {
        UpdateCampStatus();
    }

    private void UpdateCampStatus()
    {
        activeCampTriggers.RemoveWhere((Collider c) => c == null || !c.enabled || !c.gameObject.activeInHierarchy || !c.CompareTag("Camp"));
        bool num = isInCamp;
        isInCamp = activeCampTriggers.Count > 0;
        if (num != isInCamp)
        {
            Debug.Log(isInCamp ? "Player is inside Camp - Safe Zone" : "Player is outside Camp - Danger Zone");
        }
    }

    public void ResetCampStatus()
    {
        activeCampTriggers.Clear();
        isInCamp = false;

        // Trigger exit is not guaranteed when teleporting or unloading a scene.
        isInOxygenDrainZone = false;
        isInEnergyDrainZone = false;
        if (stateOfPlayer == PlayerStatus.OxygenZone)
        {
            stateOfPlayer = PlayerStatus.FreeRoam;
        }
        StopOxygenSound();

        Debug.Log("Camp and drain zone status reset after teleport.");
    }

    public void SetInventoryAndHandsActive(bool isActive)
    {
        if (inventoryManager != null)
        {
            inventoryManager.enabled = isActive;

            Debug.Log("[Restore] Inventory Manager Enabled: " +
                      inventoryManager.enabled);
        }

        if (inventoryCanvas != null)
        {
            inventoryCanvas.gameObject.SetActive(isActive);

            Debug.Log("[Restore] Inventory Canvas Active: " +
                      inventoryCanvas.gameObject.activeInHierarchy);
        }

        if (playerHands != null)
        {
            foreach (GameObject hand in playerHands)
            {
                if (hand != null)
                {
                    hand.SetActive(isActive);

                    Debug.Log("[Restore] " + hand.name +
                              " Active: " + hand.activeInHierarchy);
                }
                else
                {
                    Debug.LogWarning("[Restore] Missing hand reference!");
                }
            }
        }
    }

    public void FadeIn()
    {
        StartCoroutine(FadeCanvas(0f, 1f));
    }

    public void FadeOut()
    {
        StartCoroutine(FadeCanvas(1f, 0f));
    }

    public bool OxygenTankEquipped()
    {
        if (inventoryManager == null || oxygenTankItem == null)
        {
            return false;
        }

        Item equippedItem = inventoryManager.GetEquippedItem();
        if (equippedItem != null && equippedItem == oxygenTankItem)
        {
            return true;
        }
        return false;
    }

    private void HandleUITransitions()
    {
        if (OxygenTankEquipped())
        {
            StartFadeUI(oxygenUIParent, fadeIn: true, 0.5f, ref oxygenFadeCoroutine);
        }
        else
        {
            StartFadeUI(oxygenUIParent, fadeIn: false, 0.5f, ref oxygenFadeCoroutine);
        }
        if (energyChanged)
        {
            StartFadeUI(energyUIParent, fadeIn: true, 0.5f, ref energyFadeCoroutine);
        }
        else
        {
            StartFadeUI(energyUIParent, fadeIn: false, 0.5f, ref energyFadeCoroutine);
        }
        if (oxygenUIParent.alpha > 0f && energyUIParent.alpha > 0f)
        {
            StartFadeUI(connectorImage, fadeIn: true, 0.5f, ref connectorFadeCoroutine);
        }
        else
        {
            StartFadeUI(connectorImage, fadeIn: false, 0.5f, ref connectorFadeCoroutine);
        }
    }

    private void StartFadeUI(CanvasGroup parent, bool fadeIn, float duration, ref Coroutine coroutineReference)
    {
        if (coroutineReference == null)
        {
            coroutineReference = StartCoroutine(FadeUI(parent, fadeIn, duration));
        }
    }

    private IEnumerator FadeUI(CanvasGroup parent, bool fadeIn, float duration)
    {
        float targetAlpha = (fadeIn ? 1f : 0f);
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            parent.alpha = Mathf.Lerp(parent.alpha, targetAlpha, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        parent.alpha = targetAlpha;
        if (parent == oxygenUIParent)
        {
            oxygenFadeCoroutine = null;
        }
        if (parent == energyUIParent)
        {
            energyFadeCoroutine = null;
        }
        if (parent == connectorImage)
        {
            connectorFadeCoroutine = null;
        }
    }

    private IEnumerator FadeCanvas(float fromAlpha, float toAlpha)
    {
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, elapsedTime / fadeDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        canvasGroup.alpha = toAlpha;
    }

    private void HandleEnergyDrain()
    {
        if (isInEnergyDrainZone)
        {
            float num = (playerMovement.IsSprint ? SprintEnergyDrainRate : EnergyDrainRate);
            Energy -= num * Time.deltaTime;
            Energy = Mathf.Max(Energy, 0f);
            if (Energy <= 0f)
            {
                PlayerDeath();
            }
        }
    }

    private void HandleOxygenDrain()
    {
        // Do not evaluate oxygen death while the player is dead, loading a
        // checkpoint, or being teleported with the CharacterController disabled.
        if (!IsAlive ||
            (controller != null && !controller.enabled) ||
            (SaveManager.Instance != null && SaveManager.Instance.IsLoadingGame))
        {
            StopOxygenSound();
            return;
        }

        if (isInOxygenDrainZone)
        {
            // A missing reference is a setup error, not a missing inventory item.
            if (inventoryManager == null || oxygenTankItem == null)
            {
                StopOxygenSound();
                return;
            }

            if (!HasOxygenTank)
            {
                if (!isInCamp)
                {
                    Debug.LogWarning("[Oxygen] No tank detected. Oxygen: " + Oxygen +
                        ", expected item: " + oxygenTankItem.itemName +
                        ", inventory: " + inventoryManager.gameObject.name +
                        ", items: " + string.Join(", ", inventoryManager.GetInventoryIDs()));
                }
                PlayerDeath();
                StopOxygenSound();
                return;
            }
            float num = (playerMovement.IsSprint ? SprintOxygenDrainRate : OxygenDeductionRate);
            Oxygen -= num * Time.deltaTime;
            Oxygen = Mathf.Max(Oxygen, 0f);
            if (Oxygen <= 0f && HasOxygenTank)
            {
                PlayerDeath();
            }
            HandleOxygenSound();
            if (Oxygen < 100f && HasOxygenTank)
            {
                Oxygen += OxygenTankRefillRate * Time.deltaTime;
                Oxygen = Mathf.Min(Oxygen, 100f);
            }
        }
        else
        {
            StopOxygenSound();
        }
    }

    private void HandleOxygenSound()
    {
        int num = -1;
        num = ((Oxygen >= 75f) ? 5 : ((Oxygen >= 50f) ? 4 : ((Oxygen >= 25f) ? 3 : ((Oxygen >= 15f) ? 2 : ((Oxygen >= 10f) ? 1 : 0)))));
        if (num != currentOxygenRange)
        {
            currentOxygenRange = num;
            if (oxygenLoopInstance.isValid())
            {
                oxygenLoopInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                oxygenLoopInstance.release();
            }
            EventReference eventReference = default;
            switch (currentOxygenRange)
            {
                case 5:
                    eventReference = oxygenRange100_75;
                    break;
                case 4:
                    eventReference = oxygenRange74_50;
                    break;
                case 3:
                    eventReference = oxygenRange49_25;
                    break;
                case 2:
                    eventReference = oxygenRange24_15;
                    break;
                case 1:
                    eventReference = oxygenRange14_10;
                    break;
                case 0:
                    eventReference = oxygenRange9_0;
                    break;
            }
            if (!eventReference.IsNull)
            {
                oxygenLoopInstance = RuntimeManager.CreateInstance(eventReference);
                oxygenLoopInstance.set3DAttributes(base.gameObject.To3DAttributes());
                oxygenLoopInstance.start();
            }
        }
        else if (oxygenLoopInstance.isValid())
        {
            oxygenLoopInstance.getPlaybackState(out var state);
            if (state == PLAYBACK_STATE.STOPPED)
            {
                oxygenLoopInstance.start();
            }
        }
    }

    private void StopOxygenSound()
    {
        if (oxygenLoopInstance.isValid())
        {
            oxygenLoopInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            oxygenLoopInstance.release();
            currentOxygenRange = -1;
        }
    }

    public void ReplenishEnergy(float amount)
    {
        energyChanged = true;
        Energy = Mathf.Clamp(amount, 0f, 100f);
    }

    private void UpdateUIElements()
    {
        if (oxygenRadialFill != null)
        {
            if (HasOxygenTank)
            {
                oxygenRadialFill.fillAmount = Oxygen / 100f;
            }
            else
            {
                oxygenRadialFill.fillAmount = 0f;
            }
        }
        if (energyRadialFill != null)
        {
            energyRadialFill.fillAmount = Energy / 100f;
        }
        if (oxygenText != null)
        {
            if (HasOxygenTank)
            {
                oxygenText.text = Mathf.RoundToInt(Oxygen).ToString();
            }
            else
            {
                oxygenText.text = "No Tank";
            }
        }
    }

    public void STP()
    {
        switch (stateOfPlayer)
        {
            case PlayerStatus.FreeRoam:
                Debug.Log("Status: FreeRoam");
                break;
            case PlayerStatus.QTEBridge:
                Debug.Log("Status: QTE Bridge");
                break;
            case PlayerStatus.RClimbing:
                Debug.Log("Status: RClimbing");
                break;
            case PlayerStatus.OxygenZone:
                Debug.Log("Status: OxygenZone");
                break;
            case PlayerStatus.QTE:
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Entered Trigger: " + other.gameObject.name);
        if (other.CompareTag("OxygenDrain"))
        {
            stateOfPlayer = PlayerStatus.OxygenZone;
            isInOxygenDrainZone = true;
            Debug.Log("Atmosphere Danger");
        }
        if (other.CompareTag("Level2QTE.1"))
        {
            stateOfPlayer = PlayerStatus.QTE;
        }
        if (other.CompareTag("EnergyDrain"))
        {
            isInEnergyDrainZone = true;
            Debug.Log("Energy Drain Zone Entered");
        }
        if (other.CompareTag("Camp"))
        {
            activeCampTriggers.Add(other);
            UpdateCampStatus();
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("OxygenDrain"))
        {
            stateOfPlayer = PlayerStatus.OxygenZone;
            isInOxygenDrainZone = true;
            Debug.Log("Atmosphere Danger");
        }
        if (other.CompareTag("Level2QTE.1"))
        {
            stateOfPlayer = PlayerStatus.QTE;
        }
        if (other.CompareTag("EnergyDrain"))
        {
            isInEnergyDrainZone = true;
            Debug.Log("Energy Drain Zone Entered");
        }
        if (other.CompareTag("Camp"))
        {
            activeCampTriggers.Add(other);
            UpdateCampStatus();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Debug.Log("Exited Trigger: " + other.gameObject.name);
        if (other.CompareTag("OxygenDrain"))
        {
            isInOxygenDrainZone = false;
            stateOfPlayer = PlayerStatus.FreeRoam;
        }
        if (other.CompareTag("Level2QTE.1"))
        {
            stateOfPlayer = PlayerStatus.FreeRoam;
        }
        if (other.CompareTag("EnergyDrain"))
        {
            isInEnergyDrainZone = false;
            Debug.Log("Exited Energy Drain Zone");
        }
        if (other.CompareTag("Camp"))
        {
            activeCampTriggers.Remove(other);
            UpdateCampStatus();
        }
    }

    public void PlayerDeath()
    {
        if (!IsAlive || isInCamp)
        {
            return;
        }
        IsAlive = false;
        Debug.Log("player died");
        if (inventoryManager != null)
        {
            inventoryManager.enabled = false;
            inventoryCanvas.gameObject.SetActive(value: false);
        }
        if (cameraController != null)
        {
            cameraController.SetLookState(state: false);
        }
        if (playerMovement != null)
        {
            playerMovement.SetMovementState(state: false);
        }
        if (inventoryManager != null)
        {
            inventoryManager.enabled = false;
            inventoryCanvas.gameObject.SetActive(value: false);
        }
        if (playerHands != null)
        {
            GameObject[] array = playerHands;
            for (int i = 0; i < array.Length; i++)
            {
                array[i].SetActive(value: false);
            }
        }
        if (controller != null)
        {
            controller.enabled = false;
        }
        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.gameObject.SetActive(value: true);
        }
        StartCoroutine(PlayerDeathSequence());
    }

    private IEnumerator PlayerDeathSequence()
    {
        float targetRotation = 90f;
        float rotationSpeed = 30f;
        Vector3 currentRotation = base.transform.rotation.eulerAngles;
        while (Mathf.Abs(Mathf.DeltaAngle(currentRotation.x, targetRotation)) > 0.1f)
        {
            float maxDelta = rotationSpeed * Time.unscaledDeltaTime;
            currentRotation.x = Mathf.MoveTowardsAngle(currentRotation.x, targetRotation, maxDelta);
            base.transform.rotation = Quaternion.Euler(currentRotation);
            yield return null;
        }
        currentRotation.x = targetRotation;
        base.transform.rotation = Quaternion.Euler(currentRotation);
        if (transitionCanvasGroup != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(transitionCanvasGroup, 0f, 1f, 1f));
        }
        Time.timeScale = 1f;
        GameOverMenu.Instance.ShowGameOver();
        yield return new WaitForSecondsRealtime(0.5f);
        if (transitionCanvasGroup != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(transitionCanvasGroup, 1f, 0f, 1f));
        }
        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.gameObject.SetActive(value: false);
        }
        if (controller != null)
        {
            controller.enabled = true;
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup canvasGroup, float startAlpha, float endAlpha, float duration)
    {
        canvasGroup.alpha = startAlpha;
        float timeElapsed = 0f;
        while (timeElapsed < duration)
        {
            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, timeElapsed / duration);
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        canvasGroup.alpha = endAlpha;
    }

    public void DrainEnergy(float amount)
    {
        energyChanged = true;
        Energy -= amount;
        Energy = Mathf.Max(Energy, 0f);
        if (Energy <= 0f)
        {
            PlayerDeath();
        }
    }

    public float GetEnergyPercentage()
    {
        return Energy;
    }

    public bool HasEnoughEnergy(float threshold)
    {
        return Energy >= threshold;
    }
}
