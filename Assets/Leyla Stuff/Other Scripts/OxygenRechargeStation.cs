using System.Collections;
using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class OxygenRechargeStation : MonoBehaviour
{
	[Header("Oxygen Refill Settings")]
	[SerializeField]
	private float refillRate = 1f;

	[SerializeField]
	private bool isRefilling;

	[SerializeField]
	private bool isPlayerInTrigger;

	[Header("Interact Text Settings")]
	[SerializeField]
	private GameObject interactTextPrefab;

	[SerializeField]
	private float yAxis = 0.2f;

	[SerializeField]
	private float defaultYAxis = 0.2f;

	[Header("Required Item")]
	[SerializeField]
	private Item requiredItem;

	[SerializeField]
	private InventoryManager inventoryManager;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string interactActionName = "Interact";

	private GameObject interactTextInstance;

	private GameObject iconObject;

	private InputAction interactAction;

	private Transform player;

	private SpriteRenderer spriteRenderer;

	[Header("FMOD")]
	[SerializeField]
	private EventReference refillSoundEvent;

	[SerializeField]
	private EventInstance refillSoundInstance;

	[SerializeField]
	private bool isRefillSoundPlaying;

	private void Start()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			inventoryManager = gameObject.GetComponent<InventoryManager>();
		}
	}

	private void OnEnable()
	{
		if (inputActions != null)
		{
			interactAction = inputActions.FindAction(interactActionName);
			if (interactAction != null)
			{
				interactAction.Enable();
			}
			else
			{
				Debug.LogWarning("Action '" + interactActionName + "' not found in InputActionAsset.");
			}
		}
	}

	private void OnDisable()
	{
		if (interactAction != null)
		{
			interactAction.Disable();
		}
		refillSoundInstance.release();
	}

	private void Update()
	{
		if (isPlayerInTrigger && interactTextInstance != null && player != null)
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
		if (spriteRenderer != null)
		{
			UpdateSpriteScale();
		}
		if (!isPlayerInTrigger)
		{
			return;
		}
		if (IsHoldingRequiredItem() && IsLookingAtOxygenStation())
		{
			ShowInteractText();
			if (interactAction.IsPressed())
			{
				if (!isRefilling)
				{
					StartRefilling();
				}
			}
			else
			{
				StopRefilling();
			}
		}
		else
		{
			HideInteractText();
		}
	}

	private void StartRefilling()
	{
		if (!(PlayerStats.Instance != null) || !IsLookingAtOxygenStation())
		{
			return;
		}
		Debug.Log("Refilling oxygen...");
		isRefilling = true;
		if (!isRefillSoundPlaying && PlayerStats.Instance.Oxygen < 100f)
		{
			refillSoundInstance = RuntimeManager.CreateInstance(refillSoundEvent);
			Transform transform = null;
			foreach (Transform item in base.transform)
			{
				if (item.CompareTag("Oxygen Refill Station"))
				{
					transform = item;
					break;
				}
			}
			if (transform != null)
			{
				RuntimeManager.AttachInstanceToGameObject(refillSoundInstance, transform);
				refillSoundInstance.set3DAttributes(transform.To3DAttributes());
				refillSoundInstance.start();
				isRefillSoundPlaying = true;
			}
			else
			{
				Debug.LogWarning("No refill target found for sound.");
			}
		}
		StartCoroutine(RefillOxygen());
	}

	private void StopRefilling()
	{
		if (isRefilling)
		{
			Debug.Log("Stopped refilling oxygen");
			isRefilling = false;
			if (isRefillSoundPlaying)
			{
				refillSoundInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
				refillSoundInstance.release();
				isRefillSoundPlaying = false;
			}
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
		Transform transform = base.transform.Find("Oxygen Tank Refill Station");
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
		string text = "Refill";
		KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(interactActionName);
		TextMeshPro component2 = interactTextInstance.GetComponent<TextMeshPro>();
		if (!(component2 != null))
		{
			return;
		}
		component2.text = "Refill";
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
				text = "[" + text2 + "] Refill";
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

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Player") && IsHoldingRequiredItem())
		{
			player = other.transform;
			isPlayerInTrigger = true;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other.CompareTag("Player") && IsHoldingRequiredItem())
		{
			player = other.transform;
			isPlayerInTrigger = true;
			Debug.Log("player entered oxygen refill trigger");
			if (interactTextInstance != null)
			{
				UpdateSprite(iconObject.gameObject, interactActionName);
			}
		}
		if (interactTextInstance != null && !IsHoldingRequiredItem() && !IsLookingAtOxygenStation())
		{
			HideInteractText();
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			isPlayerInTrigger = false;
			isRefilling = false;
			player = null;
			Debug.Log("player exited oxygen refill trigger");
			if (interactTextInstance != null)
			{
				HideInteractText();
			}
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

	private bool IsLookingAtOxygenStation()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
		if (gameObject == null)
		{
			Debug.LogWarning("PlayerCamera not found! Ensure it has the correct tag.");
			return false;
		}
		Transform transform = gameObject.transform;
		Ray ray = new Ray(transform.position, transform.forward);
		int mask = LayerMask.GetMask("Oxygen Refill Station");
		if (Physics.Raycast(ray, out var hitInfo, 3f, mask, QueryTriggerInteraction.Ignore))
		{
			return hitInfo.collider.CompareTag("Oxygen Refill Station");
		}
		return false;
	}

	private bool IsHoldingRequiredItem()
	{
		if (inventoryManager == null || requiredItem == null)
		{
			return false;
		}
		Item equippedItem = inventoryManager.GetEquippedItem();
		if (equippedItem != null)
		{
			return equippedItem == requiredItem;
		}
		return false;
	}

	private IEnumerator RefillOxygen()
	{
		while (isRefilling && PlayerStats.Instance != null && PlayerStats.Instance.Oxygen < 100f)
		{
			PlayerStats.Instance.Oxygen += refillRate * Time.deltaTime;
			PlayerStats.Instance.Oxygen = Mathf.Min(PlayerStats.Instance.Oxygen, 100f);
			if (PlayerStats.Instance.Oxygen >= 100f && isRefillSoundPlaying)
			{
				refillSoundInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
				isRefillSoundPlaying = false;
			}
			yield return null;
		}
	}
}
