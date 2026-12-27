using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CinematicEventManager : MonoBehaviour
{
	[Serializable]
	public class CinematicEvent
	{
		public string eventId;

		public UnityEvent onEventTriggered;
	}

	public List<CinematicEvent> cinematicEvents = new List<CinematicEvent>();

	public static CinematicEventManager Instance { get; private set; }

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

	public void TriggerCinematicEvent(string eventID)
	{
		foreach (CinematicEvent cinematicEvent in cinematicEvents)
		{
			if (cinematicEvent.eventId == eventID)
			{
				Debug.Log("Triggering Cinematic Event: " + eventID);
				cinematicEvent.onEventTriggered?.Invoke();
				return;
			}
		}
		Debug.LogWarning("No event found for ID: " + eventID);
	}
}
