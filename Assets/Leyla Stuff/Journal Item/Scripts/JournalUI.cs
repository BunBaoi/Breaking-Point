using System.Collections.Generic;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class JournalUI : MonoBehaviour
{
	[Header("UI Elements")]
	[SerializeField]
	private GameObject journalUI;

	[SerializeField]
	private EventReference pageTurnSFX;

	[Header("Left Page UI")]
	[SerializeField]
	private Image leftPageBackground;

	[SerializeField]
	private TMP_Text leftTitleText;

	[SerializeField]
	private TMP_Text leftContentText;

	[SerializeField]
	private Transform leftChecklistContainer;

	[Header("Right Page UI")]
	[SerializeField]
	private Image rightPageBackground;

	[SerializeField]
	private TMP_Text rightTitleText;

	[SerializeField]
	private TMP_Text rightContentText;

	[SerializeField]
	private Transform rightChecklistContainer;

	[Header("Checklist Prefab")]
	[SerializeField]
	private GameObject checklistItemPrefab;

	[Header("Navigation Buttons")]
	[SerializeField]
	private Button nextPageButton;

	[SerializeField]
	private Button prevPageButton;

	[SerializeField]
	private Image nextPageImage;

	[SerializeField]
	private Image prevPageImage;

	private PlayerMovement playerMovement;

	private CameraController cameraController;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string useItemName = "Use";

	[SerializeField]
	private string nextPageName = "Next";

	[SerializeField]
	private string previousPageName = "Previous";

	private InputAction useItem;

	private InputAction nextPage;

	private InputAction previousPage;

	[SerializeField]
	private int previousPageIndex;

	[SerializeField]
	private bool nextOrPreviousPageCalled;

	[Header("Inventory Setups")]
	[SerializeField]
	private InventoryManager inventoryManager;

	[SerializeField]
	private Canvas inventoryCanvas;

	private int currentPageIndex;

	[SerializeField]
	private bool isJournalOpen;

	[SerializeField]
	private List<JournalPage> pages
	{
		get
		{
			if (!(PageTracker.Instance != null))
			{
				return new List<JournalPage>();
			}
			return PageTracker.Instance.Pages;
		}
	}

	private void Awake()
	{
		if (inputActions == null)
		{
			inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
			if (inputActions == null)
			{
				Debug.LogError("PlayerInputs asset not found in Resources/Keybinds folder!");
			}
		}
		journalUI.SetActive(value: false);
	}

	private void Start()
	{
		GameObject gameObject = GameObject.FindWithTag("Player");
		if (gameObject != null)
		{
			inventoryManager = gameObject.GetComponent<InventoryManager>();
			inventoryCanvas = gameObject.transform.Find("Inventory Canvas")?.GetComponent<Canvas>();
		}
		journalUI.SetActive(value: false);
		nextPageButton.onClick.AddListener(NextPage);
		prevPageButton.onClick.AddListener(PreviousPage);
		useItem = inputActions.FindAction(useItemName);
		nextPage = inputActions.FindAction(nextPageName);
		previousPage = inputActions.FindAction(previousPageName);
		if (useItem != null)
		{
			useItem.Enable();
		}
		if (nextPage != null)
		{
			nextPage.Enable();
		}
		if (previousPage != null)
		{
			previousPage.Enable();
		}
	}

	private void Update()
	{
		if (CinematicSequence.IsCinematicActive)
		{
			return;
		}
		if (useItem.triggered)
		{
			ToggleJournal();
		}
		if (!isJournalOpen)
		{
			return;
		}
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			playerMovement = gameObject.GetComponent<PlayerMovement>();
			cameraController = gameObject.GetComponentInChildren<CameraController>();
			if (isJournalOpen)
			{
				if (playerMovement != null)
				{
					playerMovement.SetMovementState(state: false);
				}
				if (cameraController != null)
				{
					cameraController.enabled = false;
				}
				if (inventoryManager != null)
				{
					inventoryManager.enabled = false;
					inventoryCanvas.gameObject.SetActive(value: false);
				}
				Cursor.visible = true;
				Cursor.lockState = CursorLockMode.None;
				currentPageIndex = ((PageTracker.Instance != null) ? PageTracker.Instance.CurrentPageIndex : 0);
				UpdateJournalUI();
				UpdateNextPrevPageImage(nextPageImage.gameObject, nextPageName);
				UpdateNextPrevPageImage(prevPageImage.gameObject, previousPageName);
				List<JournalPage> list = PageTracker.Instance.Pages;
				if (nextPage.triggered && list.Count > 2 && currentPageIndex + 1 < list.Count)
				{
					NextPage();
				}
				if (previousPage.triggered)
				{
					PreviousPage();
				}
			}
		}
		else
		{
			Debug.LogError("No GameObject with the tag 'Player' found in the scene.");
		}
	}

	public void SetJournalState(bool state)
	{
		isJournalOpen = state;
	}

	private void UpdateNextPrevPageImage(GameObject imageObject, string actionName)
	{
		if (KeyBindingManager.Instance == null || imageObject == null || inputActions == null)
		{
			return;
		}
		InputAction inputAction = inputActions.FindAction(actionName);
		if (inputAction == null)
		{
			return;
		}
		int num = (KeyBindingManager.Instance.IsUsingController() ? 1 : 0);
		if (inputAction.bindings.Count <= num)
		{
			return;
		}
		InputBinding inputBinding = inputAction.bindings[num];
		string sanitisedKeyName = KeyBindingManager.Instance.GetSanitisedKeyName(inputBinding.effectivePath);
		if (string.IsNullOrEmpty(sanitisedKeyName))
		{
			Debug.LogWarning("No key binding found for action: " + actionName);
			return;
		}
		KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(actionName);
		if (keybinding == null)
		{
			return;
		}
		Image component = imageObject.GetComponent<Image>();
		if (!(component == null))
		{
			component.sprite = (KeyBindingManager.Instance.IsUsingController() ? keybinding.controllerSprite : keybinding.keySprite);
			Animator animator = imageObject.GetComponent<Animator>();
			if (animator == null)
			{
				animator = imageObject.AddComponent<Animator>();
			}
			animator.enabled = true;
			string text = (KeyBindingManager.Instance.IsUsingController() ? "UI/Controller/" : "UI/Keyboard/");
			string sanitisedKeyName2 = KeyBindingManager.Instance.GetSanitisedKeyName(sanitisedKeyName);
			RuntimeAnimatorController runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(text + sanitisedKeyName2);
			if (runtimeAnimatorController != null)
			{
				animator.runtimeAnimatorController = runtimeAnimatorController;
				Debug.Log("Assigned animator '" + sanitisedKeyName2 + "' to " + imageObject.name);
			}
			else
			{
				Debug.LogError("Animator '" + sanitisedKeyName2 + "' not found in " + text);
			}
		}
	}

	private void ToggleJournal()
	{
		if (CinematicSequence.IsCinematicActive)
		{
			return;
		}
		isJournalOpen = !isJournalOpen;
		journalUI.SetActive(isJournalOpen);
		GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
		if (gameObject != null)
		{
			playerMovement = gameObject.GetComponent<PlayerMovement>();
			cameraController = gameObject.GetComponentInChildren<CameraController>();
			if (isJournalOpen)
			{
				if (playerMovement != null)
				{
					playerMovement.SetMovementState(state: false);
				}
				if (cameraController != null)
				{
					cameraController.enabled = false;
				}
				if (inventoryManager != null)
				{
					inventoryManager.enabled = false;
					inventoryCanvas.gameObject.SetActive(value: false);
				}
				UpdateNextPrevPageImage(nextPageImage.gameObject, nextPageName);
				UpdateNextPrevPageImage(prevPageImage.gameObject, previousPageName);
				Cursor.visible = true;
				Cursor.lockState = CursorLockMode.None;
				currentPageIndex = ((PageTracker.Instance != null) ? PageTracker.Instance.CurrentPageIndex : 0);
				UpdateJournalUI();
			}
			else
			{
				if (inventoryManager != null)
				{
					inventoryManager.enabled = true;
					inventoryCanvas.gameObject.SetActive(value: true);
				}
				if (playerMovement != null)
				{
					playerMovement.SetMovementState(state: true);
				}
				if (cameraController != null)
				{
					cameraController.enabled = true;
				}
				Cursor.visible = false;
				Cursor.lockState = CursorLockMode.Locked;
			}
		}
		else
		{
			Debug.LogError("No GameObject with the tag 'Player' found in the scene.");
		}
	}

	private void UpdatePreviousPageImage()
	{
		if (!(KeyBindingManager.Instance == null))
		{
			KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(previousPageName);
			if (keybinding != null)
			{
				prevPageImage.sprite = (KeyBindingManager.Instance.IsUsingController() ? keybinding.controllerSprite : keybinding.keySprite);
			}
		}
	}

	private void UpdateNextPageImage()
	{
		if (!(KeyBindingManager.Instance == null))
		{
			KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(nextPageName);
			if (keybinding != null)
			{
				nextPageImage.sprite = (KeyBindingManager.Instance.IsUsingController() ? keybinding.controllerSprite : keybinding.keySprite);
			}
		}
	}

	private void UpdateJournalUI()
	{
		if (!(PageTracker.Instance == null) && PageTracker.Instance.Pages.Count != 0)
		{
			List<JournalPage> list = PageTracker.Instance.Pages;
			if (useItem.triggered)
			{
				Debug.Log("Force UI update due to input action");
			}
			else if (!nextOrPreviousPageCalled && list.Count == previousPageIndex)
			{
				Debug.Log("No new page added, skipping UI update");
				return;
			}
			previousPageIndex = list.Count;
			nextOrPreviousPageCalled = false;
			Debug.Log("updated journal ui");
			ClearPageUI(leftTitleText, leftContentText, leftChecklistContainer);
			ClearPageUI(rightTitleText, rightContentText, rightChecklistContainer);
			if (currentPageIndex < list.Count)
			{
				UpdatePageUI(list[currentPageIndex], leftTitleText, leftContentText, leftChecklistContainer);
			}
			if (currentPageIndex + 1 < list.Count)
			{
				UpdatePageUI(list[currentPageIndex + 1], rightTitleText, rightContentText, rightChecklistContainer);
			}
			else
			{
				ClearPageUI(rightTitleText, rightContentText, rightChecklistContainer);
			}
			UpdatePreviousPageImage();
			UpdateNextPageImage();
			prevPageButton.interactable = currentPageIndex > 0;
			nextPageButton.interactable = currentPageIndex + 2 < list.Count;
		}
	}

	private void UpdatePageUI(JournalPage page, TMP_Text title, TMP_Text content, Transform checklistContainer)
	{
		title.text = page.pageTitle;
		if (page is TextPage textPage)
		{
			content.gameObject.SetActive(value: true);
			checklistContainer.gameObject.SetActive(value: false);
			content.text = textPage.content;
		}
		else if (page is ObjectivesPage objectivesPage)
		{
			content.gameObject.SetActive(value: false);
			checklistContainer.gameObject.SetActive(value: true);
			UpdateChecklist(objectivesPage, checklistContainer);
		}
	}

	private void ClearPageUI(TMP_Text title, TMP_Text content, Transform checklistContainer)
	{
		title.text = "";
		content.text = "";
		content.gameObject.SetActive(value: false);
		checklistContainer.gameObject.SetActive(value: false);
	}

	private void UpdateChecklist(ObjectivesPage objectivesPage, Transform checklistContainer)
	{
		foreach (Transform item in checklistContainer)
		{
			Object.Destroy(item.gameObject);
		}
		List<bool> checklistStatus = objectivesPage.GetChecklistStatus();
		for (int i = 0; i < objectivesPage.objectives.Count; i++)
		{
			GameObject obj = Object.Instantiate(checklistItemPrefab, checklistContainer);
			TMP_Text componentInChildren = obj.GetComponentInChildren<TMP_Text>();
			Toggle componentInChildren2 = obj.GetComponentInChildren<Toggle>();
			componentInChildren.text = objectivesPage.objectives[i].text;
			componentInChildren2.isOn = checklistStatus[i];
			componentInChildren2.interactable = false;
		}
	}

	public void NextPage()
	{
		Debug.Log("Next Page clicked");
		if (!(PageTracker.Instance == null))
		{
			nextOrPreviousPageCalled = true;
			if (currentPageIndex + 2 < PageTracker.Instance.Pages.Count)
			{
				currentPageIndex += 2;
				PageTracker.Instance.SetCurrentPageIndex(currentPageIndex);
				UpdateJournalUI();
				RuntimeManager.PlayOneShot(pageTurnSFX);
				Debug.Log($"Pages {currentPageIndex + 1} and {currentPageIndex + 2} updated");
			}
			else
			{
				Debug.Log("No more pages to show.");
			}
		}
	}

	public void PreviousPage()
	{
		Debug.Log("Previous Page clicked");
		if (!(PageTracker.Instance == null))
		{
			nextOrPreviousPageCalled = true;
			if (currentPageIndex - 2 >= 0)
			{
				currentPageIndex -= 2;
				PageTracker.Instance.SetCurrentPageIndex(currentPageIndex);
				UpdateJournalUI();
				RuntimeManager.PlayOneShot(pageTurnSFX);
				Debug.Log($"Pages {currentPageIndex + 1} and {currentPageIndex + 2} updated");
			}
			else if (currentPageIndex - 1 >= 0)
			{
				currentPageIndex--;
				PageTracker.Instance.SetCurrentPageIndex(currentPageIndex);
				UpdateJournalUI();
				Debug.Log($"Page {currentPageIndex + 1} updated with blank right side");
			}
			else
			{
				Debug.Log("Already on the first set of pages.");
			}
		}
	}
}
