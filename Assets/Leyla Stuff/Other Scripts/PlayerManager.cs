using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerManager : MonoBehaviour
{
	public static PlayerManager Instance;

	[Header("Player Settings")]
	public GameObject playerInstance;

	public GameObject playerPrefab;

	[Header("UI Settings")]
	public CanvasGroup fadeCanvasGroup;

	public GameObject fadeCanvasGroupObject;

	public float fadeDuration = 1f;

	private Vector3 teleportPosition;

	private Quaternion teleportRotation;

	private bool shouldTeleport;

	private string targetTagToFind;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			Object.DontDestroyOnLoad(base.gameObject);
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void Start()
	{
		if (playerInstance == null)
		{
			playerInstance = GameObject.FindGameObjectWithTag("Player");
		}
		if (playerInstance != null)
		{
			Object.DontDestroyOnLoad(playerInstance);
		}
		if (PlayerStats.Instance != null)
		{
			PlayerStats.Instance.ResetCampStatus();
		}
	}

	public void TeleportToScene(string sceneName, string targetTag)
	{
		Time.timeScale = 1f;
		targetTagToFind = targetTag;
		shouldTeleport = true;
		StartCoroutine(FadeAndLoadScene(sceneName));
		PlayerMovement component = playerInstance.GetComponent<PlayerMovement>();
		if (component != null)
		{
			component.SetApplyGravity(apply: false);
		}
		CharacterController component2 = playerInstance.GetComponent<CharacterController>();
		if (component2 != null)
		{
			component2.enabled = false;
			Debug.Log("CharacterController disabled.");
		}
	}

	private IEnumerator FadeAndLoadScene(string sceneName)
	{
		fadeCanvasGroupObject.SetActive(value: true);
		yield return null;
		yield return StartCoroutine(Fade(1f));
		GameManager.Instance.ShowLoadingPanel();
		yield return null;
		AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(sceneName);
		asyncOperation.allowSceneActivation = false;
		while (!asyncOperation.isDone)
		{
			if (asyncOperation.progress >= 0.9f)
			{
				yield return new WaitForSecondsRealtime(0.5f);
				asyncOperation.allowSceneActivation = true;
			}
			yield return null;
		}
		GameManager.Instance.HideLoadingPanel();
		yield return StartCoroutine(Fade(0f));
		SaveManager.Instance.SaveGame();
	}

	private IEnumerator Fade(float targetAlpha)
	{
		float startAlpha = fadeCanvasGroup.alpha;
		float timeElapsed = 0f;
		while (timeElapsed < fadeDuration)
		{
			fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, timeElapsed / fadeDuration);
			timeElapsed += Time.unscaledDeltaTime;
			yield return null;
		}
		fadeCanvasGroup.alpha = targetAlpha;
	}

	public void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Debug.Log("Scene Loaded: " + scene.name);
		if (scene.name.Contains("Level") || scene.name.Contains("Game") || scene.name.Contains("Test"))
		{
			Debug.Log("Scene is a gameplay scene, proceeding with player setup.");
			if (playerInstance == null)
			{
				Debug.Log("playerInstance is null. Searching for GameObject with tag 'Player'.");
				playerInstance = GameObject.FindGameObjectWithTag("Player");
				if (playerInstance == null && playerPrefab != null)
				{
					Debug.Log("No existing Player found in scene. Instantiating player prefab.");
					playerInstance = Object.Instantiate(playerPrefab);
					Vector3 position = playerInstance.transform.position;
					position.y = 1000f;
					playerInstance.transform.position = position;
					Object.DontDestroyOnLoad(playerInstance);
					Debug.Log("Player prefab instantiated and marked as DontDestroyOnLoad.");
				}
				else if (playerInstance != null)
				{
					Debug.Log("Found Player in scene. Marking as DontDestroyOnLoad.");
					Object.DontDestroyOnLoad(playerInstance);
				}
				else
				{
					Debug.LogWarning("No Player found and playerPrefab is null!");
				}
			}
			else
			{
				Debug.Log("playerInstance already exists, skipping instantiation.");
			}
			GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
			Debug.Log($"Found {array.Length} GameObjects with tag 'Player'.");
			GameObject[] array2 = array;
			foreach (GameObject gameObject in array2)
			{
				if (gameObject != playerInstance)
				{
					Debug.Log("Destroying duplicate player object: " + gameObject.name);
					Object.Destroy(gameObject);
				}
			}
			if (shouldTeleport && playerInstance != null)
			{
				GameObject gameObject2 = GameObject.FindGameObjectWithTag(targetTagToFind);
				CharacterController component = playerInstance.GetComponent<CharacterController>();
				if (component != null)
				{
					component.enabled = false;
					Debug.Log("CharacterController disabled.");
				}
				if (gameObject2 != null)
				{
					playerInstance.transform.position = gameObject2.transform.position;
					playerInstance.transform.rotation = gameObject2.transform.rotation;
					shouldTeleport = false;
					StartCoroutine(EnableCharacterControllerAfterDelay(component, 0.5f));
					Debug.Log($"Player teleported to {gameObject2.name} - Position: {playerInstance.transform.position}, Rotation: {playerInstance.transform.rotation}");
				}
				else
				{
					Debug.LogError("No object found with tag " + targetTagToFind);
				}
			}
		}
		else
		{
			Debug.Log("Scene is not a gameplay scene. Cleaning up persistent player if exists.");
			if (playerInstance != null)
			{
				Debug.Log("Destroying playerInstance due to scene type.");
				Object.Destroy(playerInstance);
				playerInstance = null;
			}
		}
	}

	private IEnumerator EnableCharacterControllerAfterDelay(CharacterController characterController, float delay)
	{
		yield return new WaitForSeconds(delay);
		if (characterController != null)
		{
			characterController.enabled = true;
			Debug.Log("CharacterController re-enabled.");
		}
		PlayerMovement component = playerInstance.GetComponent<PlayerMovement>();
		if (component != null)
		{
			component.SetApplyGravity(apply: true);
		}
		PlayerStats.Instance.ResetCampStatus();
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}
}
