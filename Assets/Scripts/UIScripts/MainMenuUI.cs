using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
	[SerializeField]
	private GameObject introPanel;

	[SerializeField]
	private GameObject mainMenuPanel;

	[SerializeField]
	private CanvasGroup introCanvasGroup;

	[SerializeField]
	private CanvasGroup mainMenuCanvasGroup;

	[SerializeField]
	private GameObject creditsPanel;

	[SerializeField]
	private CanvasGroup creditsCanvasGroup;

	private bool isTransitioning;

	[SerializeField]
	private float fadeDuration = 1f;

	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string anyKeyPressActionName = "AnyKeyPress";

	[SerializeField]
	private string anyKeyPressOtherButtonsActionName = "AnyKeyPressOtherButtons";

	private InputAction anyKeyPressAction;

	private InputAction anyKeyPressOtherButtonsAction;

	[SerializeField]
	private float textFadeDuration = 1f;

	[SerializeField]
	private float waitDuration = 0.5f;

	[SerializeField]
	private TMP_Text pressAnyKeyText;

	[SerializeField]
	private Button newGameButton;

	[SerializeField]
	private Button loadGameButton;

	[SerializeField]
	private bool triggeredAnyKeyPress;

	[SerializeField]
	private SceneTransitionController transitionController;

	[SerializeField]
	private string newGameSceneName = "Level1";

	private bool newGameClicked;

	private bool loadGameClicked;

	private void Awake()
	{
		anyKeyPressAction = inputActions.FindAction(anyKeyPressActionName);
		anyKeyPressOtherButtonsAction = inputActions.FindAction(anyKeyPressOtherButtonsActionName);
		if (anyKeyPressAction != null)
		{
			anyKeyPressAction.Enable();
			anyKeyPressAction.performed += OnAnyKeyPress;
		}
		else
		{
			Debug.LogError("Input action '" + anyKeyPressActionName + "' not found in InputActionAsset!");
		}
		if (anyKeyPressOtherButtonsAction != null)
		{
			anyKeyPressOtherButtonsAction.Enable();
			anyKeyPressOtherButtonsAction.performed += OnAnyKeyPress;
		}
		else
		{
			Debug.LogError("Input action '" + anyKeyPressOtherButtonsActionName + "' not found in InputActionAsset!");
		}
	}

	private void Start()
	{
		StartCoroutine(FadeTextInOut());
		introCanvasGroup.alpha = 1f;
		mainMenuCanvasGroup.alpha = 0f;
		introPanel.SetActive(value: true);
		mainMenuPanel.SetActive(value: false);
		newGameButton.onClick.AddListener(SaveManager.Instance.StartNewGame);
		newGameButton.onClick.AddListener(NewGame);
		loadGameButton.onClick.AddListener(LoadGame);
	}

	public void SetBoolVariable(string boolName)
	{
		if (BoolManager.Instance != null)
		{
			BoolManager.Instance.SetBool(boolName, value: true);
		}
		else
		{
			Debug.LogError("BoolManager.Instance is null.");
		}
	}

	public void ClearAllBools()
	{
		if (BoolManager.Instance != null)
		{
			BoolManager.Instance.ClearAllBools();
		}
	}

	private void Update()
	{
		if (introPanel.activeSelf || mainMenuPanel.activeSelf)
		{
			Time.timeScale = 1f;
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
		}
	}

	private IEnumerator FadeTextInOut()
	{
		while (true)
		{
			yield return StartCoroutine(FadeTextAlpha(0f, 1f, textFadeDuration));
			yield return new WaitForSecondsRealtime(waitDuration);
			yield return StartCoroutine(FadeTextAlpha(1f, 0f, textFadeDuration));
			yield return new WaitForSecondsRealtime(waitDuration);
		}
	}

	private IEnumerator FadeTextAlpha(float startAlpha, float endAlpha, float duration)
	{
		float timeElapsed = 0f;
		Color currentColor = pressAnyKeyText.color;
		float initialAlpha = currentColor.a;
		while (timeElapsed < duration)
		{
			float a = Mathf.Lerp(initialAlpha, endAlpha, timeElapsed / duration);
			pressAnyKeyText.color = new Color(currentColor.r, currentColor.g, currentColor.b, a);
			timeElapsed += Time.deltaTime;
			yield return null;
		}
		pressAnyKeyText.color = new Color(currentColor.r, currentColor.g, currentColor.b, endAlpha);
	}

	private void OnDisable()
	{
		if (anyKeyPressAction != null)
		{
			anyKeyPressAction.performed -= OnAnyKeyPress;
			anyKeyPressAction.Disable();
		}
		if (anyKeyPressOtherButtonsAction != null)
		{
			anyKeyPressOtherButtonsAction.performed -= OnAnyKeyPress;
			anyKeyPressOtherButtonsAction.Disable();
		}
	}

	public void OnAnyKeyPress(InputAction.CallbackContext context)
	{
		if (context.performed && !triggeredAnyKeyPress)
		{
			triggeredAnyKeyPress = true;
			mainMenuPanel.SetActive(value: true);
			StartCoroutine(FadeOutIntroAndFadeInMainMenu());
		}
	}

	private IEnumerator FadeOutIntroAndFadeInMainMenu()
	{
		float timeElapsed = 0f;
		while (timeElapsed < fadeDuration)
		{
			introCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timeElapsed / fadeDuration);
			mainMenuCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timeElapsed / fadeDuration);
			timeElapsed += Time.unscaledDeltaTime;
			yield return null;
		}
		introCanvasGroup.alpha = 0f;
		mainMenuCanvasGroup.alpha = 1f;
		introPanel.SetActive(value: false);
	}

	public void NewGame()
	{
		if (!newGameClicked)
		{
			newGameClicked = true;
			newGameButton.interactable = false;
			transitionController.StartTransition(newGameSceneName);
		}
	}

	public void LoadGame()
	{
		if (!loadGameClicked)
		{
			loadGameClicked = true;
			loadGameButton.interactable = false;
			SaveManager.Instance.LoadGame();
		}
	}

	public void OpenCredits()
	{
		if (!isTransitioning)
		{
			StartCoroutine(FadeCanvasGroups(mainMenuCanvasGroup, creditsCanvasGroup, mainMenuPanel, creditsPanel));
		}
	}

	public void BackToMainMenu()
	{
		if (!isTransitioning)
		{
			StartCoroutine(FadeCanvasGroups(creditsCanvasGroup, mainMenuCanvasGroup, creditsPanel, mainMenuPanel));
		}
	}

	private IEnumerator FadeCanvasGroups(CanvasGroup fromCanvas, CanvasGroup toCanvas, GameObject fromPanel, GameObject toPanel)
	{
		float timeElapsed = 0f;
		toPanel.SetActive(value: true);
		while (timeElapsed < fadeDuration)
		{
			fromCanvas.alpha = Mathf.Lerp(1f, 0f, timeElapsed / fadeDuration);
			toCanvas.alpha = Mathf.Lerp(0f, 1f, timeElapsed / fadeDuration);
			timeElapsed += Time.unscaledDeltaTime;
			yield return null;
		}
		fromCanvas.alpha = 0f;
		toCanvas.alpha = 1f;
		fromPanel.SetActive(value: false);
	}

	public void OpenSettings()
	{
		SettingsManager.Instance.ToggleMenu();
	}
}
