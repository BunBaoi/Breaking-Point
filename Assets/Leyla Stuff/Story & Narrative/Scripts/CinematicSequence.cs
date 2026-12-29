using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using FMOD.Studio;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CinematicSequence : MonoBehaviour
{
    [Header("Cinematic Data")]
    [SerializeField]
    private CinematicData cinematicData;

    [Header("UI Elements")]
    [SerializeField]
    private TMP_Text chapterText;

    [SerializeField]
    private TMP_Text dialogueText;

    [SerializeField]
    private CanvasGroup canvasGroup;

    [SerializeField]
    private Canvas canvas;

    [SerializeField]
    private Image cinematicImageHolder;

    [Header("Dialogue Display Settings")]
    [SerializeField]
    private float dialogueSpeedFactor = 0.05f;

    [SerializeField]
    private float randomTextMinDuration = 5f;

    [SerializeField]
    private float randomTextMaxDuration = 10f;

    [SerializeField]
    private float chapterDisplayDuration = 3f;

    [SerializeField]
    private float dialogueDelayDuration = 1.5f;

    private List<RectTransform> activeRandomTexts = new List<RectTransform>();

    [Header("Fade Settings")]
    [SerializeField]
    private float textFadeOutDuration = 1f;

    [SerializeField]
    private float textFadeInDuration = 1f;

    [Header("Camera")]
    [SerializeField]
    private CinemachineVirtualCamera cinematicCameraPrefab;

    [SerializeField]
    private float cameraPanDuration = 2f;

    [SerializeField]
    private float cameraRemovalDelay = 0.5f;

    private CinemachineVirtualCamera instantiatedCamera;

    private List<Camera> disabledCameras = new List<Camera>();

    [Header("Bool Conditions")]
    [SerializeField]
    private List<string> requiredBoolKeysTrue = new List<string>();

    [SerializeField]
    private List<string> requiredBoolKeysFalse = new List<string>();

    [SerializeField]
    private float eventIdsDelay = 0.5f;

    [Header("Completion Tracking")]
    [SerializeField] private string cinematicID;

    public bool CanTrackCompletion =>
        !string.IsNullOrEmpty(cinematicID) && CutsceneTracker.Instance != null;

    public bool HasCompleted =>
        CanTrackCompletion &&
        CutsceneTracker.Instance.IsCutsceneCompleted(cinematicID);

    public bool IsPlaying { get; private set; }

    [Header("Other Scripts")]
    private PlayerMovement playerMovement;

    private CameraController cameraController;

    [SerializeField]
    private InventoryManager inventoryManager;

    [SerializeField]
    private Canvas inventoryCanvas;

    [SerializeField]
    private DayNightCycle dayNightCycle;

    public static bool IsCinematicActive { get; private set; }

    public event Action OnCinematicFinished;

    public event Action OnCinematicStarted;


    private void Start()
    {
        canvas.gameObject.SetActive(value: false);
    }

    public void StartCinematic()
    {
        if (AreConditionsMet())
        {
            SettingsManager.Instance.SetCinematicActive(isActive: true);
            GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
            if (gameObject != null)
            {
                playerMovement = gameObject.GetComponent<PlayerMovement>();
                if (playerMovement != null)
                {
                    playerMovement.SetMovementState(state: false);
                }
                inventoryManager = gameObject.GetComponent<InventoryManager>();
                if (inventoryManager != null)
                {
                    inventoryManager.enabled = false;
                }
                Transform transform = gameObject.transform.Find("Inventory Canvas");
                if (transform != null)
                {
                    inventoryCanvas = transform.GetComponent<Canvas>();
                    if (inventoryCanvas != null)
                    {
                        inventoryCanvas.gameObject.SetActive(value: false);
                    }
                }
            }
            else
            {
                Debug.LogWarning("Player object not found with tag 'Player'.");
            }
            GameObject gameObject2 = GameObject.FindGameObjectWithTag("Sun");
            dayNightCycle = gameObject2.GetComponent<DayNightCycle>();
            if (dayNightCycle != null)
            {
                dayNightCycle.StopTime();
            }
            GameObject gameObject3 = GameObject.FindGameObjectWithTag("PlayerCamera");
            if (gameObject3 != null)
            {
                cameraController = gameObject3.GetComponent<CameraController>();
                if (cameraController != null)
                {
                    cameraController.SetLookState(state: false);
                }
            }
            IsCinematicActive = true;
            IsPlaying = true;
            StartCoroutine(PlayCinematic());
            if (!string.IsNullOrEmpty(cinematicData.pointA) && !string.IsNullOrEmpty(cinematicData.pointB))
            {
                instantiatedCamera = UnityEngine.Object.Instantiate(cinematicCameraPrefab);
                Transform transform2 = GameObject.Find(cinematicData.pointA)?.transform;
                if (transform2 != null)
                {
                    instantiatedCamera.transform.position = transform2.position;
                    instantiatedCamera.transform.rotation = transform2.rotation;
                }
                else
                {
                    Debug.LogWarning("Point A GameObject not found! Camera will use default position.");
                }
                instantiatedCamera.gameObject.SetActive(value: true);
            }
            else
            {
                Debug.LogWarning("Cinematic points not set properly. Cinematic camera will not be instantiated.");
            }
        }
        else
        {
            Debug.Log("Conditions not met for cinematic sequence.");
        }
    }

    private void DisableAllCameras()
    {
        Camera[] array = UnityEngine.Object.FindObjectsOfType<Camera>(includeInactive: true);
        foreach (Camera camera in array)
        {
            if (camera != instantiatedCamera)
            {
                camera.enabled = false;
                disabledCameras.Add(camera);
            }
        }
        Debug.Log("All non-cinematic cameras disabled.");
    }

    private void EnableAllCameras()
    {
        foreach (Camera disabledCamera in disabledCameras)
        {
            if (disabledCamera != null)
            {
                disabledCamera.enabled = true;
            }
        }
        disabledCameras.Clear();
        Debug.Log("All disabled cameras re-enabled.");
    }

    public bool AreConditionsMet()
    {
        if (IsPlaying)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(cinematicID) && !CanTrackCompletion)
        {
            Debug.LogWarning("CutsceneTracker is unavailable for cinematic: " + cinematicID);
            return false;
        }

        if (HasCompleted)
        {
            Debug.Log("Cinematic '" + cinematicID + "' has already been completed.");
            return false;
        }

        foreach (string item in requiredBoolKeysTrue)
        {
            if (!BoolManager.Instance.GetBool(item))
            {
                Debug.Log("Required bool key '" + item + "' is false.");
                return false;
            }
        }
        foreach (string item2 in requiredBoolKeysFalse)
        {
            if (BoolManager.Instance.GetBool(item2))
            {
                Debug.Log("Required bool key '" + item2 + "' is true.");
                return false;
            }
        }
        return true;
    }

    private IEnumerator PlayCinematic()
    {
        Debug.Log("Starting cinematic fade-in");
        canvas.gameObject.SetActive(value: true);
        canvasGroup.alpha = 1f;
        if (cinematicData.cinematicImage != null)
        {
            cinematicImageHolder.sprite = cinematicData.cinematicImage;
            cinematicImageHolder.gameObject.SetActive(value: true);
            yield return StartCoroutine(FadeImage(cinematicImageHolder, 1f, 1f));
            yield return new WaitForSeconds(0.2f);
        }
        else
        {
            cinematicImageHolder.gameObject.SetActive(value: false);
        }
        for (int i = 0; i < cinematicData.dialoguesAndAudio.Length; i++)
        {
            CinematicDataDialogueAudio dialogueAudio = cinematicData.dialoguesAndAudio[i];
            Debug.Log($"Starting dialogue {i + 1} of {cinematicData.dialoguesAndAudio.Length}");
            if (i < cinematicData.randomTexts.Length && cinematicData.randomTexts[i] != null)
            {
                ShowRandomText(cinematicData.randomTexts[i]);
            }
            else
            {
                Debug.LogWarning($"text for dialogue index {i} is null.");
            }
            bool dialogueFinished = false;
            yield return StartCoroutine(FadeText(dialogueText, textFadeInDuration, 1f));
            yield return StartCoroutine(DisplayDialogue(dialogueAudio.dialogue, dialogueAudio.npcName, dialogueAudio.dialogueAudio, () =>
            {
                dialogueFinished = true;
            }));
            while (!dialogueFinished)
            {
                yield return null;
            }
            Debug.Log($"Audio and dialogue finished for dialogue {i + 1}");
            yield return StartCoroutine(FadeText(dialogueText, textFadeOutDuration, 0f));
            dialogueText.text = string.Empty;
            if (i + 1 < cinematicData.dialoguesAndAudio.Length)
            {
                Debug.Log("Waiting before next dialogue");
                yield return new WaitForSeconds(dialogueDelayDuration);
                yield return StartCoroutine(FadeText(dialogueText, textFadeInDuration, 1f));
            }
        }
        yield return StartCoroutine(ShowChapterText());
        if (cinematicData.cinematicImage != null)
        {
            yield return StartCoroutine(FadeImage(cinematicImageHolder, 1f, 0f));
            cinematicImageHolder.gameObject.SetActive(value: false);
        }
        yield return StartCoroutine(FadeCanvasGroup(canvasGroup, 1f, 0f));
        yield return StartCoroutine(PanCamera());
        yield return new WaitForSeconds(0.6f);
        yield return StartCoroutine(TriggerEventIDs());
    }

    private IEnumerator FadeImage(Image image, float duration, float targetAlpha)
    {
        float startAlpha = image.color.a;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float a = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / duration);
            image.color = new Color(image.color.r, image.color.g, image.color.b, a);
            yield return null;
        }
        image.color = new Color(image.color.r, image.color.g, image.color.b, targetAlpha);
    }

    private IEnumerator DisplayDialogue(string dialogue, string npcName, DialogueAudio dialogueAudio, Action onDialogueComplete)
    {
        if (dialogueText == null)
        {
            Debug.LogError("Dialogue Text is not assigned!");
            yield break;
        }
        dialogueText.text = string.Empty;
        npcName.GetHashCode();
        int letterIndex = 0;
        EventInstance? currentAudioEvent = null;
        for (int i = 0; i < dialogue.Length; i++)
        {
            char c = dialogue[i];
            dialogueText.text += c;
            int num = char.ToLower(c) - 97;
            if (num >= 0 && num < dialogueAudio.fmodSoundEvents.Length && letterIndex % dialogueAudio.frequency == 0)
            {
                if (currentAudioEvent.HasValue)
                {
                    currentAudioEvent.Value.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                }
                EventReference soundEvent = dialogueAudio.fmodSoundEvents[num];
                currentAudioEvent = PlayDialogueSoundEvent(soundEvent);
            }
            letterIndex++;
            yield return new WaitForSeconds(dialogueSpeedFactor);
        }
        yield return new WaitForSeconds(dialogueDelayDuration);
        Debug.Log("Dialogue display complete");
        onDialogueComplete?.Invoke();
    }

    private EventInstance PlayDialogueSoundEvent(EventReference soundEvent)
    {
        EventInstance result = RuntimeManager.CreateInstance(soundEvent);
        GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
        if (gameObject != null)
        {
            result.set3DAttributes(gameObject.transform.To3DAttributes());
        }
        else
        {
            Debug.LogWarning("Listener not found! Sound will not be positioned.");
        }
        result.start();
        return result;
    }

    private IEnumerator ShowChapterText()
    {
        HideRandomText();
        if (string.IsNullOrEmpty(cinematicData.chapterName))
        {
            Debug.Log("Chapter name is null or empty. Skipping chapter text display.");
        }
        else
        {
            chapterText.gameObject.SetActive(value: true);
            chapterText.text = cinematicData.chapterName;
            chapterText.color = new Color(chapterText.color.r, chapterText.color.g, chapterText.color.b, 0f);
            yield return StartCoroutine(FadeText(chapterText, textFadeInDuration, 1f));
            yield return new WaitForSeconds(chapterDisplayDuration);
            yield return StartCoroutine(FadeText(chapterText, textFadeOutDuration, 0f));
        }

        // Always notify the bed to fade out its black screen.
        OnCinematicStarted?.Invoke();
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.SetBackgroundPanelActive(false);
        }
    }

    private void ShowRandomText(string text)
    {
        GameObject gameObject = UnityEngine.Object.Instantiate(cinematicData.randomTextPrefab, canvas.transform);
        TMP_Text component = gameObject.GetComponent<TMP_Text>();
        component.text = text;
        RectTransform component2 = gameObject.GetComponent<RectTransform>();
        int num = 10;
        int num2 = 0;
        bool flag = false;
        Vector2 vector;
        do
        {
            vector = new Vector2(UnityEngine.Random.Range(-300, 300), UnityEngine.Random.Range(-200, 200));
            flag = !IsOverlapping(vector, component2.sizeDelta);
            num2++;
        }
        while (!flag && num2 < num);
        component2.anchoredPosition = vector;
        component2.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-40f, 40f));
        activeRandomTexts.Add(component2);
        StartCoroutine(FadeText(component, 1f, 1f));
        float duration = UnityEngine.Random.Range(randomTextMinDuration, randomTextMaxDuration);
        StartCoroutine(HideRandomTextAfterDelay(gameObject, duration));
    }

    private bool IsOverlapping(Vector2 position, Vector2 size)
    {
        // Remove references to destroyed text objects.
        activeRandomTexts.RemoveAll(text => text == null);

        Rect rect = new Rect(position, size);

        foreach (RectTransform activeRandomText in activeRandomTexts)
        {
            Rect other = new Rect(
                activeRandomText.anchoredPosition,
                activeRandomText.sizeDelta
            );

            if (rect.Overlaps(other))
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerator HideRandomTextAfterDelay(
    GameObject randomTextObject, float duration)
    {
        yield return new WaitForSeconds(duration);

        // The object may have already been destroyed.
        if (randomTextObject == null)
        {
            activeRandomTexts.RemoveAll(text => text == null);
            yield break;
        }

        RectTransform rectTransform =
            randomTextObject.GetComponent<RectTransform>();

        // If it has already been removed, another function
        // is responsible for hiding and destroying it.
        if (!activeRandomTexts.Remove(rectTransform))
        {
            yield break;
        }

        TMP_Text text = randomTextObject.GetComponent<TMP_Text>();

        if (text != null)
        {
            StartCoroutine(FadeText(text, 1f, 0f));
        }

        Destroy(randomTextObject, 1f);
    }

    private void HideRandomText()
    {
        foreach (RectTransform randomText in activeRandomTexts)
        {
            if (randomText == null)
            {
                continue;
            }

            TMP_Text text = randomText.GetComponent<TMP_Text>();

            if (text != null)
            {
                StartCoroutine(FadeText(text, 1f, 0f));
            }

            Destroy(randomText.gameObject, 1f);
        }

        // Discard all previous text references.
        activeRandomTexts.Clear();
    }

    private IEnumerator FadeText(
    TMP_Text text, float duration, float targetAlpha)
    {
        if (text == null)
        {
            yield break;
        }

        float startAlpha = text.color.a;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            // Stop if the text was destroyed during the fade.
            if (text == null)
            {
                yield break;
            }

            elapsedTime += Time.deltaTime;

            float alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                elapsedTime / duration
            );

            text.color = new Color(
                text.color.r,
                text.color.g,
                text.color.b,
                alpha
            );

            yield return null;
        }

        if (text != null)
        {
            text.color = new Color(
                text.color.r,
                text.color.g,
                text.color.b,
                targetAlpha
            );
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup canvasGroup, float duration, float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / duration);
            yield return null;
        }
        canvasGroup.alpha = targetAlpha;
    }

    private IEnumerator PanCamera()
    {
        Debug.Log("Searching for camera points: " + cinematicData.pointA + " and " + cinematicData.pointB);
        Debug.Log("Camera Point A: " + cinematicData.pointA + ", Camera Point B: " + cinematicData.pointB);
        GameObject gameObject = GameObject.Find(cinematicData.pointA);
        GameObject gameObject2 = GameObject.Find(cinematicData.pointB);
        if (gameObject == null)
        {
            Debug.LogError("Camera point A not found: " + cinematicData.pointA);
            yield break;
        }
        if (gameObject2 == null)
        {
            Debug.LogError("Camera point B not found: " + cinematicData.pointB);
            yield break;
        }
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.SetBackgroundPanelActive(false);
        }
        float elapsedTime = 0f;
        Vector3 startPosition = gameObject.transform.position;
        Vector3 endPosition = gameObject2.transform.position;
        Quaternion startRotation = gameObject.transform.rotation;
        Quaternion endRotation = gameObject2.transform.rotation;
        float panDuration = cameraPanDuration;
        while (elapsedTime < panDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / panDuration;
            instantiatedCamera.transform.position = Vector3.Lerp(startPosition, endPosition, t);
            instantiatedCamera.transform.rotation = Quaternion.Slerp(startRotation, endRotation, t);
            yield return null;
        }
        instantiatedCamera.transform.position = endPosition;
        instantiatedCamera.transform.rotation = endRotation;
        StartCoroutine(RemoveCameraAfterDelay());
    }

    private IEnumerator RemoveCameraAfterDelay()
    {
        yield return new WaitForSeconds(cameraRemovalDelay);
        GameObject gameObject = GameObject.FindGameObjectWithTag("PlayerCamera");
        if (gameObject != null)
        {
            CinemachineBrain component = gameObject.GetComponent<CinemachineBrain>();
            if (component != null && instantiatedCamera != null)
            {
                CinemachineVirtualCamera component2 = GameObject.Find("Player Virtual Camera").GetComponent<CinemachineVirtualCamera>();
                CinemachineBlendDefinition cinemachineBlendDefinition = (component.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 1f));
                instantiatedCamera.gameObject.SetActive(value: false);
                component2.gameObject.SetActive(value: true);
                yield return new WaitForSeconds(cinemachineBlendDefinition.m_Time);
                UnityEngine.Object.Destroy(instantiatedCamera.gameObject);
                Debug.Log("Cinematic camera removed.");
            }
            else
            {
                Debug.LogWarning("CinemachineBrain or Cinematic camera is not assigned!");
            }
        }
        else
        {
            Debug.LogWarning("PlayerCamera with tag not found!");
        }
    }

    private IEnumerator TriggerEventIDs()
    {
        yield return new WaitForSeconds(eventIdsDelay);
        foreach (string eventId in cinematicData.eventIds)
        {
            if (!string.IsNullOrEmpty(eventId))
            {
                CinematicEventManager.Instance?.TriggerCinematicEvent(eventId);
            }
        }
        GameObject gameObject = GameObject.FindGameObjectWithTag("Player");
        if (gameObject != null)
        {
            playerMovement = gameObject.GetComponent<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.SetMovementState(state: true);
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
        else
        {
            Debug.LogWarning("Player object not found with tag 'Player'.");
        }
        GameObject gameObject2 = GameObject.FindGameObjectWithTag("PlayerCamera");
        if (gameObject2 != null)
        {
            cameraController = gameObject2.GetComponent<CameraController>();
            if (cameraController != null)
            {
                cameraController.SetLookState(state: true);
            }
        }
        GameObject gameObject3 = GameObject.FindGameObjectWithTag("Sun");
        dayNightCycle = gameObject3.GetComponent<DayNightCycle>();
        if (dayNightCycle != null)
        {
            dayNightCycle.StartTime();
        }
        SettingsManager.Instance.SetCinematicActive(isActive: false);
        canvas.gameObject.SetActive(value: false);
        IsCinematicActive = false;
        IsPlaying = false;

        // Save the completion only once the entire cinematic has finished.
        if (CanTrackCompletion)
        {
            CutsceneTracker.Instance.MarkCutsceneAsCompleted(cinematicID);
            Debug.Log("Cinematic completed: " + cinematicID);
        }

        OnCinematicFinished?.Invoke();
        SaveManager.Instance.SaveGame();
    }
}
