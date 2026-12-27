using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

[CreateAssetMenu(fileName = "NewTip", menuName = "Game Tips/Tip")]
public class Tip : ScriptableObject
{
	public string tipID;

	[TextArea(3, 5)]
	public string tipText;

	public VideoClip tipVideo;

	[SerializeField]
	private InputActionAsset inputActions;

	[Tooltip("Array of actions for which the sprites will be displayed.")]
	public string[] selectedActions;

	[Tooltip("Array of colours for the keybinds.")]
	public Color[] actionColors;

	private void OnValidate()
	{
		if (string.IsNullOrEmpty(tipID))
		{
			tipID = Guid.NewGuid().ToString();
		}
	}

	public void UpdateSprite(GameObject iconObject, string actionName)
	{
		if (KeyBindingManager.Instance == null || iconObject == null || inputActions == null)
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
		bool flag = KeyBindingManager.Instance.IsUsingController();
		KeyBinding keybinding = KeyBindingManager.Instance.GetKeybinding(actionName);
		if (keybinding != null)
		{
			Image image = iconObject.GetComponent<Image>();
			if (image == null)
			{
				image = iconObject.AddComponent<Image>();
			}
			image.sprite = (flag ? keybinding.controllerSprite : keybinding.keySprite);
			Animator animator = iconObject.GetComponent<Animator>();
			if (animator == null)
			{
				animator = iconObject.AddComponent<Animator>();
			}
			animator.enabled = true;
			string text = (flag ? "UI/Controller/" : "UI/Keyboard/");
			string sanitisedKeyName2 = KeyBindingManager.Instance.GetSanitisedKeyName(sanitisedKeyName);
			RuntimeAnimatorController runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(text + sanitisedKeyName2);
			if (runtimeAnimatorController != null)
			{
				animator.runtimeAnimatorController = runtimeAnimatorController;
				Debug.Log("Assigned animator '" + sanitisedKeyName2 + "' to " + iconObject.name);
			}
			else
			{
				Debug.LogError("Animator '" + sanitisedKeyName2 + "' not found in " + text);
			}
		}
	}
}
