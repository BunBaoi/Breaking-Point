using UnityEngine;

public class AutoNPCDialogueTrigger : MonoBehaviour
{
	[SerializeField]
	private DialogueTree dialogueTree;

	[SerializeField]
	private Transform npcTransform;

	private bool hasTriggered;

	private void OnTriggerEnter(Collider other)
	{
		if (!hasTriggered && other.CompareTag("Player"))
		{
			hasTriggered = true;
			DialogueManager dialogueManager = Object.FindObjectOfType<DialogueManager>();
			if (dialogueManager != null && dialogueTree != null)
			{
				Transform transform = ((npcTransform != null) ? npcTransform : base.transform);
				dialogueManager.StartNPCDialogue(dialogueTree, transform);
			}
			else
			{
				Debug.LogWarning("DialogueManager or DialogueTree not found.");
			}
		}
	}
}
