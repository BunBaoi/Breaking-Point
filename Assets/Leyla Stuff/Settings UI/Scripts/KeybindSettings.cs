using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class KeybindSettings : MonoBehaviour
{
	[Header("References")]
	[SerializeField]
	private InputActionAsset inputActions;

	[SerializeField]
	private Transform keybindListParent;

	[SerializeField]
	private GameObject keybindPrefab;

	[SerializeField]
	private ScrollRect scrollRect;

	[SerializeField]
	private RectTransform contentRect;

	[SerializeField]
	private TMP_Text warningText;

	private const string KEYBINDS_SAVE_KEY = "PlayerKeybinds";

	private Dictionary<string, InputAction> actionDictionary = new Dictionary<string, InputAction>();

	private InputActionRebindingExtensions.RebindingOperation rebindingOperation;

	private List<Button> instantiatedButtons = new List<Button>();

	private Coroutine notificationMessageCoroutine;

	private Dictionary<string, string> defaultBindings = new Dictionary<string, string>();

	private List<(string actionName, int bindingIndex)> bindingHistory = new List<(string, int)>();

	public static KeybindSettings Instance;

	private TMP_Text previousKeybindText;

	private string originalKeybindText = "";

	private bool isRebindingInProgress;

	public static event Action<string, string> OnKeyBindingsChanged;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			foreach (InputActionMap actionMap in inputActions.actionMaps)
			{
				foreach (InputAction action in actionMap.actions)
				{
					actionDictionary[action.name] = action;
				}
			}
			LoadKeybinds();
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void Start()
	{
		PopulateKeybindList();
	}

	private void Update()
	{
	}

	private void InitialiseDefaultBindings()
	{
		Debug.LogError("default bindings");
		bindingHistory.Clear();
		foreach (KeyValuePair<string, InputAction> item in actionDictionary)
		{
			InputAction value = item.Value;
			for (int i = 0; i < value.bindings.Count; i++)
			{
				string value2 = InputControlPath.ToHumanReadableString(value.bindings[i].effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
				string key = item.Key;
				defaultBindings[key] = value2;
				bindingHistory.Add((key, i));
			}
		}
	}

	private void PopulateKeybindList()
	{
		if (inputActions == null)
		{
			Debug.LogError("InputActions not assigned in KeybindManager!");
			return;
		}
		foreach (Transform item in keybindListParent)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		instantiatedButtons.Clear();
		actionDictionary.Clear();
		foreach (InputActionMap actionMap in inputActions.actionMaps)
		{
			foreach (InputAction action in actionMap.actions)
			{
				if (action.bindings.Count > 0)
				{
					actionDictionary[action.name] = action;
					CreateKeybindEntry(action);
				}
			}
		}
		LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
		scrollRect.verticalNormalizedPosition = 1f;
	}

	private void CreateKeybindEntry(InputAction action)
	{
		foreach (InputBinding binding in action.bindings)
		{
			if (binding.path.Contains("Mouse") && (binding.path.Contains("delta") || binding.path.Contains("scroll/y") || binding.path.Contains("scroll/x")))
			{
				Debug.Log("Skipping action '" + action.name + "' due to Mouse movement or scrolling binding.");
				return;
			}
			if (binding.path.Contains("anyKey"))
			{
				Debug.Log("Skipping action '" + action.name + "' due to Any Key Press binding.");
				return;
			}
		}
		if (action.actionMap.name == "QTE")
		{
			Debug.Log("Skipping action '" + action.name + "' because it's in the 'QTE' action map.");
			return;
		}
		if (action.actionMap.name == "Main Menu")
		{
			Debug.Log("Skipping action '" + action.name + "' because it's in the 'Main Menu' action map.");
			return;
		}
		if (action.actionMap.name == "UI")
		{
			Debug.Log("Skipping action '" + action.name + "' because it's in the 'UI' action map.");
			return;
		}
		if (action.bindings.Count > 1 && action.bindings[0].isComposite)
		{
			string[] array = new string[4] { "Move Forward", "Move Backward", "Move Left", "Move Right" };
			for (int i = 0; i < 4; i++)
			{
				GameObject obj = UnityEngine.Object.Instantiate(keybindPrefab, keybindListParent);
				TMP_Text tMP_Text = obj.transform.Find("ActionLabel")?.GetComponent<TMP_Text>();
				Button button = obj.transform.Find("KeybindButtonKeyboard")?.GetComponent<Button>();
				TMP_Text compositeKeybindTextKeyboard = button?.GetComponentInChildren<TMP_Text>();
				Button button2 = obj.transform.Find("KeybindButtonController")?.GetComponent<Button>();
				TMP_Text compositeKeybindTextController = button2?.GetComponentInChildren<TMP_Text>();
				if (tMP_Text == null || button == null || compositeKeybindTextKeyboard == null || button2 == null || compositeKeybindTextController == null)
				{
					Debug.LogError("Missing components in KeybindPrefab! Check structure.");
					break;
				}
				tMP_Text.text = array[i];
				int keyboardIndex = i + 1;
				if (keyboardIndex < action.bindings.Count && action.bindings[keyboardIndex].path.Contains("Keyboard"))
				{
					compositeKeybindTextKeyboard.text = action.bindings[keyboardIndex].ToDisplayString().Replace("Hold", "").Replace("Press", "")
						.Replace("LMB", "LMB")
						.Replace("RMB", "RMB")
						.Replace("Forward", "MB5")
						.Replace("Back", "MB4")
						.Replace("MMB", "MMB")
						.Replace("Scroll/Y", "Mouse Scroll")
						.Replace("LB", "Left Bumper")
						.Replace("RB", "Right Bumper")
						.Replace("LT", "Left Trigger")
						.Replace("RT", "Right Trigger")
						.Replace("LS/Up", "Left Stick Up")
						.Replace("LS/Down", "Left Stick Down")
						.Replace("LS/Left", "Left Stick Left")
						.Replace("LS/Right", "Left Stick Right")
						.Replace("RS/Up", "Right Stick Up")
						.Replace("RS/Down", "Right Stick Down")
						.Replace("RS/Left", "Right Stick Left")
						.Replace("RS/Right", "Right Stick Right")
						.Replace("D-Pad/Up", "D-Pad Up")
						.Replace("D-Pad/Down", "D-Pad Down")
						.Replace("D-Pad/Left", "D-Pad Left")
						.Replace("D-Pad/Right", "D-Pad Right")
						.Replace("Menu", "Start");
					button.onClick.AddListener(() =>
					{
						StartRebinding(action, compositeKeybindTextKeyboard, isController: false, keyboardIndex);
					});
					instantiatedButtons.Add(button);
					Debug.Log("Added button: " + button.name);
					button.name = $"{action.name}_{keyboardIndex}_Keyboard";
				}
				int controllerIndex = i + 6;
				if ((controllerIndex < action.bindings.Count && action.bindings[controllerIndex].path.Contains("Controller")) || action.bindings[controllerIndex].path.Contains("Gamepad"))
				{
					compositeKeybindTextController.text = action.bindings[controllerIndex].ToDisplayString().Replace("Hold", "").Replace("LMB", "LMB")
						.Replace("RMB", "RMB")
						.Replace("Forward", "MB5")
						.Replace("Back", "MB4")
						.Replace("MMB", "MMB")
						.Replace("Scroll/Y", "Mouse Scroll")
						.Replace("LB", "Left Bumper")
						.Replace("RB", "Right Bumper")
						.Replace("LT", "Left Trigger")
						.Replace("RT", "Right Trigger")
						.Replace("LS/Up", "Left Stick Up")
						.Replace("LS/Down", "Left Stick Down")
						.Replace("LS/Left", "Left Stick Left")
						.Replace("LS/Right", "Left Stick Right")
						.Replace("RS/Up", "Right Stick Up")
						.Replace("RS/Down", "Right Stick Down")
						.Replace("RS/Left", "Right Stick Left")
						.Replace("RS/Right", "Right Stick Right")
						.Replace("D-Pad/Up", "D-Pad Up")
						.Replace("D-Pad/Down", "D-Pad Down")
						.Replace("D-Pad/Left", "D-Pad Left")
						.Replace("D-Pad/Right", "D-Pad Right")
						.Replace("Menu", "Start");
					button2.onClick.AddListener(() =>
					{
						StartRebinding(action, compositeKeybindTextController, isController: true, controllerIndex);
					});
					string text = action.bindings[1].ToDisplayString();
					if (text.Split(new string[1] { "Press" }, StringSplitOptions.None).Length - 1 > 0 && text.StartsWith("Press"))
					{
						text = text.Replace("Press", "").TrimStart().Replace("Hold", "")
							.Replace("LMB", "LMB")
							.Replace("RMB", "RMB")
							.Replace("Forward", "MB5")
							.Replace("Back", "MB4")
							.Replace("MMB", "MMB")
							.Replace("Scroll/Y", "Mouse Scroll")
							.Replace("LB", "Left Bumper")
							.Replace("RB", "Right Bumper")
							.Replace("LT", "Left Trigger")
							.Replace("RT", "Right Trigger")
							.Replace("LS/Up", "Left Stick Up")
							.Replace("LS/Down", "Left Stick Down")
							.Replace("LS/Left", "Left Stick Left")
							.Replace("LS/Right", "Left Stick Right")
							.Replace("RS/Up", "Right Stick Up")
							.Replace("RS/Down", "Right Stick Down")
							.Replace("RS/Left", "Right Stick Left")
							.Replace("RS/Right", "Right Stick Right")
							.Replace("D-Pad/Up", "D-Pad Up")
							.Replace("D-Pad/Down", "D-Pad Down")
							.Replace("D-Pad/Left", "D-Pad Left")
							.Replace("D-Pad/Right", "D-Pad Right")
							.Replace("Menu", "Start");
						compositeKeybindTextController.text = text;
						Debug.Log("trimmed press");
					}
					instantiatedButtons.Add(button2);
					Debug.Log("Added button: " + button2.name);
					button2.name = $"{action.name}_{controllerIndex}_Controller";
				}
			}
			return;
		}
		GameObject obj2 = UnityEngine.Object.Instantiate(keybindPrefab, keybindListParent);
		TMP_Text tMP_Text2 = obj2.transform.Find("ActionLabel")?.GetComponent<TMP_Text>();
		Button button3 = obj2.transform.Find("KeybindButtonKeyboard")?.GetComponent<Button>();
		TMP_Text keybindTextKeyboard = button3?.GetComponentInChildren<TMP_Text>();
		Button button4 = obj2.transform.Find("KeybindButtonController")?.GetComponent<Button>();
		TMP_Text keybindTextController = button4?.GetComponentInChildren<TMP_Text>();
		if (tMP_Text2 == null || button3 == null || keybindTextKeyboard == null || button4 == null || keybindTextController == null)
		{
			Debug.LogError("Missing components in KeybindPrefab! Check structure.");
			return;
		}
		tMP_Text2.text = action.name;
		if (action.bindings.Count > 0)
		{
			keybindTextKeyboard.text = action.bindings[0].ToDisplayString().Replace("Hold", "").Replace("Press", "")
				.Replace("LMB", "LMB")
				.Replace("RMB", "RMB")
				.Replace("Forward", "MB5")
				.Replace("Back", "MB4")
				.Replace("MMB", "MMB")
				.Replace("Scroll/Y", "Mouse Scroll")
				.Replace("LB", "Left Bumper")
				.Replace("RB", "Right Bumper")
				.Replace("LT", "Left Trigger")
				.Replace("RT", "Right Trigger")
				.Replace("LS/Up", "Left Stick Up")
				.Replace("LS/Down", "Left Stick Down")
				.Replace("LS/Left", "Left Stick Left")
				.Replace("LS/Right", "Left Stick Right")
				.Replace("RS/Up", "Right Stick Up")
				.Replace("RS/Down", "Right Stick Down")
				.Replace("RS/Left", "Right Stick Left")
				.Replace("RS/Right", "Right Stick Right")
				.Replace("D-Pad/Up", "D-Pad Up")
				.Replace("D-Pad/Down", "D-Pad Down")
				.Replace("D-Pad/Left", "D-Pad Left")
				.Replace("D-Pad/Right", "D-Pad Right")
				.Replace("Menu", "Start");
			button3.onClick.AddListener(() =>
			{
				StartRebinding(action, keybindTextKeyboard, isController: false, 0);
			});
			instantiatedButtons.Add(button3);
			Debug.Log("Added button: " + button3.name);
			button3.name = action.name + "_Keyboard";
		}
		if (action.bindings.Count > 1)
		{
			keybindTextController.text = action.bindings[1].ToDisplayString().Replace("Hold", "").Replace("LMB", "LMB")
				.Replace("RMB", "RMB")
				.Replace("Forward", "MB5")
				.Replace("Back", "MB4")
				.Replace("MMB", "MMB")
				.Replace("Scroll/Y", "Mouse Scroll")
				.Replace("LB", "Left Bumper")
				.Replace("RB", "Right Bumper")
				.Replace("LT", "Left Trigger")
				.Replace("RT", "Right Trigger")
				.Replace("LS/Up", "Left Stick Up")
				.Replace("LS/Down", "Left Stick Down")
				.Replace("LS/Left", "Left Stick Left")
				.Replace("LS/Right", "Left Stick Right")
				.Replace("RS/Up", "Right Stick Up")
				.Replace("RS/Down", "Right Stick Down")
				.Replace("RS/Left", "Right Stick Left")
				.Replace("RS/Right", "Right Stick Right")
				.Replace("D-Pad/Up", "D-Pad Up")
				.Replace("D-Pad/Down", "D-Pad Down")
				.Replace("D-Pad/Left", "D-Pad Left")
				.Replace("D-Pad/Right", "D-Pad Right")
				.Replace("Menu", "Start");
			button4.onClick.AddListener(() =>
			{
				StartRebinding(action, keybindTextController, isController: true, 1);
			});
			string text2 = action.bindings[1].ToDisplayString();
			if (text2.Split(new string[1] { "Press" }, StringSplitOptions.None).Length - 1 > 0 && text2.StartsWith("Press"))
			{
				text2 = text2.Replace("Press", "").TrimStart().Replace("Hold", "")
					.Replace("LMB", "LMB")
					.Replace("RMB", "RMB")
					.Replace("Forward", "MB5")
					.Replace("Back", "MB4")
					.Replace("MMB", "MMB")
					.Replace("Scroll/Y", "Mouse Scroll")
					.Replace("LB", "Left Bumper")
					.Replace("RB", "Right Bumper")
					.Replace("LT", "Left Trigger")
					.Replace("RT", "Right Trigger")
					.Replace("LS/Up", "Left Stick Up")
					.Replace("LS/Down", "Left Stick Down")
					.Replace("LS/Left", "Left Stick Left")
					.Replace("LS/Right", "Left Stick Right")
					.Replace("RS/Up", "Right Stick Up")
					.Replace("RS/Down", "Right Stick Down")
					.Replace("RS/Left", "Right Stick Left")
					.Replace("RS/Right", "Right Stick Right")
					.Replace("D-Pad/Up", "D-Pad Up")
					.Replace("D-Pad/Down", "D-Pad Down")
					.Replace("D-Pad/Left", "D-Pad Left")
					.Replace("D-Pad/Right", "D-Pad Right")
					.Replace("Menu", "Start");
				keybindTextController.text = text2;
				Debug.Log("trimmed press");
			}
			instantiatedButtons.Add(button4);
			Debug.Log("Added button: " + button3.name);
			button4.name = action.name + "_Controller";
		}
	}

	private void StartRebinding(InputAction action, TMP_Text keybindText, bool isController, int bindingIndex)
	{
		warningText.text = "";
		Debug.Log("Before Rebinding:");
		foreach (KeyValuePair<string, InputAction> item in actionDictionary)
		{
			Debug.Log("Action Name: " + item.Key + ", Bindings: " + string.Join(", ", item.Value.bindings.Select((InputBinding b) => b.ToDisplayString())));
		}
		if (rebindingOperation != null)
		{
			rebindingOperation.Cancel();
			rebindingOperation.Dispose();
		}
		originalKeybindText = keybindText.text;
		previousKeybindText = keybindText;
		action.Disable();
		keybindText.text = "...";
		int index = bindingIndex;
		string previousBinding = action.bindings[index].ToDisplayString();
		string bindingGroup = action.bindings[index].groups;
		Button currentButton = keybindText.GetComponentInParent<Button>();
		if (currentButton != null)
		{
			currentButton.interactable = false;
		}
		isRebindingInProgress = true;
		rebindingOperation = action.PerformInteractiveRebinding(index).WithControlsExcluding("Mouse/delta").WithControlsExcluding("Mouse/scroll/y")
			.WithControlsExcluding("Mouse/scroll/x")
			.WithControlsExcluding("Mouse/scroll/up")
			.WithControlsExcluding("Mouse/scroll/down")
			.WithControlsExcluding("Mouse/scroll/right")
			.WithControlsExcluding("Mouse/scroll/left")
			.WithControlsExcluding("Gamepad/leftStick/x")
			.WithControlsExcluding("Gamepad/leftStick/y")
			.WithControlsExcluding("XInputController/leftStick/x")
			.WithControlsExcluding("XInputController/leftStick/y")
			.WithControlsExcluding("<Gamepad>/leftStick/x")
			.WithControlsExcluding("<Gamepad>/leftStick/y")
			.WithControlsExcluding("<XInputController>/leftStick/x")
			.WithControlsExcluding("<XInputController>/leftStick/y")
			.WithControlsExcluding("Gamepad/rightStick/x")
			.WithControlsExcluding("Gamepad/rightStick/y")
			.WithControlsExcluding("XInputController/rightStick/x")
			.WithControlsExcluding("XInputController/rightStick/y")
			.WithControlsExcluding("<Gamepad>/rightStick/x")
			.WithControlsExcluding("<Gamepad>/rightStick/y")
			.WithControlsExcluding("<XInputController>/rightStick/x")
			.WithControlsExcluding("<XInputController>/rightStick/y")
			.OnMatchWaitForAnother(0.2f)
			.OnComplete((InputActionRebindingExtensions.RebindingOperation operation) =>
			{
				if (isRebindingInProgress)
				{
					string text = operation.selectedControl.displayName.Replace("Press ", "").Replace("Hold", "").Trim();
					Debug.Log("Keybinding changed to: " + text);
					bool flag = false;
					for (int i = 0; i < action.bindings.Count; i++)
					{
						if (i != index && action.bindings[i].groups == bindingGroup)
						{
							string text2 = action.bindings[i].ToDisplayString().Replace("Press ", "").Replace("Hold", "")
								.Trim();
							if (text == text2)
							{
								Debug.LogWarning($"Conflict detected in the same action: {action.name} (Binding {index} conflicts with {i})");
								flag = true;
								break;
							}
						}
					}
					foreach (InputAction value in actionDictionary.Values)
					{
						if (value != action)
						{
							foreach (InputBinding binding in value.bindings)
							{
								if (binding.groups == bindingGroup)
								{
									string text3 = binding.ToDisplayString().Replace("Press ", "").Replace("Hold", "")
										.Trim();
									if (text != "" && text == text3)
									{
										flag = true;
										break;
									}
									if (text == "" && binding.path == action.bindings[index].path)
									{
										flag = true;
										break;
									}
								}
							}
						}
						if (flag)
						{
							break;
						}
					}
					if (previousBinding != text && text == "Left Click" && isRebindingInProgress)
					{
						Debug.LogWarning("Left Click binding is only allowed if the rebinding was not interrupted.");
						keybindText.text = originalKeybindText;
						action.ApplyBindingOverride(index, previousBinding);
					}
					else
					{
						keybindText.text = ((text != "") ? text : action.bindings[index].ToDisplayString());
					}
					if (flag)
					{
						ShowWarningText("Note: This key is the same as another action. Recommended to have a max of 2 per key!");
					}
					string path = operation.selectedControl.path;
					Debug.Log("Selected Control Path: " + path);
					string deviceType = "Unknown";
					if (path.Contains("Keyboard") || path.Contains("Mouse"))
					{
						deviceType = "Keyboard";
					}
					else if (path.Contains("Gamepad") || path.Contains("XInput"))
					{
						deviceType = "Controller";
					}
					if (path.Contains("buttonNorth"))
					{
						text = "Button North";
					}
					else if (path.Contains("buttonSouth"))
					{
						text = "Button South";
					}
					else if (path.Contains("buttonEast"))
					{
						text = "Button East";
					}
					else if (path.Contains("buttonWest"))
					{
						text = "Button West";
					}
					else if (path.Contains("leftShoulder"))
					{
						text = "Left Shoulder";
					}
					else if (path.Contains("rightShoulder"))
					{
						text = "Right Shoulder";
					}
					else if (path.Contains("leftTrigger"))
					{
						text = "Left Trigger";
					}
					else if (path.Contains("rightTrigger"))
					{
						text = "Right Trigger";
					}
					else if (path.Contains("leftStickPress"))
					{
						text = "Left Stick Press";
					}
					else if (path.Contains("rightStickPress"))
					{
						text = "Right Stick Press";
					}
					else if (path.Contains("select"))
					{
						text = "Select";
					}
					else if (path.Contains("start"))
					{
						text = "Start";
					}
					else if (path.Contains("dpad/up"))
					{
						text = "D-Pad/Up";
					}
					else if (path.Contains("dpad/down"))
					{
						text = "D-Pad/Down";
					}
					else if (path.Contains("dpad/left"))
					{
						text = "D-Pad/Left";
					}
					else if (path.Contains("dpad/right"))
					{
						text = "D-Pad/Right";
					}
					else if (path.Contains("leftStick/up"))
					{
						text = "Left Stick/Up";
					}
					else if (path.Contains("leftStick/down"))
					{
						text = "Left Stick/Down";
					}
					else if (path.Contains("leftStick/left"))
					{
						text = "Left Stick/Left";
					}
					else if (path.Contains("leftStick/right"))
					{
						text = "Left Stick/Right";
					}
					else if (path.Contains("rightStick/up"))
					{
						text = "Right Stick/Up";
					}
					else if (path.Contains("rightStick/down"))
					{
						text = "Right Stick/Down";
					}
					else if (path.Contains("rightStick/left"))
					{
						text = "Right Stick/Left";
					}
					else if (path.Contains("rightStick/right"))
					{
						text = "Right Stick/Right";
					}
					switch (text)
					{
					case "Up":
						keybindText.text = "Up Arrow";
						text = "Up Arrow";
						break;
					case "Down":
						text = "Down Arrow";
						keybindText.text = "Down Arrow";
						break;
					case "Left":
						text = "Left Arrow";
						keybindText.text = "Left Arrow";
						break;
					case "Right":
						text = "Right Arrow";
						keybindText.text = "Right Arrow";
						break;
					}
					bindingHistory.Add((action.name, bindingIndex));
					UnbindLatestInstance(text, action.name, index, deviceType);
					if (text == "Back")
					{
						keybindText.text = "MB4";
					}
					if (text == "Forward")
					{
						keybindText.text = "MB5";
					}
					if (text == "Left Button")
					{
						keybindText.text = "LMB";
					}
					if (text == "Right Button")
					{
						keybindText.text = "RMB";
					}
					if (text == "Middle Button")
					{
						keybindText.text = "MMB";
					}
					if (text == "Scroll/Y")
					{
						keybindText.text = "Mouse Scroll";
					}
					OnKeyBindingsChanged?.Invoke(action.name, text);
					SaveKeybinds();
					Debug.Log("After Rebinding:");
					foreach (KeyValuePair<string, InputAction> item2 in actionDictionary)
					{
						Debug.Log("Action Name: " + item2.Key + ", Bindings: " + string.Join(", ", item2.Value.bindings.Select((InputBinding b) => b.ToDisplayString())));
					}
					isRebindingInProgress = false;
					operation.Dispose();
					action.Enable();
					if (currentButton != null)
					{
						currentButton.interactable = true;
					}
				}
			})
			.OnCancel((InputActionRebindingExtensions.RebindingOperation operation) =>
			{
				if (previousKeybindText != null)
				{
					previousKeybindText.text = originalKeybindText;
				}
				Debug.Log("After Rebinding:");
				foreach (KeyValuePair<string, InputAction> item3 in actionDictionary)
				{
					Debug.Log("Action Name: " + item3.Key + ", Bindings: " + string.Join(", ", item3.Value.bindings.Select((InputBinding b) => b.ToDisplayString())));
				}
				isRebindingInProgress = false;
				operation.Dispose();
				action.Enable();
				if (currentButton != null)
				{
					currentButton.interactable = true;
				}
			})
			.Start();
	}

	private bool IsSkippableAction(InputAction action)
	{
		if (action == null)
		{
			return true;
		}
		foreach (InputBinding binding in action.bindings)
		{
			if (binding.path.Contains("Mouse") && (binding.path.Contains("delta") || binding.path.Contains("scroll/y") || binding.path.Contains("scroll/x")))
			{
				return true;
			}
			if (binding.path.Contains("anyKey"))
			{
				return true;
			}
		}
		if (new string[3] { "QTE", "Main Menu", "UI" }.Contains(action.actionMap.name))
		{
			return true;
		}
		return false;
	}

	private void UnbindLatestInstance(string newKey, string currentActionName, int bindingIndex, string deviceType)
	{
		warningText.text = "";
		if (newKey == "<None>")
		{
			Debug.Log("Skipping unbinding since the new key is <None>");
			return;
		}
		InputAction inputAction = actionDictionary[currentActionName];
		int num = 0;
		for (int i = 0; i < inputAction.bindings.Count; i++)
		{
			InputBinding inputBinding = inputAction.bindings[i];
			bool flag = false;
			if (deviceType == "Keyboard")
			{
				flag = true;
			}
			else if (deviceType == "Controller")
			{
				flag = true;
			}
			if (!((InputControlPath.ToHumanReadableString(inputBinding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice) == newKey) & flag))
			{
				continue;
			}
			num++;
			if (i == bindingIndex || !inputBinding.isPartOfComposite)
			{
				continue;
			}
			ShowWarningText($"[{newKey}] is already bound in [{currentActionName}]! Unbinding [{newKey}] from [{i}] in {currentActionName}.");
			inputAction.ApplyBindingOverride(i, "<None>");
			UpdateKeybindButtonText(currentActionName, i, "<Unbound>", deviceType);
			Debug.Log($"Unbinding {currentActionName} at index {i} because [{newKey}] is already in use in this composite.");
			for (int j = 0; j < bindingHistory.Count; j++)
			{
				if (bindingHistory[j].actionName == currentActionName && bindingHistory[j].bindingIndex == i)
				{
					bindingHistory.RemoveAt(j);
					bindingHistory.Insert(j, (currentActionName, i));
					break;
				}
			}
			return;
		}
		Debug.Log($"Keybinding count for {newKey} in current action {currentActionName}: {num}");
		int num2 = 0;
		foreach (KeyValuePair<string, InputAction> item in actionDictionary)
		{
			InputAction value = item.Value;
			if (IsSkippableAction(value))
			{
				Debug.Log("Skipping " + value.name + " during global unbind check.");
				continue;
			}
			Debug.Log("Checking action: " + value.name);
			for (int k = 0; k < value.bindings.Count; k++)
			{
				InputBinding inputBinding2 = value.bindings[k];
				Debug.Log($"Binding {k}: {inputBinding2.path}");
				bool flag2 = false;
				if (deviceType == "Keyboard")
				{
					flag2 = true;
					Debug.Log("Device matches Keyboard");
				}
				else if (deviceType == "Controller")
				{
					flag2 = true;
					Debug.Log("Device matches Controller");
				}
				else
				{
					Debug.Log($"No match for device type: {deviceType} on binding {k}");
				}
				string text = InputControlPath.ToHumanReadableString(inputBinding2.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
				Debug.Log("Bound Key: " + text + ", New Key: " + newKey);
				if ((text == newKey) & flag2)
				{
					num2++;
					Debug.Log($"Match found. Global Binding Count: {num2}");
				}
				else
				{
					Debug.Log("No match or device mismatch");
				}
			}
		}
		Debug.Log($"Global binding count for {newKey}: {num2}");
		if (num2 <= 2)
		{
			return;
		}
		warningText.text = "";
		Debug.Log("[" + newKey + "] is bound to more than 2 actions globally. Unbinding conflicting instance...");
		for (int l = 0; l < bindingHistory.Count; l++)
		{
			var (text2, num3) = bindingHistory[l];
			if (actionDictionary.ContainsKey(text2))
			{
				InputAction inputAction2 = actionDictionary[text2];
				InputBinding inputBinding3 = inputAction2.bindings[num3];
				string text3 = InputControlPath.ToHumanReadableString(inputBinding3.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
				if (!inputBinding3.groups.Contains(deviceType))
				{
					Debug.Log("Skipping " + text3 + " in " + text2 + " because its binding group does not match " + deviceType + ".");
				}
				else if (!inputBinding3.isPartOfComposite && text3 == newKey && text2 != currentActionName)
				{
					Debug.Log("Checking binding: " + text3 + " with device " + deviceType + ", action: " + text2 + ", binding groups: " + inputAction2.bindings[num3].groups);
					ShowWarningText("Only allowed up to 2 of the same key to be bound to different actions! Unbinding [" + newKey + "] from " + text2 + ".");
					inputAction2.ApplyBindingOverride(num3, "<None>");
					UpdateKeybindButtonText(text2, null, "<Unbound>", deviceType);
					Debug.Log($"Unbinding {text2} at index {num3} to make room for {newKey}.");
					bindingHistory.RemoveAt(l);
					bindingHistory.Insert(l, (text2, num3));
					break;
				}
			}
		}
	}

	private void UpdateKeybindButtonText(string actionName, int? bindingIndex, string newText, string deviceType)
	{
		Debug.Log("Updating button text for action: " + actionName + ", bindingIndex: " + (bindingIndex?.ToString() ?? "None") + ", newText: " + newText);
		foreach (Button instantiatedButton in instantiatedButtons)
		{
			Debug.Log("Checking button: " + instantiatedButton.name);
			if (bindingIndex.HasValue)
			{
				Debug.Log($"Checking for composite binding: {actionName}_{bindingIndex.Value}_");
				if (instantiatedButton.name.StartsWith(actionName) && instantiatedButton.name.Contains($"_{bindingIndex.Value}_{deviceType}"))
				{
					Debug.Log("Found matching button: " + instantiatedButton.name);
					TMP_Text componentInChildren = instantiatedButton.GetComponentInChildren<TMP_Text>();
					if (componentInChildren != null)
					{
						componentInChildren.text = newText;
						Debug.Log("Updated text for " + instantiatedButton.name + " to: " + newText);
					}
					break;
				}
				Debug.Log("No match for composite binding on button: " + instantiatedButton.name);
				continue;
			}
			if (instantiatedButton.name.StartsWith(actionName) && instantiatedButton.name.Contains("_" + deviceType))
			{
				Debug.Log("Found matching button for non-composite: " + instantiatedButton.name);
				TMP_Text componentInChildren2 = instantiatedButton.GetComponentInChildren<TMP_Text>();
				if (componentInChildren2 != null)
				{
					componentInChildren2.text = newText;
					Debug.Log("Updated text for " + instantiatedButton.name + " to: " + newText);
				}
				break;
			}
			Debug.Log("No match for non-composite binding on button: " + instantiatedButton.name);
		}
	}

	public void SaveKeybinds()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (InputAction value2 in actionDictionary.Values)
		{
			for (int i = 0; i < value2.bindings.Count; i++)
			{
				if (!value2.bindings[i].isComposite)
				{
					string text = (string.IsNullOrEmpty(value2.bindings[i].overridePath) ? value2.bindings[i].path : value2.bindings[i].overridePath);
					dictionary[value2.name + i] = text;
					Debug.Log($"Saving: {value2.name} [{i}] = {text}");
				}
			}
		}
		string value = JsonUtility.ToJson(new Serialization<string, string>(dictionary));
		PlayerPrefs.SetString("PlayerKeybinds", value);
		PlayerPrefs.Save();
		Debug.Log("Keybinds saved successfully.");
	}

	private void LoadKeybinds()
	{
		if (PlayerPrefs.HasKey("PlayerKeybinds"))
		{
			Dictionary<string, string> dictionary = JsonUtility.FromJson<Serialization<string, string>>(PlayerPrefs.GetString("PlayerKeybinds")).ToDictionary();
			{
				foreach (InputAction value in actionDictionary.Values)
				{
					for (int i = 0; i < value.bindings.Count; i++)
					{
						if (!value.bindings[i].isComposite)
						{
							if (dictionary.ContainsKey(value.name + i))
							{
								string text = dictionary[value.name + i];
								value.ApplyBindingOverride(i, text);
								Debug.Log($"Loaded: {value.name} [{i}] = {text}");
							}
							else
							{
								Debug.Log($"No saved keybind for {value.name} [{i}]. Keeping default: {value.bindings[i].path}");
							}
						}
					}
				}
				return;
			}
		}
		Debug.Log("No saved keybinds found. Using default bindings.");
	}

	private void ShowWarningText(string message)
	{
		warningText.text = message;
		warningText.gameObject.SetActive(value: true);
		if (notificationMessageCoroutine != null)
		{
			StopCoroutine(notificationMessageCoroutine);
		}
		warningText.gameObject.SetActive(value: true);
		notificationMessageCoroutine = StartCoroutine(HideWarningText());
	}

	private IEnumerator HideWarningText()
	{
		yield return new WaitForSecondsRealtime(3f);
		warningText.text = "";
		warningText.gameObject.SetActive(value: false);
	}

	public void ResetToDefaults()
	{
		foreach (InputAction value in actionDictionary.Values)
		{
			value.RemoveAllBindingOverrides();
		}
		PopulateKeybindList();
		InitialiseDefaultBindings();
	}

	private void UpdateContentSize()
	{
		if (contentRect == null)
		{
			Debug.LogError("Content RectTransform is not assigned!");
			return;
		}
		float height = keybindPrefab.GetComponent<RectTransform>().rect.height;
		float num = 20f;
		int childCount = keybindListParent.childCount;
		contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, (height + num) * (float)childCount);
		scrollRect.verticalNormalizedPosition = 1f;
	}
}
