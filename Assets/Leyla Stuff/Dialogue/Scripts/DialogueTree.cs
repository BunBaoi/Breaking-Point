using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewDialogueTree", menuName = "Dialogue/DialogueTree")]
public class DialogueTree : ScriptableObject
{
	public string treeID;

	public List<DialogueNode> dialogueNodes;

	private void OnValidate()
	{
		if (string.IsNullOrEmpty(treeID))
		{
			treeID = Guid.NewGuid().ToString();
		}
	}
}
