using System;

[Serializable]
public struct ObjectActiveState
{
	public string objectName;

	public bool isActive;

	public bool isDestroyed;

	public ObjectActiveState(string objectName, bool isActive, bool isDestroyed)
	{
		this.objectName = objectName;
		this.isActive = isActive;
		this.isDestroyed = isDestroyed;
	}
}
