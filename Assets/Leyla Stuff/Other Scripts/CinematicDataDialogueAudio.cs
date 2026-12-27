using System;
using UnityEngine;

[Serializable]
public class CinematicDataDialogueAudio
{
	[TextArea]
	public string dialogue;

	public string npcName;

	public DialogueAudio dialogueAudio;
}
