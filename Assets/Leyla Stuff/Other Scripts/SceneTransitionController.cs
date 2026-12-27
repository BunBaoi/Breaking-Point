using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionController : MonoBehaviour
{
	public float transitionDuration = 1f;

	public Image transitionImage;

	private PlayerMovement playerMovement;

	private InventoryManager inventoryManager;

	private CanvasGroup canvasGroup;

	private void Start()
	{
		canvasGroup = transitionImage.GetComponent<CanvasGroup>();
		canvasGroup.alpha = 0f;
	}

	public void StartTransition(string sceneName)
	{
		GameManager.Instance.ShowLoadingPanel();
		StartCoroutine(Transition(sceneName));
		Transform parent = base.transform.parent;
		if (parent == null || parent.name != "GameManager")
		{
			Object.DontDestroyOnLoad(base.gameObject);
		}
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			playerMovement = gameObject.GetComponent<PlayerMovement>();
			inventoryManager = gameObject.GetComponent<InventoryManager>();
			if (playerMovement != null)
			{
				playerMovement.SetMovementState(state: false);
			}
			if (inventoryManager != null)
			{
				inventoryManager.enabled = false;
			}
		}
	}

	private IEnumerator Transition(string sceneName)
	{
		canvasGroup.gameObject.SetActive(value: true);
		while (canvasGroup.alpha < 1f)
		{
			Time.timeScale = 1f;
			canvasGroup.alpha += Time.deltaTime / transitionDuration;
			yield return null;
		}
		if (GameOverMenu.Instance != null)
		{
			GameOverMenu.Instance.HideGameOverPanel();
		}
		canvasGroup.alpha = 1f;
		AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
		while (!asyncLoad.isDone)
		{
			yield return null;
		}
		while (canvasGroup.alpha > 0f)
		{
			canvasGroup.alpha -= Time.deltaTime / transitionDuration;
			yield return null;
		}
		GameManager.Instance.HideLoadingPanel();
		canvasGroup.alpha = 0f;
		canvasGroup.gameObject.SetActive(value: false);
		StartCoroutine(DestroyObject());
	}

	private IEnumerator DestroyObject()
	{
		yield return new WaitForSeconds(0.1f);
		Transform parent = base.transform.parent;
		if (parent == null || parent.name != "GameManager")
		{
			Object.Destroy(base.gameObject);
		}
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			playerMovement = gameObject.GetComponent<PlayerMovement>();
			inventoryManager = gameObject.GetComponent<InventoryManager>();
			if (playerMovement != null)
			{
				playerMovement.SetMovementState(state: true);
			}
			if (inventoryManager != null)
			{
				inventoryManager.enabled = true;
			}
		}
	}
}
