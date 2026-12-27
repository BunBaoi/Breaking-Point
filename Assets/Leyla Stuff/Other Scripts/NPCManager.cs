using UnityEngine;
using UnityEngine.SceneManagement;

public class NPCManager : MonoBehaviour
{
	public float lookRadius = 5f;

	public float rotationSpeed = 5f;

	private Transform player;

	private void Awake()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void Start()
	{
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			player = gameObject.transform;
		}
		else
		{
			Debug.LogError("Player not found in scene.");
		}
	}

	private void OnDestroy()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (scene.name.Contains("Game") || scene.name.Contains("Level"))
		{
			GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
			if (gameObject != null)
			{
				player = gameObject.transform;
			}
			else
			{
				Debug.LogError("Player not found in scene.");
			}
		}
	}

	private void Update()
	{
		if (player == null)
		{
			return;
		}
		GameObject[] array = GameObject.FindGameObjectsWithTag("NPC");
		foreach (GameObject gameObject in array)
		{
			if (Vector3.Distance(gameObject.transform.position, player.position) <= lookRadius)
			{
				Vector3 vector = player.position - gameObject.transform.position;
				vector.y = 0f;
				if (vector != Vector3.zero)
				{
					Quaternion b = Quaternion.LookRotation(vector);
					gameObject.transform.rotation = Quaternion.Slerp(gameObject.transform.rotation, b, Time.deltaTime * rotationSpeed);
				}
			}
		}
	}
}
