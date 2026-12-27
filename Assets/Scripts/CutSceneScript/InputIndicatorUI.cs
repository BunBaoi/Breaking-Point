using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InputIndicatorUI : MonoBehaviour
{
	[Header("Input References")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string leftGrabActionName = "LeftGrab";

	[SerializeField]
	private string rightGrabActionName = "RightGrab";

	private InputAction leftGrab;

	private InputAction rightGrab;

	[Header("UI References")]
	[SerializeField]
	private Image leftHandIndicator;

	[SerializeField]
	private Image rightHandIndicator;

	[Header("UI Settings")]
	[SerializeField]
	private float fadeInSpeed = 5f;

	[SerializeField]
	private float fadeOutSpeed = 3f;

	[SerializeField]
	private Color activeColor = Color.white;

	[SerializeField]
	private Vector2 indicatorSize = new Vector2(64f, 64f);

	private bool leftActive;

	private bool rightActive;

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
		if (leftHandIndicator == null || rightHandIndicator == null)
		{
			Debug.LogWarning("Input indicators not assigned in inspector. Creating dynamic indicators.");
			CreateDynamicIndicators();
		}
		SetupIndicators();
		SetupInputActions();
	}

	private void CreateDynamicIndicators()
	{
		Canvas canvas = Object.FindObjectOfType<Canvas>();
		if (canvas == null)
		{
			GameObject obj = new GameObject("InputIndicatorCanvas");
			canvas = obj.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			obj.AddComponent<CanvasScaler>();
			obj.AddComponent<GraphicRaycaster>();
		}
		if (leftHandIndicator == null)
		{
			GameObject gameObject = new GameObject("LeftHandIndicator");
			gameObject.transform.SetParent(canvas.transform, worldPositionStays: false);
			leftHandIndicator = gameObject.AddComponent<Image>();
			RectTransform component = leftHandIndicator.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(0f, 0.5f);
			component.anchorMax = new Vector2(0f, 0.5f);
			component.pivot = new Vector2(0f, 0.5f);
			component.anchoredPosition = new Vector2(20f, 0f);
			component.sizeDelta = indicatorSize;
		}
		if (rightHandIndicator == null)
		{
			GameObject gameObject2 = new GameObject("RightHandIndicator");
			gameObject2.transform.SetParent(canvas.transform, worldPositionStays: false);
			rightHandIndicator = gameObject2.AddComponent<Image>();
			RectTransform component2 = rightHandIndicator.GetComponent<RectTransform>();
			component2.anchorMin = new Vector2(1f, 0.5f);
			component2.anchorMax = new Vector2(1f, 0.5f);
			component2.pivot = new Vector2(1f, 0.5f);
			component2.anchoredPosition = new Vector2(-20f, 0f);
			component2.sizeDelta = indicatorSize;
		}
	}

	private void SetupIndicators()
	{
		if (leftHandIndicator != null)
		{
			Color color = activeColor;
			color.a = 0f;
			leftHandIndicator.color = color;
		}
		if (rightHandIndicator != null)
		{
			Color color2 = activeColor;
			color2.a = 0f;
			rightHandIndicator.color = color2;
		}
	}

	private void SetupInputActions()
	{
		leftGrab = inputActions.FindAction(leftGrabActionName);
		rightGrab = inputActions.FindAction(rightGrabActionName);
		if (leftGrab != null)
		{
			leftGrab.Enable();
		}
		if (rightGrab != null)
		{
			rightGrab.Enable();
		}
		if (leftGrab != null)
		{
			leftGrab.performed += (InputAction.CallbackContext _) =>
			{
				leftActive = true;
			};
			leftGrab.canceled += (InputAction.CallbackContext _) =>
			{
				leftActive = false;
			};
		}
		if (rightGrab != null)
		{
			rightGrab.performed += (InputAction.CallbackContext _) =>
			{
				rightActive = true;
			};
			rightGrab.canceled += (InputAction.CallbackContext _) =>
			{
				rightActive = false;
			};
		}
	}

	private void Update()
	{
		UpdateIndicator(leftHandIndicator, leftActive);
		UpdateIndicator(rightHandIndicator, rightActive);
	}

	private void UpdateIndicator(Image indicator, bool active)
	{
		if (!(indicator == null))
		{
			Color color = indicator.color;
			if (active)
			{
				color.a = Mathf.Min(1f, color.a + Time.deltaTime * fadeInSpeed);
			}
			else
			{
				color.a = Mathf.Max(0f, color.a - Time.deltaTime * fadeOutSpeed);
			}
			indicator.color = color;
		}
	}

	private void OnEnable()
	{
		SetupInputActions();
	}

	private void OnDisable()
	{
		if (leftGrab != null)
		{
			leftGrab.Disable();
			leftGrab.performed -= (InputAction.CallbackContext _) =>
			{
				leftActive = true;
			};
			leftGrab.canceled -= (InputAction.CallbackContext _) =>
			{
				leftActive = false;
			};
		}
		if (rightGrab != null)
		{
			rightGrab.Disable();
			rightGrab.performed -= (InputAction.CallbackContext _) =>
			{
				rightActive = true;
			};
			rightGrab.canceled -= (InputAction.CallbackContext _) =>
			{
				rightActive = false;
			};
		}
	}

	public void SetIndicatorSprites(Sprite leftSprite, Sprite rightSprite)
	{
		if (leftHandIndicator != null && leftSprite != null)
		{
			leftHandIndicator.sprite = leftSprite;
		}
		if (rightHandIndicator != null && rightSprite != null)
		{
			rightHandIndicator.sprite = rightSprite;
		}
	}
}
