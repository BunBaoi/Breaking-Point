using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class GamepadCursor : MonoBehaviour
{
	public Image virtualMouseUIImage;

	private VirtualMouseInput virtualMouseInput;

	public InputActionReference stickAction;

	private void Awake()
	{
		virtualMouseInput = GetComponent<VirtualMouseInput>();
	}

	private void LateUpdate()
	{
		if (Cursor.visible && Cursor.lockState != CursorLockMode.Locked)
		{
			Vector2 value = virtualMouseInput.virtualMouse.position.value;
			value.x = Mathf.Clamp(value.x, 0f, Screen.width);
			value.y = Mathf.Clamp(value.y, 0f, Screen.height);
			InputState.Change(virtualMouseInput.virtualMouse.position, value);
		}
	}

	private void Update()
	{
		if (!(KeyBindingManager.Instance != null))
		{
			return;
		}
		bool flag = KeyBindingManager.Instance.IsUsingController();
		bool flag2 = Cursor.lockState != CursorLockMode.Locked;
		bool flag3 = flag & flag2;
		virtualMouseUIImage.gameObject.SetActive(flag3);
		Debug.Log($"IsUsingController: {flag}, Cursor.visible: {Cursor.visible}, Cursor.lockState: {Cursor.lockState}");
		Debug.Log("Virtual mouse image " + (flag3 ? "shown" : "hidden") + ".");
		if (virtualMouseInput != null)
		{
			_ = virtualMouseInput.stickAction;
			if (flag3 && !virtualMouseInput.stickAction.action.enabled)
			{
				virtualMouseInput.stickAction.action.Enable();
				Debug.Log("VirtualMouseInput moveAction enabled.");
			}
			else if (!flag3 && virtualMouseInput.stickAction.action.enabled)
			{
				virtualMouseInput.stickAction.action.Disable();
				Debug.Log("VirtualMouseInput moveAction disabled.");
			}
		}
	}
}
