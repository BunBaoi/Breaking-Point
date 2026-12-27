using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
	[Header("Camera Settings")]
	public float mouseSensitivity = 100f;

	public Transform playerBody;

	[Header("Cinemachine")]
	public CinemachineVirtualCamera virtualCamera;

	[Header("Keybinds")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private string lookName = "Look";

	[SerializeField]
	private bool canLook = true;

	private InputAction lookAction;

	private Vector2 lookInput;

	public float xRotation;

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
	}

	private void Start()
	{
		Cursor.lockState = CursorLockMode.Locked;
		lookAction = inputActions.FindAction(lookName);
		if (lookAction != null)
		{
			lookAction.Enable();
		}
		else
		{
			Debug.LogError("Input action '" + lookName + "' not found in Input Action Asset!");
		}
	}

	private void Update()
	{
		if (canLook)
		{
			HandleLook();
		}
	}

	private void HandleLook()
	{
		if (!(playerBody == null) && !(virtualCamera == null) && lookAction != null)
		{
			mouseSensitivity = SettingsManager.Instance.GetMouseSensitivity();
			lookInput = lookAction.ReadValue<Vector2>();
			float num = lookInput.x * mouseSensitivity * Time.deltaTime;
			float num2 = lookInput.y * mouseSensitivity * Time.deltaTime;
			xRotation -= num2;
			xRotation = Mathf.Clamp(xRotation, -90f, 90f);
			virtualCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
			playerBody.Rotate(Vector3.up * num);
		}
	}

	public void SetLookState(bool state)
	{
		canLook = state;
	}
}
