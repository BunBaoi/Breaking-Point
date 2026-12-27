using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class QTEvent : MonoBehaviour
{
	public static UICharInfo instance;

	[Header("UI")]
	public GameObject UIDisplayKey;

	public TMP_Text KeyText;

	public Button _Button;

	[Header("Event Actions")]
	public UnityEvent OnStart;

	public KeyCode _Key;

	public UI_ReloadButton[] KeyTextBox;

	public PlayerStats playerStats;

	public int WaitingKeyLoad;

	public int CorrectKeyCounter;

	[Header("QTE Timer")]
	public float CountDownTimer;
}
