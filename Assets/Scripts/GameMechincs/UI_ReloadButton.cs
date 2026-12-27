using UnityEngine;

public class UI_ReloadButton : MonoBehaviour
{
	public KeyCode _Key;

	public QTEvent _QTEvent;

	public GameObject qTEventUI;

	private void Start()
	{
		_QTEvent = qTEventUI.GetComponent<QTEvent>();
		base.gameObject.SetActive(!base.gameObject.activeSelf);
	}

	private void Update()
	{
		if (Input.GetKeyDown(_Key))
		{
			TestBench();
			_QTEvent.CorrectKeyCounter++;
		}
	}

	public void TestBench()
	{
		base.gameObject.SetActive(value: false);
	}
}
