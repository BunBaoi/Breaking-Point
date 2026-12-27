using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ObjectTracker : MonoBehaviour
{
	public static ObjectTracker Instance;

	private Dictionary<string, string> objectUniqueIDs = new Dictionary<string, string>();

	private HashSet<string> trackedObjects = new HashSet<string>();

	private HashSet<string> destroyedObjects = new HashSet<string>();

	[SerializeField]
	private LayerMask layersToTrack;

	private List<DroppedItemData> droppedItems = new List<DroppedItemData>();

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
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Debug.Log("Scene Loaded: " + scene.name);
		if (scene.name.Contains("Level") || scene.name.Contains("Game") || scene.name.Contains("Test"))
		{
			Debug.Log("Scene is a gameplay scene, registering objects.");
			RegisterObjectsInScene();
		}
	}

	private void RegisterObjectsInScene()
	{
		GameObject[] array = UnityEngine.Object.FindObjectsOfType<GameObject>();
		foreach (GameObject gameObject in array)
		{
			if (((1 << gameObject.layer) & layersToTrack.value) != 0)
			{
				Register(gameObject);
			}
		}
		LogTrackedObjects();
		LogDestroyedObjects();
	}

	private void LogTrackedObjects()
	{
		Debug.Log("Tracked Objects: ");
		foreach (string trackedObject in trackedObjects)
		{
			Debug.Log(trackedObject);
		}
	}

	private void LogDestroyedObjects()
	{
		Debug.Log("Destroyed Objects: ");
		foreach (string destroyedObject in destroyedObjects)
		{
			Debug.Log(destroyedObject);
		}
	}

	public void Register(GameObject obj)
	{
		if (!trackedObjects.Contains(obj.name))
		{
			string text = Guid.NewGuid().ToString();
			objectUniqueIDs[obj.name] = text;
			trackedObjects.Add(obj.name);
			Debug.Log("Object " + obj.name + " registered with unique ID: " + text);
		}
		else
		{
			Debug.LogWarning("Object " + obj.name + " is already registered.");
		}
	}

	public string GetUniqueID(string objectName)
	{
		if (objectUniqueIDs.TryGetValue(objectName, out var value))
		{
			return value;
		}
		Debug.LogWarning("Object " + objectName + " does not have a unique ID.");
		return null;
	}

	public Dictionary<string, string> GetTrackedObjects()
	{
		return objectUniqueIDs;
	}

	public void TrackDroppedItem(string objectName, Vector3 position)
	{
		if (destroyedObjects.Contains(objectName))
		{
			destroyedObjects.Remove(objectName);
			Debug.Log("Removed " + objectName + " from destroyed objects.");
		}
		DroppedItemData item = new DroppedItemData(objectName, position);
		droppedItems.Add(item);
		Debug.Log("Tracked " + objectName + " as a dropped item.");
	}

	public List<DroppedItemData> GetDroppedItems()
	{
		return droppedItems;
	}

	public void MarkAsDestroyed(string objectName)
	{
		if (trackedObjects.Contains(objectName))
		{
			if (!destroyedObjects.Contains(objectName))
			{
				destroyedObjects.Add(objectName);
			}
			else
			{
				Debug.LogWarning("Object " + objectName + " is already marked as destroyed.");
			}
		}
		else
		{
			Debug.LogWarning("Object " + objectName + " is not in the tracked list.");
		}
	}

	public bool IsObjectDestroyed(string objectName)
	{
		return destroyedObjects.Contains(objectName);
	}

	private void OnDestroy()
	{
		foreach (string trackedObject in trackedObjects)
		{
			if (IsObjectDestroyed(trackedObject))
			{
				Debug.Log("Object " + trackedObject + " is destroyed.");
			}
		}
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}
}
