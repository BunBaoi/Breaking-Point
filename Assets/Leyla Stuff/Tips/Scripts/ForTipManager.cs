using UnityEngine;

public class ForTipManager : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
	}

	public void CallShowTip(int index)
	{
		TipManager.Instance.ShowTip(index);
	}
}
