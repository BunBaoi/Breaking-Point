using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    private string savePath;

    public bool useEncryption = true;

    public CanvasGroup fadeCanvasGroup;

    [SerializeField]
    private GameObject savePanel;

    [SerializeField]
    private Image saveImage;

    [SerializeField]
    private float rotationSpeed = 100f;

    [Header("Conditional Object Removal")]
    [SerializeField] private string removePhillipBoolKey;

    private bool loadInProgress;
    public bool IsLoadingGame => loadInProgress;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            savePath = Application.persistentDataPath + "/save.dat";
            Debug.Log("Save path: " + savePath);
        }
        else
        {
            Object.Destroy(base.gameObject);
        }
    }

    private IEnumerator FadeToBlack(float duration)
    {
        float timeElapsed = 0f;
        fadeCanvasGroup.gameObject.SetActive(value: true);
        while (timeElapsed < duration)
        {
            float alpha = Mathf.Lerp(0f, 1f, timeElapsed / duration);
            fadeCanvasGroup.alpha = alpha;
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        fadeCanvasGroup.alpha = 1f;
    }

    private IEnumerator FadeFromBlack(float duration)
    {
        float timeElapsed = 0f;
        while (timeElapsed < duration)
        {
            float alpha = Mathf.Lerp(1f, 0f, timeElapsed / duration);
            fadeCanvasGroup.alpha = alpha;
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        fadeCanvasGroup.alpha = 0f;
        fadeCanvasGroup.gameObject.SetActive(value: false);
    }

    public void StartNewGame()
    {
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
            Debug.Log("Existing save file deleted.");
        }

        if (CutsceneTracker.Instance != null)
        {
            CutsceneTracker.Instance.ClearCompletedCutscenes();
        }
        // Clear previous journal progress.
        if (PageTracker.Instance != null)
        {
            PageTracker.Instance.ClearPages();

            Debug.Log("[Journal] Cleared pages for new game.");
        }
    }

    public void SaveGame()
    {
        StartCoroutine(ShowSavePanelAndStartRotation());
        SaveData saveData = new SaveData();
        saveData.sceneName = SceneManager.GetActiveScene().name;
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (gameObject != null)
        {
            saveData.playerPosition = new SerializableVector3(gameObject.transform.position);
            saveData.playerRotation = new SerializableQuaternion(gameObject.transform.rotation);
        }
        CameraController component = GameObject.FindGameObjectWithTag("PlayerCamera").GetComponent<CameraController>();
        if (component != null)
        {
            saveData.cameraXRotation = component.xRotation;
        }
        foreach (string boolKey in BoolManager.Instance.GetBoolKeys())
        {
            bool flag = BoolManager.Instance.GetBool(boolKey);
            saveData.boolStates.Add(new BoolState(boolKey, flag));
            Debug.Log($"Saving Bool State - {boolKey}: {flag}");
        }
        foreach (KeyValuePair<string, string> trackedObject in ObjectTracker.Instance.GetTrackedObjects())
        {
            GameObject gameObject2 = GameObject.Find(trackedObject.Key);
            if (gameObject2 != null)
            {
                saveData.objectActiveStates.Add(new ObjectActiveState(trackedObject.Key, gameObject2.activeSelf, isDestroyed: false));
                Debug.Log($"Object {trackedObject.Key} found in the scene. Active state: {gameObject2.activeSelf}, Not destroyed.");
            }
            else if (ObjectTracker.Instance.IsObjectDestroyed(trackedObject.Key))
            {
                Debug.Log("Object " + trackedObject.Key + " not found in the scene, but marked as destroyed. Adding to save with destroyed state.");
                saveData.objectActiveStates.Add(new ObjectActiveState(trackedObject.Key, isActive: false, isDestroyed: true));
            }
            else
            {
                Debug.LogWarning("Object " + trackedObject.Key + " not found and not marked as destroyed.");
            }
        }
        foreach (DroppedItemData droppedItem in ObjectTracker.Instance.GetDroppedItems())
        {
            saveData.droppedItems.Add(droppedItem);
        }
        DayNightCycle dayNightCycle = Object.FindObjectOfType<DayNightCycle>();
        if (dayNightCycle != null)
        {
            saveData.savedDay = dayNightCycle.day;
            saveData.savedHours = dayNightCycle.hours;
            saveData.savedMinutes = dayNightCycle.minutes;
        }
        foreach (JournalPage page in PageTracker.Instance.Pages)
        {
            saveData.journalPageIDs.Add(page.pageID);

            Debug.Log(
       $"[Journal Saving] Title: {page.pageTitle} | " +
       $"ID: {page.pageID} | " +
       $"Frame: {Time.frameCount}"
   );
        }
        foreach (string allDialogueID in DialogueManager.Instance.GetAllDialogueIDs())
        {
            bool dialogueProgress = DialogueManager.Instance.GetDialogueProgress(allDialogueID);
            saveData.dialogueStates.Add(new DialogueState(allDialogueID, dialogueProgress));
        }
        foreach (string completedCutsceneID in CutsceneTracker.Instance.GetCompletedCutsceneIDs())
        {
            saveData.completedCutsceneIDs.Add(completedCutsceneID);
        }
        PlayerStats component2 = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerStats>();
        if (component2 != null)
        {
            saveData.oxygen = component2.Oxygen;
            saveData.energy = component2.Energy;
        }
        foreach (string inventoryID in InventoryManager.Instance.GetInventoryIDs())
        {
            saveData.inventoryItems.Add(inventoryID);
        }
        foreach (string shownTipID in TipManager.Instance.GetShownTipIDs())
        {
            saveData.shownTipIDs.Add(shownTipID);
        }
        string text = JsonUtility.ToJson(saveData);
        if (useEncryption)
        {
            string text2 = EncryptionUtility.Encrypt(text);
            File.WriteAllText(savePath, text2);
            Debug.Log("Game saved with encryption.");
            string text3 = EncryptionUtility.Decrypt(text2);
            Debug.Log("Decrypted Data: " + text3);
            Debug.Log("Encrypted Data (Base64): " + text2);
        }
        else
        {
            File.WriteAllText(savePath, text);
            Debug.Log("Game saved without encryption.");
        }
        StartCoroutine(HideSavePanel());
    }

    private IEnumerator ShowSavePanelAndStartRotation()
    {
        savePanel.SetActive(value: true);
        float fadeDuration = 1f;
        float timeElapsed = 0f;
        CanvasGroup panelCanvasGroup = savePanel.GetComponent<CanvasGroup>();
        while (timeElapsed < fadeDuration)
        {
            panelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timeElapsed / fadeDuration);
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        panelCanvasGroup.alpha = 1f;
        while (true)
        {
            saveImage.transform.Rotate(Vector3.forward, rotationSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    private IEnumerator HideSavePanel()
    {
        float fadeDuration = 1f;
        float timeElapsed = 0f;
        CanvasGroup panelCanvasGroup = savePanel.GetComponent<CanvasGroup>();
        while (timeElapsed < fadeDuration)
        {
            panelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timeElapsed / fadeDuration);
            timeElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        panelCanvasGroup.alpha = 0f;
        savePanel.SetActive(value: false);
    }

    public void LoadGame()
    {
        if (loadInProgress)
        {
            return;
        }

        if (!File.Exists(savePath))
        {
            Debug.LogWarning("No save file found!");
            return;
        }
        string text = File.ReadAllText(savePath);
        string text2 = "";
        text2 = ((!useEncryption) ? text : EncryptionUtility.Decrypt(text));
        SaveData data = JsonUtility.FromJson<SaveData>(text2);
        if (data == null)
        {
            Debug.LogError("Unable to read save data.");
            return;
        }

        loadInProgress = true;
        StartCoroutine(FadeToBlack(1f));
        StartCoroutine(LoadSceneAndApplyData(data));
    }

    private IEnumerator LoadSceneAndApplyData(SaveData data)
    {
        yield return new WaitForSecondsRealtime(1f);
        if (GameOverMenu.Instance != null)
        {
            GameOverMenu.Instance.HideGameOverPanel();
        }
        // FIRST: Cancel all existing dialogue activity.
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.CancelDialogue();
            DialogueManager.Instance.ClearDialogueProgress();
            DialogueManager.Instance.SetBackgroundPanelActive(false);
        }

        // SECOND: Restore the initial dialogue UI.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestoreInitialUIState();
        }

        if (CutsceneTracker.Instance != null)
        {
            CutsceneTracker.Instance.ClearCompletedCutscenes();

            // Seed saved completions before scene activation so scene-loaded
            // cinematic triggers cannot replay already completed sequences.
            foreach (string completedCutsceneID in data.completedCutsceneIDs)
            {
                CutsceneTracker.Instance.MarkCutsceneAsCompleted(completedCutsceneID);
            }
        }

        // Wait for dynamically generated UI to be destroyed.
        yield return null;

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(data.sceneName);
        yield return new WaitUntil(() => asyncLoad.isDone);
        yield return null;
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        // Find the actual persistent player.

        if (gameObject != null)
        {
            CharacterController characterController =
                gameObject.GetComponent<CharacterController>();

            Vector3 savedPosition = data.playerPosition.ToVector3();
            Quaternion savedRotation = data.playerRotation.ToQuaternion();

            // Remember the controller's previous state.
            bool controllerWasEnabled =
                characterController != null && characterController.enabled;

            // Disable the controller before teleporting.
            if (characterController != null)
            {
                characterController.enabled = false;
            }

            // Restore the saved checkpoint position and rotation.
            gameObject.transform.SetPositionAndRotation(
                savedPosition,
                savedRotation
            );

            Physics.SyncTransforms();

            // Restore the controller's previous state.
            if (characterController != null)
            {
                characterController.enabled = controllerWasEnabled;
            }

            Physics.SyncTransforms();

            Debug.Log("[Checkpoint] Saved position: " + savedPosition);
            Debug.Log("[Checkpoint] Player position: " +
                      gameObject.transform.position);
        }
        else
        {
            Debug.LogError("[Checkpoint] Player could not be found.");
        }
        CameraController component = GameObject.FindGameObjectWithTag("PlayerCamera").GetComponent<CameraController>();
        if (component != null)
        {
            component.xRotation = data.cameraXRotation;
        }
        BoolManager.Instance.ClearAllBools();
        PageTracker.Instance.ClearPages();
        // DialogueManager.Instance.ClearDialogueProgress();
        InventoryManager.Instance.ClearInventory();
        yield return null;
        foreach (BoolState boolState in data.boolStates)
        {
            if (BoolManager.Instance != null)
            {
                BoolManager.Instance.SetBool(boolState.key, boolState.value);
                Debug.Log($"Restoring Bool State - {boolState.key}: {boolState.value}");
            }
            else
            {
                Debug.LogWarning("BoolManager not found. Failed to restore " + boolState.key + ".");
            }
        }
        foreach (ObjectActiveState objectActiveState in data.objectActiveStates)
        {
            GameObject gameObject2 = GameObject.Find(objectActiveState.objectName);
            if (gameObject2 != null)
            {
                if (!objectActiveState.isDestroyed)
                {
                    gameObject2.SetActive(objectActiveState.isActive);
                    Debug.Log($"Object {objectActiveState.objectName} restored with active state: {objectActiveState.isActive}");
                }
                else
                {
                    Debug.Log("Object " + objectActiveState.objectName + " was marked as destroyed and has been destroyed in the scene.");
                    ObjectTracker.Instance.MarkAsDestroyed(objectActiveState.objectName);
                    Object.Destroy(gameObject2);
                }
            }
            else if (objectActiveState.isDestroyed)
            {
                ObjectTracker.Instance.MarkAsDestroyed(objectActiveState.objectName);
                Debug.LogWarning("Object " + objectActiveState.objectName + " was destroyed and cannot be restored.");
            }
            else
            {
                Debug.LogWarning("Object " + objectActiveState.objectName + " not found in the scene.");
            }
        }
        foreach (DroppedItemData droppedItem in data.droppedItems)
        {
            GameObject gameObject3 = Object.Instantiate(Resources.Load<GameObject>(droppedItem.objectName));
            Transform obj = gameObject3.transform;
            SerializableVector3 position = droppedItem.position;
            obj.position = position.ToVector3();
            gameObject3.SetActive(value: true);
            ObjectTracker.Instance.TrackDroppedItem(droppedItem.objectName, gameObject3.transform.position);
        }
        DayNightCycle dayNightCycle = Object.FindObjectOfType<DayNightCycle>();
        if (dayNightCycle != null)
        {
            dayNightCycle.day = data.savedDay;
            dayNightCycle.hours = data.savedHours;
            dayNightCycle.minutes = data.savedMinutes;
            dayNightCycle.UpdateLighting();
            dayNightCycle.UpdateTimeUI();
        }
        foreach (string journalPageID in data.journalPageIDs)
        {
            JournalPage journalPage = PageTracker.Instance.FindJournalPageByID(journalPageID);
            if (journalPage != null)
            {
                PageTracker.Instance.AddPage(journalPage);

                Debug.Log(
                    $"[Journal Restored] Title: {journalPage.pageTitle} | " +
                    $"ID: {journalPage.pageID}"
                );
            }
            else
            {
                Debug.LogError(
                    $"[Journal Missing] Could not find page with ID: " +
                    journalPageID
                );
            }
        }
        PlayerStats component2 = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerStats>();
        if (component2 != null)
        {
            component2.Oxygen = data.oxygen;
            component2.Energy = data.energy;
        }
        foreach (DialogueState dialogueState in data.dialogueStates)
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.SetDialogueProgress(dialogueState.dialogueID, dialogueState.isCompleted);
                Debug.Log($"Restoring Dialogue Progress for {dialogueState.dialogueID}: {dialogueState.isCompleted}");
            }
            else
            {
                Debug.LogWarning("DialogueManager not found. Failed to restore dialogue progress for " + dialogueState.dialogueID + ".");
            }
        }
        if (CutsceneTracker.Instance != null)
        {
            foreach (string completedCutsceneID in data.completedCutsceneIDs)
            {
                CutsceneTracker.Instance.MarkCutsceneAsCompleted(completedCutsceneID);
            }
        }
        TipManager.Instance.SetShownTipIDs(data.shownTipIDs);
        InventoryManager.Instance.LoadInventory(data.inventoryItems);

        RemovePhillipIfRequired();

        PlayerStats.Instance.IsAlive = true;
        PlayerStats.Instance.SetInventoryAndHandsActive(true);
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            InventoryManager inventory =
                player.GetComponent<InventoryManager>();

            if (inventory != null)
            {
                inventory.enabled = true;
            }

            Transform inventoryCanvas =
                player.transform.Find("Inventory Canvas");

            if (inventoryCanvas != null)
            {
                inventoryCanvas.gameObject.SetActive(true);

                Debug.Log("[Checkpoint] Inventory Canvas reactivated.");
            }
        }
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.SetBackgroundPanelActive(false);
        }
        StartCoroutine(FadeFromBlack(2f));
        loadInProgress = false;
        if (GameOverMenu.Instance != null)
        {
            GameOverMenu.Instance.LogCheckpointState(
                "After Checkpoint Fully Loaded"
            );
        }
        Debug.Log("Game loaded.");
    }

    private void RemovePhillipIfRequired()
    {
        if (BoolManager.Instance == null ||
            string.IsNullOrEmpty(removePhillipBoolKey))
        {
            return;
        }

        if (!BoolManager.Instance.GetBool(removePhillipBoolKey))
        {
            return;
        }

        // Search only the currently loaded scene, including inactive objects.
        Scene currentScene = SceneManager.GetActiveScene();

        foreach (GameObject root in currentScene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.CompareTag("Phillip"))
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);

                    Debug.Log("Phillip removed because " +
                              removePhillipBoolKey + " is true.");
                }
            }
        }
    }
}
