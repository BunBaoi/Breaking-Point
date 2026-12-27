using System;

[Serializable]
public struct BoolState
{
	public string key;

	public bool value;

	public BoolState(string key, bool value)
	{
		this.key = key;
		this.value = value;
	}
}
