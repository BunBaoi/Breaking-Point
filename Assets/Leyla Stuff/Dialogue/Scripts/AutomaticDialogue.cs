using UnityEngine;

[CreateAssetMenu(fileName = "NewAutomaticDialogue", menuName = "Dialogue/AutomaticDialogue")]
public class AutomaticDialogue : ScriptableObject
{
	[Header("Dialogue Settings")]
	[SerializeField]
	private DialogueTree dialogueTree;

	[SerializeField]
	private float timeBetweenDialogues = 1.5f;

	[SerializeField]
	private bool waitForFullTextBeforeProceeding = true;

	[SerializeField]
	private float additionalPauseAfterText = 1f;

	[Header("Auto Options")]
	[SerializeField]
	private bool autoSelectFirstOption = true;

	[SerializeField]
	private float timeBeforeAutoSelectingOption = 2f;

	public DialogueTree DialogueTree => dialogueTree;

	public float TimeBetweenDialogues => timeBetweenDialogues;

	public bool WaitForFullTextBeforeProceeding => waitForFullTextBeforeProceeding;

	public float AdditionalPauseAfterText => additionalPauseAfterText;

	public bool AutoSelectFirstOption => autoSelectFirstOption;

	public float TimeBeforeAutoSelectingOption => timeBeforeAutoSelectingOption;
}
