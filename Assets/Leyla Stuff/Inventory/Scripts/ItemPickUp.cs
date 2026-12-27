using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class ItemPickUp : MonoBehaviour
{
	[Header("Pickup Settings")]
	public Item item;

	[SerializeField]
	private float raycastDistance = 5f;

	[SerializeField]
	private float pickupRadius = 1f;

	[SerializeField]
	private string playerCameraTag = "PlayerCamera";

	[SerializeField]
	private string playerTag = "Player";

	[SerializeField]
	private LayerMask itemLayer;

	[SerializeField]
	private LayerMask pickUpColliderLayer;

	[SerializeField]
	private bool canPickUp;

	[SerializeField]
	private bool isPickingUp;

	[Header("Interact Text")]
	[SerializeField]
	private GameObject interactTextPrefab;

	[SerializeField]
	private float yAxis = 0.4f;

	[SerializeField]
	private float defaultYAxis = 0.2f;

	[Header("Input Settings")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string pickupActionName = "PickUp";

	private GameObject interactTextInstance;

	private Transform player;

	private GameObject iconObject;

	private SpriteRenderer spriteRenderer;

	private InputAction pickupAction;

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
		pickupAction = inputActions.FindAction(pickupActionName);
		if (pickupAction != null)
		{
			pickupAction.Enable();
		}
		else
		{
			Debug.LogError("Input action '" + pickupActionName + "' not found in Input Action Asset!");
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag(playerTag))
		{
			canPickUp = true;
			player = other.transform;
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
		InputAction inputAction = inputActions.FindAction(pickupActionName);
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
				Debug.LogWarning("No key binding found for action: " + pickupActionName);
				return;
			}
			Debug.Log("Bound Key or Button for action '" + pickupActionName + "': " + sanitisedKeyName);
			float num2 = ((sanitisedKeyName.Contains("Mouse") || sanitisedKeyName.Contains("Click") || sanitisedKeyName.Contains("Scroll") || sanitisedKeyName.Contains("leftStick") || sanitisedKeyName.Contains("rightStick")) ? 0.2f : 0.08f);
			spriteRenderer.transform.localScale = new Vector3(num2, num2, num2);
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other.CompareTag(playerTag))
		{
			canPickUp = true;
			if (interactTextInstance != null)
			{
				UpdateSprite(iconObject.gameObject, pickupActionName);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag(playerTag))
		{
			canPickUp = false;
			player = null;
			if (interactTextInstance != null)
			{
				HideInteractText();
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
		Transform transform = base.transform.Find("Pick Up Collider");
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
		string text = "Pick Up";
		KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(pickupActionName);
		TextMeshPro component2 = interactTextInstance.GetComponent<TextMeshPro>();
		if (!(component2 != null))
		{
			return;
		}
		component2.text = "Pick Up";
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
			UpdateSprite(iconObject.gameObject, pickupActionName);
		}
		else
		{
			string text2 = "";
			InputAction inputAction = inputActions.FindAction(pickupActionName);
			if (inputAction != null)
			{
				text2 = ((!KeyBindingManager.Instance.IsUsingController()) ? inputAction.bindings[0].ToDisplayString() : inputAction.bindings[1].ToDisplayString());
				text2 = text2.Replace("Press ", "").Trim();
				text = "[" + text2 + "] Pick Up";
			}
			else
			{
				Debug.LogError("Pick Up action not found in InputActionAsset");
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

	private void Update()
	{
		if (canPickUp && interactTextInstance != null && player != null)
		{
			GameObject gameObject = GameObject.FindGameObjectWithTag(playerCameraTag);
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
		if (canPickUp && interactTextPrefab != null && player != null)
		{
			Camera camera = FindCameraWithTag(playerCameraTag);
			if (Physics.Raycast(new Ray(camera.transform.position, camera.transform.forward), layerMask: (LayerMask)((int)pickUpColliderLayer & ~(int)itemLayer), hitInfo: out var hitInfo, maxDistance: raycastDistance, queryTriggerInteraction: QueryTriggerInteraction.Ignore))
			{
				if (IsHitOnPickUpCollider(hitInfo.collider) && IsWithinCameraView(camera, hitInfo.point))
				{
					ObjectTracker.Instance.MarkAsDestroyed(base.gameObject.name);
					ShowInteractText();
					if (isPickingUp)
					{
						HideInteractText();
					}
				}
			}
			else
			{
				HideInteractText();
			}
			if (spriteRenderer != null)
			{
				UpdateSpriteScale();
			}
		}
		if (!canPickUp || !pickupAction.triggered)
		{
			return;
		}
		Camera camera2 = FindCameraWithTag(playerCameraTag);
		if (camera2 != null)
		{
			if (Physics.Raycast(new Ray(camera2.transform.position, camera2.transform.forward), layerMask: (LayerMask)((int)pickUpColliderLayer & ~(int)itemLayer), hitInfo: out var hitInfo2, maxDistance: raycastDistance))
			{
				if (IsHitOnPickUpCollider(hitInfo2.collider))
				{
					if (IsWithinCameraView(camera2, hitInfo2.point))
					{
						if (isPickingUp)
						{
							ObjectTracker.Instance.MarkAsDestroyed(base.gameObject.name);
							HideInteractText();
							Debug.Log("Already picking up an item.");
							return;
						}
						InventoryManager component = GameObject.FindGameObjectWithTag(playerTag).GetComponent<InventoryManager>();
						if (component != null)
						{
							if (component.HasItem(item))
							{
								Debug.Log("Player already has this item.");
								return;
							}
							bool flag = component.AddItem(item);
							Debug.Log("Item pickup attempt: " + (flag ? "Success" : "Failed"));
							if (flag)
							{
								HideInteractText();
								component.DisableItemPickup(item);
								Object.Destroy(base.gameObject);
							}
						}
						else
						{
							Debug.LogWarning("InventoryManager component not found on player.");
						}
						Invoke("ResetPickingUpFlag", 0.5f);
					}
					else
					{
						Debug.Log("Item is not within the camera's view.");
					}
				}
				else
				{
					Debug.Log("Hit collider does not match the 'Pick Up Collider' child.");
				}
			}
			else
			{
				Debug.Log("No item detected by the raycast.");
			}
		}
		else
		{
			Debug.LogWarning("Player Camera not found with the tag " + playerCameraTag + ".");
		}
	}

	private bool IsWithinCameraView(Camera camera, Vector3 worldPosition)
	{
		Vector3 point = camera.WorldToScreenPoint(worldPosition);
		return new Rect((float)(Screen.width / 2) - pickupRadius, (float)(Screen.height / 2) - pickupRadius, pickupRadius * 2f, pickupRadius * 2f).Contains(point);
	}

	private bool IsHitOnPickUpCollider(Collider hitCollider)
	{
		Transform transform = base.transform.Find("Pick Up Collider");
		if (transform != null)
		{
			if (transform.GetComponent<Collider>() == hitCollider && hitCollider.gameObject.layer == LayerMask.NameToLayer("Pick Up Item Collider"))
			{
				Debug.Log("Hit collider matches the 'Pick Up Collider' child and is on the correct layer.");
				return true;
			}
			Debug.Log("Hit collider does not match the 'Pick Up Collider' child or is not on the correct layer.");
		}
		else
		{
			Debug.Log("No 'Pick Up Collider' child found.");
		}
		return false;
	}

	private Camera FindCameraWithTag(string tag)
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag(tag);
		if (gameObject != null)
		{
			return gameObject.GetComponent<Camera>();
		}
		return null;
	}

	private void ResetPickingUpFlag()
	{
		isPickingUp = false;
	}
}
