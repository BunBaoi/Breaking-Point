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
        LogCheckpointState("Before Loading Checkpoint");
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
            LogCheckpointState("After ShowGameOver");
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
            LogCheckpointState("After HideGameOver");
        }
	}

	public void HideGameOverPanel()
	{
		gameOverPanel.SetActive(value: false);
	}

    public void LogCheckpointState(string stage)
    {
        System.Text.StringBuilder log =
            new System.Text.StringBuilder();

        log.AppendLine("========== CHECKPOINT DEBUG ==========");
        log.AppendLine("Stage: " + stage);
        log.AppendLine("Frame: " + Time.frameCount);
        log.AppendLine("Time Scale: " + Time.timeScale);
        log.AppendLine("Cursor Locked: " + Cursor.lockState);

        // Find the player referenced by the PlayerManager.
        GameObject persistentPlayer = null;

        if (PlayerManager.Instance != null)
        {
            persistentPlayer = PlayerManager.Instance.playerInstance;
        }

        // Find the active player using the tag.
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        log.AppendLine("PlayerManager Player: " +
            GetObjectDebugInfo(persistentPlayer));

        log.AppendLine("Player Found By Tag: " +
            GetObjectDebugInfo(player));

        log.AppendLine("Same Player Instance: " +
            (player != null && player == persistentPlayer));

        // Check for duplicate players, including inactive ones.
        PlayerStats[] allPlayers = FindObjectsOfType<PlayerStats>(true);

        log.AppendLine("Total Players Found: " + allPlayers.Length);

        foreach (PlayerStats foundPlayer in allPlayers)
        {
            log.AppendLine("Found Player: " +
                GetObjectDebugInfo(foundPlayer.gameObject));
        }

        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            InventoryManager inventory = player.GetComponent<InventoryManager>();
            CharacterController controller = player.GetComponent<CharacterController>();

            log.AppendLine("--- PLAYER STATUS ---");

            if (stats != null)
            {
                log.AppendLine("Player IsAlive: " + stats.IsAlive);
                log.AppendLine("Player IsInCamp: " + stats.IsInCamp);
                log.AppendLine("Oxygen: " + stats.Oxygen);
                log.AppendLine("Energy: " + stats.Energy);

                log.AppendLine("PlayerStats Singleton Matches: " +
                    (PlayerStats.Instance == stats));
            }

            log.AppendLine("Can Move: " +
                (movement != null ? movement.canMove.ToString() : "Missing"));

            log.AppendLine("CharacterController Enabled: " +
                (controller != null ? controller.enabled.ToString() : "Missing"));

            log.AppendLine("--- INVENTORY STATUS ---");

            if (inventory != null)
            {
                log.AppendLine("Inventory Manager Enabled: " +
                    inventory.enabled);

                log.AppendLine("Inventory Manager Active: " +
                    inventory.isActiveAndEnabled);

                log.AppendLine("Inventory Singleton Matches: " +
                    (InventoryManager.Instance == inventory));
            }
            else
            {
                log.AppendLine("Inventory Manager: MISSING");
            }

            Transform inventoryTransform =
                player.transform.Find("Inventory Canvas");

            if (inventoryTransform != null)
            {
                Canvas canvas = inventoryTransform.GetComponent<Canvas>();

                log.AppendLine("Inventory Canvas Active Self: " +
                    inventoryTransform.gameObject.activeSelf);

                log.AppendLine("Inventory Canvas Active In Hierarchy: " +
                    inventoryTransform.gameObject.activeInHierarchy);

                log.AppendLine("Inventory Canvas Component Enabled: " +
                    (canvas != null ? canvas.enabled.ToString() : "Missing"));
            }
            else
            {
                log.AppendLine("Inventory Canvas: MISSING");
            }

            log.AppendLine("--- PLAYER HANDS ---");

            bool leftHandFound = false;
            bool rightHandFound = false;

            // Include inactive hands when searching.
            Transform[] children =
                player.GetComponentsInChildren<Transform>(true);

            foreach (Transform child in children)
            {
                if (child.name == "Left Hand")
                {
                    leftHandFound = true;

                    log.AppendLine("Left Hand: " +
                        GetObjectDebugInfo(child.gameObject));
                }

                if (child.name == "Right Hand")
                {
                    rightHandFound = true;

                    log.AppendLine("Right Hand: " +
                        GetObjectDebugInfo(child.gameObject));
                }
            }

            log.AppendLine("Left Hand Exists: " + leftHandFound);
            log.AppendLine("Right Hand Exists: " + rightHandFound);
        }

        log.AppendLine("--- MANAGER STATUS ---");

        if (DialogueManager.Instance != null)
        {
            log.AppendLine("Dialogue Active: " +
                DialogueManager.Instance.IsDialogueActive());

            log.AppendLine("Automatic Dialogue Active: " +
                DialogueManager.Instance.IsAutomaticDialogueActive);

            log.AppendLine("Can Start Dialogue: " +
                DialogueManager.Instance.canStartDialogue);
        }

        if (SettingsManager.Instance != null)
        {
            log.AppendLine("Settings Menu Open: " +
                SettingsManager.Instance.isMenuOpen);
        }

        if (SaveManager.Instance != null)
        {
            log.AppendLine("Game Loading: " +
                SaveManager.Instance.IsLoadingGame);
        }

        if (QTEManager.Instance != null)
        {
            log.AppendLine("QTE Sequence Active: " +
                QTEManager.Instance.IsQTESequenceActive);
        }

        log.AppendLine("Cinematic Active: " +
            CinematicSequence.IsCinematicActive);

        log.AppendLine("======================================");

        Debug.Log(log.ToString());
    }

    private string GetObjectDebugInfo(GameObject obj)
    {
        if (obj == null)
        {
            return object.ReferenceEquals(obj, null)
                ? "NULL"
                : "DESTROYED REFERENCE";
        }

        return obj.name +
               " | ID: " + obj.GetInstanceID() +
               " | Scene: " + obj.scene.name +
               " | Active Self: " + obj.activeSelf +
               " | Active In Hierarchy: " + obj.activeInHierarchy;
    }
}
