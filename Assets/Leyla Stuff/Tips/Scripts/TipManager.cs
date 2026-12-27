using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

public class TipManager : MonoBehaviour
{
	public static TipManager Instance;

	[Header("Tip UI Setup")]
	[SerializeField]
	private GameObject tipPanel;

	[SerializeField]
	private GameObject videoPanel;

	[SerializeField]
	private GameObject textPanel;

	[SerializeField]
	private RawImage videoDisplay;

	[SerializeField]
	private TextMeshProUGUI tipText;

	[SerializeField]
	private VideoPlayer videoPlayer;

	[SerializeField]
	private InputActionAsset inputActions;

	[Header("Tip Data")]
	[SerializeField]
	private Tip[] tips;

	[SerializeField]
	private float expansionSpeed = 5f;

	[SerializeField]
	private float videoScaleSpeed = 5f;

	private List<string> shownTipIDs = new List<string>();

	[Header("Panel Dimensions")]
	[SerializeField]
	private Vector3 textPanelScale = new Vector3(1f, 1f, 1f);

	[SerializeField]
	private Vector3 videoPanelScale = new Vector3(1f, 1f, 1f);

	private Queue<int> tipQueue = new Queue<int>();

	private bool isDisplaying;

	private Vector3 targetVideoScale;

	private Vector3 targetTextScale;

	private int currentTipIndex = -1;

	[SerializeField]
	private string[] previousKeybinds;

	private void Awake()
	{
		targetVideoScale = videoPanelScale;
		targetTextScale = textPanelScale;
		if (Instance == null)
		{
			Instance = this;
		}
	}

	private void Start()
	{
		tipPanel.SetActive(value: false);
		videoPanel.transform.localScale = Vector3.zero;
		textPanel.transform.localScale = Vector3.zero;
	}

	private void Update()
	{
		if (!isDisplaying || currentTipIndex < 0 || currentTipIndex >= tips.Length)
		{
			return;
		}
		Tip tip = tips[currentTipIndex];
		if (previousKeybinds == null || previousKeybinds.Length != tip.selectedActions.Length)
		{
			previousKeybinds = new string[tip.selectedActions.Length];
		}
		bool flag = false;
		for (int i = 0; i < tip.selectedActions.Length; i++)
		{
			string keyBindForAction = GetKeyBindForAction(tip.selectedActions[i]);
			if (previousKeybinds[i] != keyBindForAction)
			{
				previousKeybinds[i] = keyBindForAction;
				flag = true;
			}
		}
		if (!flag)
		{
			return;
		}
		GameObject gameObject = textPanel.transform.Find("IconParent").gameObject;
		foreach (Transform item in gameObject.transform)
		{
			Object.Destroy(item.gameObject);
		}
		string text = tip.tipText;
		for (int j = 0; j < tip.selectedActions.Length; j++)
		{
			string text2 = $"<action{j}>";
			string text3 = $"<actionname{j}>";
			if (text.Contains(text2))
			{
				text = text.Replace(text2, " ");
				GameObject gameObject2 = new GameObject($"Icon_{j}");
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				tip.UpdateSprite(gameObject2, tip.selectedActions[j]);
			}
			if (text.Contains(text3))
			{
				string text4 = previousKeybinds[j];
				string text5 = ColorUtility.ToHtmlStringRGB(tip.actionColors[j]);
				text = text.Replace(text3, "<color=#" + text5 + ">" + text4 + "</color>");
			}
		}
		tipText.text = text;
	}

	public void ShowTip(int tipIndex)
	{
		if (SettingsManager.showTipsEnabled && !shownTipIDs.Contains(tips[tipIndex].tipID) && tipIndex >= 0 && tipIndex < tips.Length)
		{
			shownTipIDs.Add(tips[tipIndex].tipID);
			tipQueue.Enqueue(tipIndex);
			if (!isDisplaying)
			{
				StartCoroutine(ProcessTipQueue());
			}
		}
	}

	public List<string> GetShownTipIDs()
	{
		return new List<string>(shownTipIDs);
	}

	public void SetShownTipIDs(List<string> ids)
	{
		shownTipIDs = ids;
	}

	private IEnumerator ProcessTipQueue()
	{
		while (tipQueue.Count > 0)
		{
			int num = (currentTipIndex = tipQueue.Dequeue());
			Tip tip = tips[num];
			isDisplaying = true;
			string text = tip.tipText;
			GameObject gameObject = textPanel.transform.Find("IconParent").gameObject;
			foreach (Transform item in gameObject.transform)
			{
				Object.Destroy(item.gameObject);
			}
			List<GameObject> iconObjects = new List<GameObject>();
			for (int i = 0; i < tip.selectedActions.Length; i++)
			{
				string text2 = $"<action{i}>";
				string text3 = $"<actionname{i}>";
				if (text.Contains(text2))
				{
					text = text.Replace(text2, " ");
					GameObject gameObject2 = new GameObject($"Icon_{i}");
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
					iconObjects.Add(gameObject2);
					tip.UpdateSprite(gameObject2, tip.selectedActions[i]);
				}
				if (text.Contains(text3))
				{
					string keyBindForAction = GetKeyBindForAction(tip.selectedActions[i]);
					string text4 = ColorUtility.ToHtmlStringRGB(tip.actionColors[i]);
					text = text.Replace(text3, "<color=#" + text4 + ">" + keyBindForAction + "</color>");
				}
			}
			tipText.text = text;
			videoPlayer.clip = tip.tipVideo;
			tipPanel.SetActive(value: true);
			Coroutine coroutine = StartCoroutine(AnimateTextPanel(expand: true));
			Coroutine videoAnim = StartCoroutine(AnimateVideoPanel(expand: true));
			yield return coroutine;
			yield return videoAnim;
			videoPlayer.Play();
			yield return new WaitForSeconds((float)videoPlayer.clip.length);
			yield return StartCoroutine(HideTip(iconObjects));
		}
		isDisplaying = false;
		currentTipIndex = -1;
	}

	private string GetKeyBindForAction(string actionName)
	{
		InputAction inputAction = inputActions.FindAction(actionName);
		if (inputAction != null)
		{
			int num = (KeyBindingManager.Instance.IsUsingController() ? 1 : 0);
			if (inputAction.bindings.Count > num)
			{
				string text = inputAction.bindings[num].ToDisplayString();
				{
					foreach (KeyValuePair<string, string> item in new Dictionary<string, string>
					{
						{ "Press", "" },
						{ "Hold", "" },
						{ "LMB", "LMB" },
						{ "RMB", "RMB" },
						{ "Scroll/Y", "Mouse Scroll" },
						{ "Scroll/X", "Mouse Horizontal Scroll" },
						{ "Forward", "MB5" },
						{ "Back", "MB4" },
						{ "dpad/y", "D-Pad Vertical" },
						{ "dpad/x", "D-Pad Horizontal" }
					})
					{
						text = text.Replace(item.Key, item.Value).Trim();
					}
					return text;
				}
			}
		}
		return "Unknown";
	}

	private IEnumerator HideTip(List<GameObject> iconObjects)
	{
		Coroutine coroutine = StartCoroutine(AnimateTextPanel(expand: false));
		Coroutine videoAnim = StartCoroutine(AnimateVideoPanel(expand: false));
		yield return coroutine;
		yield return videoAnim;
		foreach (GameObject iconObject in iconObjects)
		{
			Object.Destroy(iconObject);
		}
		yield return new WaitForSeconds(0.1f);
		tipPanel.SetActive(value: false);
	}

	private IEnumerator AnimateTextPanel(bool expand)
	{
		Transform textTransform = textPanel.transform;
		Vector3 targetScale = (expand ? targetTextScale : Vector3.zero);
		while (Vector3.Distance(textTransform.localScale, targetScale) > 0.01f)
		{
			textTransform.localScale = Vector3.Lerp(textTransform.localScale, targetScale, Time.deltaTime * expansionSpeed);
			yield return null;
		}
		textTransform.localScale = targetScale;
	}

	private IEnumerator AnimateVideoPanel(bool expand)
	{
		Transform videoTransform = videoPanel.transform;
		Vector3 targetScale = (expand ? targetVideoScale : Vector3.zero);
		while (Vector3.Distance(videoTransform.localScale, targetScale) > 0.01f)
		{
			videoTransform.localScale = Vector3.Lerp(videoTransform.localScale, targetScale, Time.deltaTime * videoScaleSpeed);
			yield return null;
		}
		videoTransform.localScale = targetScale;
	}
}
