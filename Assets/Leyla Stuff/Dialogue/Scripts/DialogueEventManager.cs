using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DialogueEventManager : MonoBehaviour
{
	[Serializable]
	public class DialogueEvent
	{
		public string eventId;

		public UnityEvent onDialogueTriggered;
	}

	public List<DialogueEvent> dialogueEvents = new List<DialogueEvent>();

	public static DialogueEventManager Instance { get; private set; }

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public void TriggerDialogueEvent(string eventId)
	{
		foreach (DialogueEvent dialogueEvent in dialogueEvents)
		{
			if (dialogueEvent.eventId == eventId)
			{
				Debug.Log("Triggering Dialogue Event: " + eventId);
				dialogueEvent.onDialogueTriggered?.Invoke();
				return;
			}
		}
		Debug.LogWarning("No event found for ID: " + eventId);
	}
}
