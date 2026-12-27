using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class AutomaticDialogueTrigger : MonoBehaviour
{
	[Header("Automatic Dialogue Settings")]
	[SerializeField]
	private AutomaticDialogue automaticDialogue;

	[SerializeField]
	private string dialogueKey = "AutoDialogueTriggered";

	[SerializeField]
	private bool triggerOnce = true;

	[SerializeField]
	private bool triggerOnStart;

	[SerializeField]
	private bool triggerOnEnter = true;

	[Header("Manual Trigger Settings")]
	[SerializeField]
	private bool allowManualTrigger = true;

	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string interactActionName = "Interact";

	[Header("Bool Conditions")]
	[SerializeField]
	private bool checkBoolConditions;

	[SerializeField]
	private string[] requiredBoolKeysTrue;

	[SerializeField]
	private string[] requiredBoolKeysFalse;

	private bool playerInRange;

	private bool dialoguePlayed;

	private InputAction interactAction;

	private Coroutine autoDialogueCoroutine;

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
		if (allowManualTrigger)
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
		if (triggerOnStart && !dialoguePlayed && CanTriggerDialogue())
		{
			StartAutoDialogue();
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			playerInRange = true;
			if (triggerOnEnter && !dialoguePlayed && CanTriggerDialogue())
			{
				StartAutoDialogue();
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			playerInRange = false;
		}
	}

	private void Update()
	{
		if (allowManualTrigger && playerInRange && interactAction.triggered && !dialoguePlayed && CanTriggerDialogue())
		{
			StartAutoDialogue();
		}
	}

	private bool CanTriggerDialogue()
	{
		if (!checkBoolConditions)
		{
			return false;
		}
		string[] array = requiredBoolKeysTrue;
		foreach (string boolName in array)
		{
			if (!BoolManager.Instance.GetBool(boolName))
			{
				return false;
			}
		}
		array = requiredBoolKeysFalse;
		foreach (string boolName2 in array)
		{
			if (BoolManager.Instance.GetBool(boolName2))
			{
				return false;
			}
		}
		return true;
	}

	public void StartAutoDialogue()
	{
		if (automaticDialogue == null)
		{
			Debug.LogError("No AutomaticDialogue assigned!");
			return;
		}
		dialoguePlayed = true;
		_ = triggerOnce;
		DialogueManager.Instance.SetAutomaticDialogueState(isAutomatic: true);
		if (autoDialogueCoroutine != null)
		{
			StopCoroutine(autoDialogueCoroutine);
		}
		autoDialogueCoroutine = StartCoroutine(RunAutomaticDialogue());
	}

	private IEnumerator RunAutomaticDialogue()
	{
		DialogueManager.Instance.StartDialogue(automaticDialogue.DialogueTree);
		DialogueManager dialogueManager = DialogueManager.Instance;
		yield return new WaitForSeconds(0.5f);
		while (dialogueManager.IsDialogueActive())
		{
			if (automaticDialogue.WaitForFullTextBeforeProceeding)
			{
				while (dialogueManager.IsTextScrolling())
				{
					yield return null;
				}
				yield return new WaitForSeconds(automaticDialogue.AdditionalPauseAfterText);
			}
			else
			{
				yield return new WaitForSeconds(automaticDialogue.TimeBetweenDialogues);
			}
			if (dialogueManager.OptionsAreVisible() && automaticDialogue.AutoSelectFirstOption)
			{
				yield return new WaitForSeconds(automaticDialogue.TimeBeforeAutoSelectingOption);
				dialogueManager.SelectOption(0);
			}
			else if (!dialogueManager.OptionsAreVisible())
			{
				dialogueManager.ShowNextDialogue();
			}
			yield return new WaitForSeconds(0.1f);
		}
		DialogueManager.Instance.SetAutomaticDialogueState(isAutomatic: false);
	}
}
