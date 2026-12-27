using System;
using UnityEngine;

[Serializable]
public struct DroppedItemData
{
	public string objectName;

	public SerializableVector3 position;

	public DroppedItemData(string objectName, Vector3 position)
	{
		this.objectName = objectName;
		this.position = new SerializableVector3(position);
	}
}
