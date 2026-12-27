using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
	[Header("Scene")]
	public string sceneName;

	[Header("Player Location")]
	public SerializableVector3 playerPosition;

	public SerializableQuaternion playerRotation;

	public float cameraXRotation;

	[Header("Other Saved Data")]
	public List<BoolState> boolStates = new List<BoolState>();

	public List<ObjectActiveState> objectActiveStates = new List<ObjectActiveState>();

	public List<DialogueState> dialogueStates = new List<DialogueState>();

	public List<string> inventoryItems = new List<string>();

	public List<string> shownTipIDs = new List<string>();

	[Header("Dropped Items")]
	public List<DroppedItemData> droppedItems = new List<DroppedItemData>();

	[Header("Player Stats")]
	public float oxygen;

	public float energy;

	[Header("Day and Night")]
	public int savedDay;

	public int savedHours;

	public int savedMinutes;

	[Header("Journal Pages")]
	public List<string> journalPageIDs = new List<string>();

	[Header("Cutscenes")]
	public List<string> completedCutsceneIDs = new List<string>();
}
