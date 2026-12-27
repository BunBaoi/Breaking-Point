using UnityEngine;

public class ForBoolManager : MonoBehaviour
{
	public void SetBoolVariable(string boolName)
	{
		if (BoolManager.Instance != null)
		{
			BoolManager.Instance.SetBool(boolName, value: true);
		}
		else
		{
			Debug.LogError("BoolManager.Instance is null.");
		}
	}

	public void SetBoolVariableFalse(string boolName)
	{
		if (BoolManager.Instance != null)
		{
			BoolManager.Instance.SetBool(boolName, value: false);
		}
		else
		{
			Debug.LogError("BoolManager.Instance is null.");
		}
	}

	public void GetBoolVariable(string boolName)
	{
		if (BoolManager.Instance != null)
		{
			bool flag = BoolManager.Instance.GetBool(boolName);
			Debug.Log($"Boolean '{boolName}' value: {flag}");
		}
		else
		{
			Debug.LogError("BoolManager.Instance is null.");
		}
	}
}
