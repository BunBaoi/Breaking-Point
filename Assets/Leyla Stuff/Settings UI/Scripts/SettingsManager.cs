using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
	[Header("Settings UI")]
	public GameObject settingsCanvas;

	public bool isPlayerFound;

	public bool isCinematicActive;

	[Header("Game Over Menu")]
	public GameObject gameOverCanvas;

	[Header("Panels & Buttons")]
	public Button[] panelButtons;

	public GameObject[] panels;

	[SerializeField]
	private Color originalColor = Color.white;

	[SerializeField]
	private Color hoverColor = Color.yellow;

	[SerializeField]
	private Color pressedColor = Color.red;

	[SerializeField]
	private float hoverScaleMultiplier = 1.2f;

	[Header("Resume Game Settings")]
	[SerializeField]
	private Button resumeButton;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string toggleMenuAction = "Pause";

	[Header("Scroll Text Speed")]
	[SerializeField]
	private Slider scrollSpeedSlider;

	[SerializeField]
	private TMP_InputField scrollSpeedInput;

	[SerializeField]
	private float scrollSpeed = 0.03f;

	[Header("Brightness Settings")]
	[SerializeField]
	private Slider brightnessSlider;

	[SerializeField]
	private Volume volume;

	[Header("Mouse Sensitivity Settings")]
	[SerializeField]
	private Slider sensitivitySlider;

	[SerializeField]
	private TMP_InputField sensitivityInputField;

	public static float mouseSensitivity = 100f;

	[Header("Mouse Scroll Settings")]
	[SerializeField]
	private Slider scrollSensitivitySlider;

	private List<ScrollRect> scrollRects;

	[SerializeField]
	private TMP_InputField mouseScrollSensitivityInput;

	[SerializeField]
	private float defaultScrollSensitivity = 2f;

	private float scrollSensitivity;

	[Header("Audio Settings")]
	[SerializeField]
	private Slider masterSlider;

	[SerializeField]
	private Slider dialogueSlider;

	[SerializeField]
	private Slider sfxSlider;

	[SerializeField]
	private Slider masterMusicSlider;

	[SerializeField]
	private Slider menuMusicSlider;

	private Bus masterBus;

	private Bus dialogueBus;

	private Bus sfxBus;

	private Bus masterMusicBus;

	private Bus menuMusicBus;

	[Header("Tips Setting")]
	[SerializeField]
	private Toggle showTipsToggle;

	public static bool showTipsEnabled = true;

	[Header("Reset to Default Settings")]
	[SerializeField]
	private Button resetButton;

	[SerializeField]
	private TMP_Text resetMessageText;

	private Coroutine resetMessageCoroutine;

	[Header("Inventory Setups")]
	[SerializeField]
	private string playerTag = "Player";

	[SerializeField]
	private InventoryManager inventoryManager;

	[SerializeField]
	private Canvas inventoryCanvas;

	private ColorAdjustments colorAdjustments;

	public static SettingsManager Instance;

	private InputAction pauseAction;

	public bool isMenuOpen;

	private int activePanelIndex = -1;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			Object.DontDestroyOnLoad(base.gameObject);
			if (inputActions == null)
			{
				inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
				if (inputActions == null)
				{
					Debug.LogError("PlayerInputs asset not found in Resources/Keybinds folder!");
				}
			}
			pauseAction = inputActions.FindAction(toggleMenuAction);
			if (pauseAction != null)
			{
				pauseAction.performed += ToggleMenu;
				pauseAction.Enable();
			}
			else
			{
				Debug.LogError("Input action '" + toggleMenuAction + "' not found in Input Action Asset!");
			}
			GameObject[] array = panels;
			foreach (GameObject gameObject in array)
			{
				if (gameObject != null)
				{
					gameObject.SetActive(value: false);
				}
			}
			settingsCanvas.SetActive(isMenuOpen);
			Button[] array2 = panelButtons;
			foreach (Button button in array2)
			{
				if (button != null)
				{
					ButtonHoverEffect buttonHoverEffect = button.gameObject.GetComponent<ButtonHoverEffect>();
					if (buttonHoverEffect == null)
					{
						buttonHoverEffect = button.gameObject.AddComponent<ButtonHoverEffect>();
					}
					button.GetComponent<ButtonHoverEffect>();
					if (buttonHoverEffect != null)
					{
						buttonHoverEffect.originalColor = originalColor;
						buttonHoverEffect.hoverColor = hoverColor;
						buttonHoverEffect.pressedColor = pressedColor;
						buttonHoverEffect.hoverScaleMultiplier = hoverScaleMultiplier;
					}
				}
			}
			if (panelButtons.Length == panels.Length)
			{
				for (int j = 0; j < panelButtons.Length; j++)
				{
					int index = j;
					panelButtons[j].onClick.AddListener(() =>
					{
						OpenPanel(index);
					});
				}
			}
			else
			{
				Debug.LogError("Mismatch between panel buttons and panels count!");
			}
			if (resetButton != null)
			{
				resetButton.onClick.AddListener(ResetToDefaultSettings);
			}
			else
			{
				Debug.LogError("Reset Button is not assigned in the Inspector!");
			}
			if (scrollSpeedSlider != null)
			{
				scrollSpeed = PlayerPrefs.GetFloat("ScrollSpeed", 0.03f);
				scrollSpeedSlider.minValue = 0.01f;
				scrollSpeedSlider.maxValue = 0.5f;
				scrollSpeedSlider.value = scrollSpeed;
				UpdateScrollSpeedText(scrollSpeed);
				scrollSpeedSlider.onValueChanged.AddListener(UpdateScrollSpeed);
			}
			if (scrollSpeedInput != null)
			{
				scrollSpeedInput.onEndEdit.AddListener(UpdateScrollSpeedFromInput);
			}
			GameObject gameObject2 = GameObject.FindWithTag("MainCamera");
			if (gameObject2 != null)
			{
				volume = gameObject2.GetComponent<Volume>();
				if (volume != null)
				{
					if (volume.profile.TryGet<ColorAdjustments>(out var component))
					{
						float value = PlayerPrefs.GetFloat("Brightness", 0.5f);
						brightnessSlider.value = value;
						UpdateBrightness(value);
					}
					else
					{
						Debug.LogError("Color Adjustments effect not found in the Volume profile.");
					}
					if (volume.profile.TryGet<ColorAdjustments>(out component))
					{
						float value2 = PlayerPrefs.GetFloat("Brightness", 0.5f);
						brightnessSlider.value = value2;
						UpdateBrightness(value2);
					}
					else
					{
						Debug.LogError("Color Adjustments effect not found in the Volume profile.");
					}
				}
			}
			if (brightnessSlider != null)
			{
				brightnessSlider.onValueChanged.AddListener(UpdateBrightness);
			}
			mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 100f);
			if (sensitivitySlider != null)
			{
				sensitivitySlider.minValue = 0.01f;
				sensitivitySlider.maxValue = 20f;
				sensitivitySlider.value = mouseSensitivity / 100f;
				sensitivitySlider.onValueChanged.AddListener(UpdateSensitivityFromSlider);
			}
			if (sensitivityInputField != null)
			{
				sensitivityInputField.text = (mouseSensitivity / 100f).ToString("0.00");
				sensitivityInputField.onEndEdit.AddListener(UpdateSensitivityFromInput);
			}
			FindAllScrollRects();
			scrollSensitivity = PlayerPrefs.GetFloat("ScrollSensitivity", defaultScrollSensitivity);
			scrollSensitivitySlider.minValue = 0.1f;
			scrollSensitivitySlider.maxValue = 40f;
			scrollSensitivitySlider.value = scrollSensitivity;
			mouseScrollSensitivityInput.text = scrollSensitivity.ToString("0.0");
			UpdateScrollSensitivity(scrollSensitivity);
			scrollSensitivitySlider.onValueChanged.AddListener(UpdateScrollSensitivityFromSlider);
			mouseScrollSensitivityInput.onEndEdit.AddListener(UpdateScrollSensitivityFromInputField);
			if (resumeButton != null)
			{
				resumeButton.onClick.AddListener(ResumeGame);
			}
			else
			{
				Debug.LogError("Reset Button is not assigned in the Inspector!");
			}
			masterBus = RuntimeManager.GetBus("bus:/");
			dialogueBus = RuntimeManager.GetBus("bus:/dialogue");
			sfxBus = RuntimeManager.GetBus("bus:/sfx");
			masterMusicBus = RuntimeManager.GetBus("bus:/masterMusic");
			menuMusicBus = RuntimeManager.GetBus("bus:/masterMusic/menuMusic");
			Debug.Log($"Master Bus Initialised: {masterBus.isValid()}");
			Debug.Log($"Dialogue Bus Initialised: {dialogueBus.isValid()}");
			Debug.Log($"SFX Bus Initialised: {sfxBus.isValid()}");
			Debug.Log($"Master Music Bus Initialised: {masterMusicBus.isValid()}");
			Debug.Log($"Menu Music Bus Initialised: {menuMusicBus.isValid()}");
			if (masterSlider != null && dialogueSlider != null && sfxSlider != null && masterMusicSlider != null && menuMusicSlider != null)
			{
				float value3 = PlayerPrefs.GetFloat("MasterVolume", 1f);
				float value4 = PlayerPrefs.GetFloat("DialogueVolume", 1f);
				float value5 = PlayerPrefs.GetFloat("SFXVolume", 1f);
				float value6 = PlayerPrefs.GetFloat("MasterMusicVolume", 1f);
				float value7 = PlayerPrefs.GetFloat("MenuMusicVolume", 1f);
				masterSlider.value = value3;
				dialogueSlider.value = value4;
				sfxSlider.value = value5;
				masterMusicSlider.value = value6;
				menuMusicSlider.value = value7;
				UpdateMasterVolume(value3);
				UpdateDialogueVolume(value4);
				UpdateSFXVolume(value5);
				UpdateMasterMusicVolume(value6);
				UpdateMenuMusicVolume(value7);
			}
			if (masterSlider != null && dialogueSlider != null && sfxSlider != null && masterMusicSlider != null && menuMusicSlider != null)
			{
				masterSlider.onValueChanged.AddListener(UpdateMasterVolume);
				dialogueSlider.onValueChanged.AddListener(UpdateDialogueVolume);
				sfxSlider.onValueChanged.AddListener(UpdateSFXVolume);
				masterMusicSlider.onValueChanged.AddListener(UpdateMasterMusicVolume);
				menuMusicSlider.onValueChanged.AddListener(UpdateMenuMusicVolume);
			}
			showTipsEnabled = PlayerPrefs.GetInt("ShowTips", 1) == 1;
			if (showTipsToggle != null)
			{
				showTipsToggle.isOn = showTipsEnabled;
				showTipsToggle.onValueChanged.AddListener(delegate
				{
					ToggleShowTips(showTipsToggle.isOn);
				});
			}
			else
			{
				Debug.LogWarning("Show Tips Toggle not assigned!");
			}
			SceneManager.sceneLoaded += OnSceneLoaded;
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (scene.name.Contains("Level") || scene.name.Contains("Game") || scene.name.Contains("Test"))
		{
			ApplyPlayerSettings();
		}
		if (!settingsCanvas.activeSelf)
		{
			return;
		}
		settingsCanvas.SetActive(value: false);
		isMenuOpen = false;
		Time.timeScale = 1f;
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		GameObject gameObject = GameObject.FindGameObjectWithTag(playerTag);
		if (!(gameObject != null))
		{
			return;
		}
		inventoryManager = gameObject.GetComponent<InventoryManager>();
		if (inventoryManager != null)
		{
			inventoryManager.enabled = true;
		}
		Transform transform = gameObject.transform.Find("Inventory Canvas");
		if (transform != null)
		{
			inventoryCanvas = transform.GetComponent<Canvas>();
			if (inventoryCanvas != null)
			{
				inventoryCanvas.gameObject.SetActive(value: true);
			}
		}
	}

	private void ToggleShowTips(bool value)
	{
		showTipsEnabled = value;
		PlayerPrefs.SetInt("ShowTips", value ? 1 : 0);
		PlayerPrefs.Save();
	}

	private void ApplyPlayerSettings()
	{
		GameObject.FindWithTag(playerTag);
		GameObject gameObject = GameObject.FindWithTag("PlayerCamera");
		if (gameObject != null)
		{
			volume = gameObject.GetComponent<Volume>();
			if (volume != null)
			{
				if (volume.profile.TryGet<ColorAdjustments>(out var component))
				{
					float value = PlayerPrefs.GetFloat("Brightness", 0.5f);
					brightnessSlider.value = value;
					UpdateBrightness(value);
				}
				else
				{
					Debug.LogError("Color Adjustments effect not found in the Volume profile.");
				}
				if (volume.profile.TryGet<ColorAdjustments>(out component))
				{
					float value2 = PlayerPrefs.GetFloat("Brightness", 0.5f);
					brightnessSlider.value = value2;
					UpdateBrightness(value2);
				}
				else
				{
					Debug.LogError("Color Adjustments effect not found in the Volume profile.");
				}
			}
		}
		if (brightnessSlider != null)
		{
			brightnessSlider.onValueChanged.AddListener(UpdateBrightness);
		}
	}

	private void OnDestroy()
	{
		if (pauseAction != null)
		{
			pauseAction.performed -= ToggleMenu;
		}
		Button[] array = panelButtons;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].onClick.RemoveAllListeners();
		}
		if (resetButton != null)
		{
			resetButton.onClick.RemoveListener(ResetToDefaultSettings);
		}
		masterSlider.onValueChanged.RemoveListener(UpdateMasterVolume);
		dialogueSlider.onValueChanged.RemoveListener(UpdateDialogueVolume);
		sfxSlider.onValueChanged.RemoveListener(UpdateSFXVolume);
	}

	private void Update()
	{
		if (gameOverCanvas.activeSelf && settingsCanvas.activeSelf)
		{
			OnGameOverMenuActivated();
		}
		if (VentureForthInteraction.IsVentureForthPanelOpen && settingsCanvas.activeSelf)
		{
			Debug.Log("Venture Forth is active. Closing settings.");
			settingsCanvas.SetActive(value: false);
			isMenuOpen = false;
		}
	}

	public void OnGameOverMenuActivated()
	{
		if (settingsCanvas.activeSelf)
		{
			settingsCanvas.SetActive(value: false);
			isMenuOpen = false;
		}
	}

	public void SetCinematicActive(bool isActive)
	{
		isCinematicActive = isActive;
	}

	private void ToggleMenu(InputAction.CallbackContext context)
	{
		if (context.performed)
		{
			ToggleMenu();
		}
	}

	public void ToggleMenu()
	{
		if (gameOverCanvas.activeSelf)
		{
			Debug.Log("Game Over is active. Cannot access settings.");
			return;
		}
		if (isCinematicActive)
		{
			Debug.Log("Cinematic is playing. Cannot open settings.");
			return;
		}
		if (VentureForthInteraction.IsVentureForthPanelOpen)
		{
			Debug.Log("Cannot open settings while Venture Forth is active.");
			return;
		}
		isMenuOpen = !isMenuOpen;
		settingsCanvas.SetActive(isMenuOpen);
		GameObject gameObject = GameObject.FindGameObjectWithTag(playerTag);
		if (isMenuOpen)
		{
			Time.timeScale = 0f;
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			if (gameObject != null)
			{
				inventoryManager = gameObject.GetComponent<InventoryManager>();
				if (inventoryManager != null)
				{
					inventoryManager.enabled = false;
					Debug.Log("InventoryManager disabled.");
				}
				Transform transform = gameObject.transform.Find("Inventory Canvas");
				if (transform != null)
				{
					inventoryCanvas = transform.GetComponent<Canvas>();
					if (inventoryCanvas != null)
					{
						inventoryCanvas.gameObject.SetActive(value: false);
						Debug.Log("Inventory Canvas disabled.");
					}
				}
			}
		}
		else
		{
			Time.timeScale = 1f;
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			if (gameObject != null)
			{
				if (inventoryManager != null)
				{
					inventoryManager.enabled = true;
				}
				Transform transform2 = gameObject.transform.Find("Inventory Canvas");
				if (transform2 != null)
				{
					inventoryCanvas = transform2.GetComponent<Canvas>();
					if (inventoryCanvas != null)
					{
						inventoryCanvas.gameObject.SetActive(value: true);
					}
				}
			}
		}
		Debug.Log("Settings Menu Toggled: " + isMenuOpen);
	}

	public void OpenPanel(int panelIndex)
	{
		if (panelIndex >= 0 && panelIndex < panels.Length)
		{
			if (activePanelIndex != -1)
			{
				panels[activePanelIndex].SetActive(value: false);
			}
			panels[panelIndex].SetActive(value: true);
			activePanelIndex = panelIndex;
			Debug.Log($"Opened Panel Index: {panelIndex}");
		}
		else
		{
			Debug.LogError($"Invalid panel index: {panelIndex}");
		}
	}

	private void UpdateScrollSpeed(float newSpeed)
	{
		scrollSpeed = Mathf.Clamp(newSpeed, 0.01f, 0.5f);
		UpdateScrollSpeedText(scrollSpeed);
		PlayerPrefs.SetFloat("ScrollSpeed", scrollSpeed);
		Debug.Log($"Scroll Speed Updated: {scrollSpeed}");
	}

	private void UpdateScrollSpeedText(float speed)
	{
		if (scrollSpeedInput != null)
		{
			scrollSpeedInput.text = $"{speed:0.00}";
		}
	}

	private void UpdateScrollSpeedFromInput(string input)
	{
		if (float.TryParse(input, out var result))
		{
			result = Mathf.Clamp(result, 0.01f, 0.5f);
			scrollSpeed = result;
			if (scrollSpeedSlider != null)
			{
				scrollSpeedSlider.value = scrollSpeed;
			}
			scrollSpeedInput.text = $"{scrollSpeed:0.00}";
			PlayerPrefs.SetFloat("ScrollSpeed", scrollSpeed);
		}
		else
		{
			Debug.LogError("Invalid input for scroll speed.");
		}
	}

	public float GetScrollSpeed()
	{
		return scrollSpeed;
	}

	private void UpdateBrightness(float value)
	{
		if (volume.profile.TryGet<ColorAdjustments>(out var component))
		{
			component.postExposure.value = Mathf.Lerp(-2f, 2f, value);
			PlayerPrefs.SetFloat("Brightness", value);
		}
	}

	private void UpdateSensitivityFromSlider(float value)
	{
		mouseSensitivity = Mathf.Clamp(value * 100f, 1f, 2000f);
		if (sensitivityInputField != null)
		{
			sensitivityInputField.text = value.ToString("0.00");
		}
		PlayerPrefs.SetFloat("MouseSensitivity", mouseSensitivity);
	}

	private void UpdateSensitivityFromInput(string input)
	{
		if (float.TryParse(input, out var result))
		{
			result = Mathf.Clamp(result, 0.01f, 20f);
			sensitivityInputField.text = result.ToString("0.00");
			mouseSensitivity = result * 100f;
			if (sensitivitySlider != null)
			{
				sensitivitySlider.value = result;
			}
			PlayerPrefs.SetFloat("MouseSensitivity", mouseSensitivity);
		}
		else
		{
			Debug.LogError("Invalid input for sensitivity.");
			sensitivityInputField.text = (mouseSensitivity / 100f).ToString("0.00");
		}
	}

	private void UpdateScrollSensitivityFromSlider(float value)
	{
		scrollSensitivity = value;
		UpdateScrollSensitivity(scrollSensitivity);
		mouseScrollSensitivityInput.text = scrollSensitivity.ToString("0.0");
	}

	private void UpdateScrollSensitivityFromInputField(string value)
	{
		if (float.TryParse(value, out var result))
		{
			result = Mathf.Clamp(result, 0.1f, 40f);
			mouseScrollSensitivityInput.text = result.ToString("0.0");
			scrollSensitivity = result;
			scrollSensitivitySlider.value = scrollSensitivity;
			UpdateScrollSensitivity(scrollSensitivity);
		}
		else
		{
			mouseScrollSensitivityInput.text = scrollSensitivity.ToString("0.0");
		}
	}

	private void UpdateScrollSensitivity(float sensitivity)
	{
		foreach (ScrollRect scrollRect in scrollRects)
		{
			scrollRect.scrollSensitivity = sensitivity;
		}
		PlayerPrefs.SetFloat("ScrollSensitivity", sensitivity);
		PlayerPrefs.Save();
	}

	private void FindAllScrollRects()
	{
		scrollRects = new List<ScrollRect>();
		scrollRects.AddRange(Object.FindObjectsOfType<ScrollRect>(includeInactive: true));
		GameObject[] array = Object.FindObjectsOfType<GameObject>(includeInactive: true);
		foreach (GameObject gameObject in array)
		{
			if (gameObject.scene.name == null)
			{
				scrollRects.AddRange(gameObject.GetComponentsInChildren<ScrollRect>(includeInactive: true));
			}
		}
	}

	public float GetMouseSensitivity()
	{
		return mouseSensitivity;
	}

	public void ResetToDefaultSettings()
	{
		scrollSpeed = 0.03f;
		if (scrollSpeedSlider != null)
		{
			scrollSpeedSlider.value = scrollSpeed;
		}
		if (scrollSpeedInput != null)
		{
			scrollSpeedInput.text = $"{scrollSpeed:0.00}";
		}
		PlayerPrefs.SetFloat("ScrollSpeed", scrollSpeed);
		scrollSensitivity = defaultScrollSensitivity;
		if (scrollSensitivitySlider != null)
		{
			scrollSensitivitySlider.value = scrollSensitivity;
		}
		if (mouseScrollSensitivityInput != null)
		{
			mouseScrollSensitivityInput.text = $"{scrollSensitivity:0.00}";
		}
		PlayerPrefs.SetFloat("ScrollSensitivity", scrollSensitivity);
		brightnessSlider.value = 0.5f;
		UpdateBrightness(0.5f);
		PlayerPrefs.SetFloat("Brightness", 0.5f);
		showTipsEnabled = true;
		if (showTipsToggle != null)
		{
			showTipsToggle.isOn = true;
		}
		PlayerPrefs.SetInt("ShowTips", 1);
		mouseSensitivity = 100f;
		sensitivityInputField.text = (mouseSensitivity / 100f).ToString("0.00");
		PlayerPrefs.SetFloat("MouseSensitivity", mouseSensitivity);
		KeybindSettings.Instance.ResetToDefaults();
		KeybindSettings.Instance.SaveKeybinds();
		masterSlider.value = 1f;
		dialogueSlider.value = 1f;
		sfxSlider.value = 1f;
		masterMusicSlider.value = 1f;
		menuMusicSlider.value = 1f;
		UpdateMasterVolume(1f);
		UpdateDialogueVolume(1f);
		UpdateSFXVolume(1f);
		UpdateMasterMusicVolume(1f);
		UpdateMenuMusicVolume(1f);
		PlayerPrefs.SetFloat("MasterVolume", 1f);
		PlayerPrefs.SetFloat("DialogueVolume", 1f);
		PlayerPrefs.SetFloat("SFXVolume", 1f);
		PlayerPrefs.SetFloat("MasterMusicVolume", 1f);
		PlayerPrefs.SetFloat("MenuMusicVolume", 1f);
		ShowResetText("Settings have been reset to default");
		Debug.Log("Settings Reset to Default");
	}

	private void ShowResetText(string message)
	{
		resetMessageText.text = message;
		if (resetMessageCoroutine != null)
		{
			StopCoroutine(resetMessageCoroutine);
		}
		resetMessageText.gameObject.SetActive(value: true);
		resetMessageCoroutine = StartCoroutine(ShowResetMessage());
	}

	private IEnumerator ShowResetMessage()
	{
		yield return new WaitForSecondsRealtime(3f);
		resetMessageText.text = "";
		resetMessageText.gameObject.SetActive(value: false);
	}

	public void ResumeGame()
	{
		isMenuOpen = false;
		settingsCanvas.SetActive(value: false);
		Time.timeScale = 1f;
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
	}

	public void UpdateMasterVolume(float value)
	{
		masterBus.setVolume(value);
		PlayerPrefs.SetFloat("MasterVolume", value);
	}

	public void UpdateDialogueVolume(float value)
	{
		dialogueBus.setVolume(value);
		PlayerPrefs.SetFloat("DialogueVolume", value);
	}

	public void UpdateSFXVolume(float value)
	{
		sfxBus.setVolume(value);
		PlayerPrefs.SetFloat("SFXVolume", value);
	}

	public void UpdateMasterMusicVolume(float value)
	{
		masterMusicBus.setVolume(value);
		PlayerPrefs.SetFloat("MasterMusicVolume", value);
	}

	public void UpdateMenuMusicVolume(float value)
	{
		menuMusicBus.setVolume(value);
		PlayerPrefs.SetFloat("MenuMusicVolume", value);
	}

    public bool IsPauseInput(InputControl control)
    {
        if (pauseAction == null || control == null)
        {
            return false;
        }

        foreach (InputControl pauseControl in pauseAction.controls)
        {
            if (pauseControl == control)
            {
                return true;
            }
        }

        return false;
    }
}
