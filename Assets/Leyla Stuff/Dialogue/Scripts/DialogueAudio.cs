using FMODUnity;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueAudio", menuName = "Dialogue/Dialogue FMOD Audio")]
public class DialogueAudio : ScriptableObject
{
	public string id;

	public EventReference[] fmodSoundEvents;

	[Range(1f, 10f)]
	public int frequency = 1;

	[Range(0f, 5f)]
	public float minPitch;

	[Range(0f, 5f)]
	public float maxPitch = 1f;
}
