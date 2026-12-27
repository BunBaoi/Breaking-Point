using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

public class ItemTutorialController : MonoBehaviour
{
	[Serializable]
	public class TutorialInfo
	{
		public string itemName;

		public GameObject uiContainer;

		public RawImage videoDisplayImage;

		public Image borderImage;

		public VideoPlayer videoPlayer;
	}

	[Header("Tutorial Settings")]
	[SerializeField]
	private TutorialInfo[] tutorials;

	[SerializeField]
	private float tutorialDuration = 20f;

	[Header("Fade Settings")]
	[SerializeField]
	private float fadeInDuration = 0.5f;

	[SerializeField]
	private float fadeOutDuration = 0.5f;

	[Header("Input Settings")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string pickupActionName = "PickUp";

	private InputAction pickupAction;

	private bool[] tutorialsShown;

	private void Awake()
	{
		if (inputActions == null)
		{
			inputActions = Resources.Load<InputActionAsset>("Keybinds/PlayerInputs");
		}
		tutorialsShown = new bool[tutorials.Length];
		TutorialInfo[] array = tutorials;
		foreach (TutorialInfo tutorialInfo in array)
		{
			if (tutorialInfo.uiContainer != null)
			{
				if (tutorialInfo.videoDisplayImage != null)
				{
					Color color = tutorialInfo.videoDisplayImage.color;
					tutorialInfo.videoDisplayImage.color = new Color(color.r, color.g, color.b, 0f);
				}
				if (tutorialInfo.borderImage != null)
				{
					Color color2 = tutorialInfo.borderImage.color;
					tutorialInfo.borderImage.color = new Color(color2.r, color2.g, color2.b, 0f);
				}
				tutorialInfo.uiContainer.SetActive(value: false);
			}
			if (tutorialInfo.videoPlayer != null)
			{
				tutorialInfo.videoPlayer.playOnAwake = false;
			}
		}
	}

	private void Start()
	{
		pickupAction = inputActions.FindAction(pickupActionName);
		if (pickupAction != null)
		{
			pickupAction.performed += OnPickupPerformed;
			pickupAction.Enable();
		}
		else
		{
			Debug.LogError("Input action '" + pickupActionName + "' not found!");
		}
	}

	private void OnDestroy()
	{
		if (pickupAction != null)
		{
			pickupAction.performed -= OnPickupPerformed;
		}
	}

	private void OnPickupPerformed(InputAction.CallbackContext context)
	{
		StartCoroutine(CheckForPickedUpItem());
	}

	private IEnumerator CheckForPickedUpItem()
	{
		yield return null;
		InventoryManager inventoryManager = UnityEngine.Object.FindObjectOfType<InventoryManager>();
		if (!(inventoryManager != null))
		{
			yield break;
		}
		Item equippedItem = inventoryManager.GetEquippedItem();
		if (!(equippedItem != null))
		{
			yield break;
		}
		for (int i = 0; i < tutorials.Length; i++)
		{
			if (equippedItem.name == tutorials[i].itemName && !tutorialsShown[i])
			{
				tutorialsShown[i] = true;
				StartCoroutine(ShowTutorialWithFade(i));
				break;
			}
		}
	}

	private IEnumerator ShowTutorialWithFade(int index)
	{
		TutorialInfo tutorial = tutorials[index];
		if (tutorial.videoPlayer != null && tutorial.videoDisplayImage != null && tutorial.videoPlayer.targetTexture != null)
		{
			tutorial.videoDisplayImage.texture = tutorial.videoPlayer.targetTexture;
		}
		if (tutorial.videoPlayer != null)
		{
			tutorial.videoPlayer.time = 0.0;
			tutorial.videoPlayer.Play();
		}
		if (tutorial.uiContainer != null)
		{
			tutorial.uiContainer.SetActive(value: true);
		}
		yield return StartCoroutine(FadeIn(tutorial));
		yield return new WaitForSeconds(tutorialDuration);
		yield return StartCoroutine(FadeOut(tutorial));
		if (tutorial.videoPlayer != null)
		{
			tutorial.videoPlayer.Stop();
		}
		if (tutorial.uiContainer != null)
		{
			tutorial.uiContainer.SetActive(value: false);
		}
	}

	private IEnumerator FadeIn(TutorialInfo tutorial)
	{
		float elapsedTime = 0f;
		Color videoImageColor = ((tutorial.videoDisplayImage != null) ? tutorial.videoDisplayImage.color : Color.white);
		Color borderColor = ((tutorial.borderImage != null) ? tutorial.borderImage.color : Color.white);
		if (tutorial.videoDisplayImage != null)
		{
			tutorial.videoDisplayImage.color = new Color(videoImageColor.r, videoImageColor.g, videoImageColor.b, 0f);
		}
		if (tutorial.borderImage != null)
		{
			tutorial.borderImage.color = new Color(borderColor.r, borderColor.g, borderColor.b, 0f);
		}
		while (elapsedTime < fadeInDuration)
		{
			elapsedTime += Time.deltaTime;
			float a = Mathf.Clamp01(elapsedTime / fadeInDuration);
			if (tutorial.videoDisplayImage != null)
			{
				tutorial.videoDisplayImage.color = new Color(videoImageColor.r, videoImageColor.g, videoImageColor.b, a);
			}
			if (tutorial.borderImage != null)
			{
				tutorial.borderImage.color = new Color(borderColor.r, borderColor.g, borderColor.b, a);
			}
			yield return null;
		}
		if (tutorial.videoDisplayImage != null)
		{
			tutorial.videoDisplayImage.color = new Color(videoImageColor.r, videoImageColor.g, videoImageColor.b, 1f);
		}
		if (tutorial.borderImage != null)
		{
			tutorial.borderImage.color = new Color(borderColor.r, borderColor.g, borderColor.b, 1f);
		}
	}

	private IEnumerator FadeOut(TutorialInfo tutorial)
	{
		float elapsedTime = 0f;
		Color videoImageColor = ((tutorial.videoDisplayImage != null) ? tutorial.videoDisplayImage.color : Color.white);
		Color borderColor = ((tutorial.borderImage != null) ? tutorial.borderImage.color : Color.white);
		while (elapsedTime < fadeOutDuration)
		{
			elapsedTime += Time.deltaTime;
			float a = 1f - Mathf.Clamp01(elapsedTime / fadeOutDuration);
			if (tutorial.videoDisplayImage != null)
			{
				tutorial.videoDisplayImage.color = new Color(videoImageColor.r, videoImageColor.g, videoImageColor.b, a);
			}
			if (tutorial.borderImage != null)
			{
				tutorial.borderImage.color = new Color(borderColor.r, borderColor.g, borderColor.b, a);
			}
			yield return null;
		}
		if (tutorial.videoDisplayImage != null)
		{
			tutorial.videoDisplayImage.color = new Color(videoImageColor.r, videoImageColor.g, videoImageColor.b, 0f);
		}
		if (tutorial.borderImage != null)
		{
			tutorial.borderImage.color = new Color(borderColor.r, borderColor.g, borderColor.b, 0f);
		}
	}
}
