using System;

[Serializable]
public struct DialogueState
{
	public string dialogueID;

	public bool isCompleted;

	public DialogueState(string dialogueID, bool isCompleted)
	{
		this.dialogueID = dialogueID;
		this.isCompleted = isCompleted;
	}
}
