using System.Collections.Generic;
using UnityEngine;

public class NPCDialogueTrigger : MonoBehaviour
{
	[Header("Dialogue Settings")]
	[SerializeField]
	private DialogueTree npcDialogueTree;

	[SerializeField]
	private string dialogueKey = "DialogueTriggered";

	private bool isDialogueTriggered;

	[Header("Bool Conditions")]
	[SerializeField]
	private List<string> requiredBoolKeysTrue = new List<string>();

	[SerializeField]
	private List<string> requiredBoolKeysFalse = new List<string>();

	private Transform player;

	private void Start()
	{
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			player = other.transform;
			if (CanStartDialogue())
			{
				StartDialogue();
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			player = other.transform;
			if (CanStartDialogue())
			{
				StartDialogue();
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			player = null;
		}
	}

	private bool CanStartDialogue()
	{
		if (!DialogueManager.Instance.canStartDialogue)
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
		if (isDialogueTriggered)
		{
			return false;
		}
		return true;
	}

	private void StartDialogue()
	{
		if (npcDialogueTree != null)
		{
			isDialogueTriggered = true;
			PlayerPrefs.SetInt(dialogueKey, 1);
			PlayerPrefs.Save();
			DialogueManager.Instance.StartDialogue(npcDialogueTree);
			if (CallingCompanionMethods.Instance != null)
			{
				CallingCompanionMethods.Instance.CallTeleportToPlayer();
				CallingCompanionMethods.Instance.CallFacePlayer();
			}
		}
	}
}
