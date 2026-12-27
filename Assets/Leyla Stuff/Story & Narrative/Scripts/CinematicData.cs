using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CinematicData", menuName = "Cinematic/CinematicData")]
public class CinematicData : ScriptableObject
{
	[Header("Chapter Info")]
	public string chapterName;

	public List<string> eventIds = new List<string>();

	[Header("Dialogue and Audio Events")]
	public CinematicDataDialogueAudio[] dialoguesAndAudio;

	[Header("Random Texts")]
	public string[] randomTexts;

	[Header("Optional Cinematic Image")]
	public Sprite cinematicImage;

	[Header("Camera Points")]
	public string pointA;

	public string pointB;

	[Header("Random Text Prefab")]
	public GameObject randomTextPrefab;
}
