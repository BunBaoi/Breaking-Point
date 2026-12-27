using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class QTEManager : MonoBehaviour
{
	public static QTEManager Instance;

	[Header("Input Settings")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private List<string> qteActionNames = new List<string> { "QTEButton1", "QTEButton2", "QTEButton3", "QTEButton4" };

	[Header("UI")]
	[SerializeField]
	private GameObject qteIconPrefab;

	[SerializeField]
	private Transform iconSpawnPoint;

	[Header("Timing")]
	[SerializeField]
	private float qteTimeLimit = 5f;

	private GameObject currentIcon;

	private string currentActionName;

	private bool qteActive;

	private Coroutine qteRoutine;

	private PlayerMovement playerMovement;

	private Image fillImage;

	private Transform targetLocation;

	private QTETrigger nextQTETrigger;

	private Animator playerAnimator;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
	}

	private void OnEnable()
	{
		foreach (string qteActionName in qteActionNames)
		{
			InputAction inputAction = inputActions.FindAction(qteActionName);
			if (inputAction != null)
			{
				inputAction.Enable();
				inputAction.performed += OnAnyButtonPressed;
			}
		}
	}

	private void OnDisable()
	{
		foreach (string qteActionName in qteActionNames)
		{
			InputAction inputAction = inputActions.FindAction(qteActionName);
			if (inputAction != null)
			{
				inputAction.Disable();
				inputAction.performed -= OnAnyButtonPressed;
			}
		}
	}

	private void OnAnyButtonPressed(InputAction.CallbackContext context)
	{
		if (qteActive && context.action.name != currentActionName)
		{
			Debug.Log("Wrong button '" + context.action.name + "' pressed. QTE Failed.");
			FailQTE();
		}
	}

	public void StartQTE(Transform destination, QTETrigger nextTrigger = null)
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			playerMovement = gameObject.GetComponent<PlayerMovement>();
			GameObject gameObject2 = GameObject.FindGameObjectWithTag("PlayerModel");
			if (gameObject2 != null)
			{
				playerAnimator = gameObject2.GetComponent<Animator>();
			}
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
		qteRoutine = StartCoroutine(QTERoutine());
	}

	private IEnumerator QTERoutine()
	{
		if (playerMovement != null)
		{
			playerMovement.SetMovementState(state: false);
		}
		qteActive = true;
		currentActionName = qteActionNames[Random.Range(0, qteActionNames.Count)];
		InputAction inputAction = inputActions.FindAction(currentActionName);
		if (inputAction == null)
		{
			Debug.LogError("Input Action '" + currentActionName + "' not found!");
			yield break;
		}
		inputAction.Enable();
		inputAction.performed += OnQTEButtonPressed;
		currentIcon = Object.Instantiate(qteIconPrefab, iconSpawnPoint);
		Transform transform = currentIcon.transform.Find("Fill");
		if (transform != null)
		{
			fillImage = transform.GetComponent<Image>();
			fillImage.fillAmount = 1f;
		}
		else
		{
			Debug.LogWarning("Fill image not found in QTE icon prefab.");
		}
		UpdateSprite(currentIcon, currentActionName);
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
				fillImage.fillAmount = Mathf.Clamp01(1f - timer / qteTimeLimit);
			}
			yield return null;
		}
		FailQTE();
	}

	private void OnQTEButtonPressed(InputAction.CallbackContext context)
	{
		if (qteActive && context.action.name == currentActionName)
		{
			Debug.Log("QTE SUCCESS!");
			qteActive = false;
			if (currentIcon != null)
			{
				Object.Destroy(currentIcon);
				currentIcon = null;
			}
			InputAction inputAction = inputActions.FindAction(currentActionName);
			if (inputAction != null)
			{
				inputAction.Disable();
				inputAction.performed -= OnQTEButtonPressed;
			}
			StartCoroutine(MovePlayerToTarget());
		}
	}

	private IEnumerator MovePlayerToTarget()
	{
		if (playerMovement != null)
		{
			playerMovement.SetMovementState(state: false);
			playerMovement.SetAnimationSpeedOverride(state: true, 0.5f);
		}
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		if (player == null || targetLocation == null)
		{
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
			float t = elapsed / duration;
			player.transform.position = Vector3.Lerp(startPos, endPos, t);
			yield return null;
		}
		player.transform.position = endPos;
		EndQTE();
		if (nextQTETrigger != null)
		{
			yield return new WaitForSeconds(0.2f);
			nextQTETrigger.TriggerManually();
		}
	}

	private void FailQTE()
	{
		Debug.Log("QTE FAILED! Player dies.");
		if (GameObject.FindGameObjectWithTag("Player") != null)
		{
			PlayerStats.Instance.PlayerDeath();
		}
		EndQTE();
	}

	private void EndQTE()
	{
		if (nextQTETrigger == null && playerMovement != null)
		{
			playerMovement.SetMovementState(state: true);
			playerMovement.SetAnimationSpeedOverride(state: false);
		}
		if (playerMovement != null)
		{
			playerMovement.SetAnimationSpeedOverride(state: false);
		}
		qteActive = false;
		if (currentIcon != null)
		{
			Object.Destroy(currentIcon);
			currentIcon = null;
		}
		InputAction inputAction = inputActions.FindAction(currentActionName);
		if (inputAction != null)
		{
			inputAction.Disable();
			inputAction.performed -= OnQTEButtonPressed;
		}
	}

	public void UpdateSprite(GameObject iconObject, string actionName)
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
			Image image = iconObject.GetComponent<Image>();
			if (image == null)
			{
				image = iconObject.AddComponent<Image>();
			}
			image.sprite = (flag ? keybinding.controllerSprite : keybinding.keySprite);
			Animator animator = iconObject.GetComponent<Animator>();
			if (animator == null)
			{
				animator = iconObject.AddComponent<Animator>();
			}
			animator.enabled = true;
			string text = (flag ? "UI/Controller/" : "UI/Keyboard/");
			string sanitisedKeyName2 = KeyBindingManager.Instance.GetSanitisedKeyName(sanitisedKeyName);
			RuntimeAnimatorController runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(text + sanitisedKeyName2);
			if (runtimeAnimatorController != null)
			{
				animator.runtimeAnimatorController = runtimeAnimatorController;
				Debug.Log("Assigned animator '" + sanitisedKeyName2 + "' to " + iconObject.name);
			}
			else
			{
				Debug.LogError("Animator '" + sanitisedKeyName2 + "' not found in " + text);
			}
		}
	}
}
