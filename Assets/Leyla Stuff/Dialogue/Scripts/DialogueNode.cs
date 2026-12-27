using System;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

[Serializable]
public class DialogueNode
{
	[TextArea]
	public string dialogueText;

	public DialogueAudio dialogueAudio;

	public List<string> eventIds = new List<string>();

	public List<DialogueOption> options;

	public string npcName;

	public string npcTag;

	public bool useDialogueAudio = true;

	[HideInInspector]
	public EventReference fmodSoundEvent;
}
