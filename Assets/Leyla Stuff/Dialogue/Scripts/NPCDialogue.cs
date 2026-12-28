using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class NPCDialogue : MonoBehaviour
{
	[Header("Dialogue Settings")]
	[SerializeField]
	private DialogueTree npcDialogueTree;

	[SerializeField]
	private CompanionScript companionScript;

	[SerializeField]
	private string dialogueKey = "DialogueTriggered";

	[Header("Interact Text")]
	[SerializeField]
	private GameObject interactTextPrefab;

	[SerializeField]
	private float yAxis = 0.1f;

	[SerializeField]
	private float defaultYAxis = 0.9f;

	[Header("Testing Purposes")]
	[SerializeField]
	private bool playerInRange;

	[SerializeField]
	private bool isDialoguePressed;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string interactActionName = "Interact";

	[Header("Bool Conditions")]
	[SerializeField]
	private List<string> requiredBoolKeysTrue = new List<string>();

	[SerializeField]
	private List<string> requiredBoolKeysFalse = new List<string>();

	private GameObject interactTextInstance;

	private Transform player;

	private GameObject iconObject;

	private SpriteRenderer spriteRenderer;

	private InputAction interactAction;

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
	}

	private void ShowInteractText()
	{
		if (DialogueManager.Instance.GetDialogueProgress(npcDialogueTree.treeID))
		{
			Debug.Log("Dialogue with treeID " + npcDialogueTree.treeID + " has already been completed.");
		}
		else
		{
			if (isDialoguePressed || !(interactTextPrefab != null) || !(interactTextInstance == null) || !CanStartDialogue())
			{
				return;
			}
			interactTextInstance = Object.Instantiate(interactTextPrefab);
			interactTextInstance.SetActive(value: false);
			interactTextInstance.transform.SetParent(base.transform, worldPositionStays: false);
			Transform transform = base.transform.Find("NPC Mesh");
			if (transform != null)
			{
				Collider component = transform.GetComponent<Collider>();
				if (component != null)
				{
					Vector3 max = component.bounds.max;
					interactTextInstance.transform.InverseTransformPoint(max);
					Transform targetPlayer = GameObject.FindGameObjectWithTag("Player")?.transform;
					PositionAndRotateInteractText(targetPlayer);
				}
				else
				{
					interactTextInstance.transform.localPosition = new Vector3(0f, defaultYAxis, 0.3f);
				}
			}
			else
			{
				interactTextInstance.transform.localPosition = new Vector3(0f, defaultYAxis, 0.3f);
			}
			string text = "Talk";
			KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(interactActionName);
			TextMeshPro component2 = interactTextInstance.GetComponent<TextMeshPro>();
			if (!(component2 != null))
			{
				return;
			}
			component2.text = "Talk";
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
					text = "[" + text2 + "] Talk";
				}
				else
				{
					Debug.LogError("Interact action not found in InputActionAsset");
				}
			}
			component2.text = text;
		}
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

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			playerInRange = true;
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

	private void PositionAndRotateInteractText(Transform targetPlayer, bool smooth = false)
	{
		if (!(interactTextInstance == null) && !(targetPlayer == null))
		{
			Vector3 vector = targetPlayer.position - base.transform.position;
			vector.y = 0f;
			vector.Normalize();
			Vector3 vector2 = base.transform.position + vector * 0.3f;
			vector2.y += yAxis;
			if (smooth)
			{
				interactTextInstance.transform.position = Vector3.Lerp(interactTextInstance.transform.position, vector2, Time.deltaTime * 15f);
			}
			else
			{
				interactTextInstance.transform.position = vector2;
			}
			Vector3 vector3 = targetPlayer.position - interactTextInstance.transform.position;
			vector3.y = 0f;
			if (vector3 != Vector3.zero)
			{
				interactTextInstance.transform.rotation = Quaternion.LookRotation(vector3);
			}
		}
	}

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        // Never show interact text during dialogue.
        if (!CanStartDialogue())
        {
            HideInteractText();
            return;
        }

        if (playerInRange && interactTextInstance != null)
        {
            if (iconObject != null)
            {
                UpdateSprite(iconObject, interactActionName);
            }

            PositionAndRotateInteractText(player, smooth: true);

            interactTextInstance.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			playerInRange = false;
			player = null;
			Debug.Log("Player exited NPC trigger zone.");
			HideInteractText();
		}
	}

	private void Update()
	{
        if (!CanStartDialogue())
        {
            HideInteractText();
            return;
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
		Ray ray = new Ray(gameObject.transform.position, gameObject.transform.forward);
		int layerMask = ~LayerMask.GetMask("Ignore Raycast");
		if (Physics.Raycast(ray, out var hitInfo, 3f, layerMask, QueryTriggerInteraction.Ignore))
		{
			Debug.Log("Raycast hit: " + hitInfo.collider.name);
			if (hitInfo.collider != null && hitInfo.collider.gameObject.name == "NPC Mesh" && hitInfo.collider.transform.IsChildOf(base.transform) && playerInRange)
			{
				ShowInteractText();
				if (playerInRange && interactAction.triggered && !isDialoguePressed && CanStartDialogue())
				{
					StartDialogue();
					HideInteractText();
				}
			}
			else
			{
				HideInteractText();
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

	private bool CanStartDialogue()
	{
        if (DialogueManager.Instance == null ||
       npcDialogueTree == null)
        {
            return false;
        }

        // Prevent interaction while a dialogue is active
        // or the dialogue manager is on cooldown.
        if (DialogueManager.Instance.IsDialogueActive() ||
            !DialogueManager.Instance.canStartDialogue)
        {
            return false;
        }

        // Prevent interaction with completed dialogue.
        if (DialogueManager.Instance.GetDialogueProgress(
            npcDialogueTree.treeID))
        {
            return false;
        }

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

	private void StartDialogue()
	{
		if (npcDialogueTree != null)
		{
			DialogueManager.Instance.StartDialogue(npcDialogueTree);
			if (CallingCompanionMethods.Instance != null)
			{
				CallingCompanionMethods.Instance.CallTeleportToPlayer();
				CallingCompanionMethods.Instance.CallFacePlayer();
			}
		}
	}

	private void ClearPlayerPrefs()
	{
		PlayerPrefs.DeleteAll();
		PlayerPrefs.Save();
		Debug.Log("PlayerPrefs cleared!");
		isDialoguePressed = false;
	}
}
