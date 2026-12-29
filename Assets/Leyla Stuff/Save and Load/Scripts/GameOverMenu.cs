using UnityEngine;
using UnityEngine.UI;

public class GameOverMenu : MonoBehaviour
{
	public static GameOverMenu Instance;

	[SerializeField]
	private GameObject gameOverPanel;

	public Button[] optionButtons;

	public GameObject[] optionPanels;

	[SerializeField]
	private float delay = 0.5f;

	private PlayerMovement playerMovement;

	private InventoryManager inventoryManager;

	private CameraController cameraController;

	private void Awake()
	{
		gameOverPanel.SetActive(value: false);
		if (Instance == null)
		{
			Instance = this;
		}
	}

	private void Start()
	{
		for (int i = 0; i < optionButtons.Length; i++)
		{
			int index = i;
			optionButtons[i].onClick.AddListener(() =>
			{
				ShowPanel(index);
			});
		}
		HideAllPanels();
	}

	private void ShowPanel(int index)
	{
		HideAllPanels();
		if (index >= 0 && index < optionPanels.Length)
		{
			optionPanels[index].SetActive(value: true);
		}
	}

	public void HideAllPanels()
	{
		GameObject[] array = optionPanels;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetActive(value: false);
		}
	}

	public void LoadLastCheckpoint()
	{
            GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
		if (gameObject != null)
		{
			cameraController = gameObject.GetComponent<CameraController>();
		}
		if (cameraController != null)
		{
			cameraController.SetLookState(state: true);
		}
		Time.timeScale = 1f;
		SaveManager.Instance.LoadGame();
	}

	public void ShowGameOver()
	{
		gameOverPanel.SetActive(value: true);
		Time.timeScale = 0f;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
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
            if (QTEManager.Instance != null)
            {
                QTEManager.Instance.CancelQTE();
            }

            if (GameManager.Instance != null)
            {
                // GameManager.Instance.RestoreInitialUIState();
            }
            if (DialogueManager.Instance != null)
            {
               // DialogueManager.Instance.CancelDialogue();
                // DialogueManager.Instance.ClearDialogueProgress();
            }
        }
	}

	public void HideGameOver()
	{
		Time.timeScale = 1f;
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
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

	public void HideGameOverPanel()
	{
		gameOverPanel.SetActive(value: false);
	}
}
