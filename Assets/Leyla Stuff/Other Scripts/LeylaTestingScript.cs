using UnityEngine;

public class LeylaTestingScript : MonoBehaviour
{
	[SerializeField]
	private KeyCode key = KeyCode.P;

	[SerializeField]
	private KeyCode key2 = KeyCode.M;

	[SerializeField]
	private KeyCode key3 = KeyCode.V;

	[SerializeField]
	private string boolName = "";

	[SerializeField]
	private TipManager tipManager;

	[SerializeField]
	private int tipNumber;

	[SerializeField]
	private JournalPageAdder journalPageAdder;

	[SerializeField]
	private ObjectivesPage objectivesPage;

	[SerializeField]
	private GameOverMenu gameOverMenu;

	[SerializeField]
	private CinematicSequence cinematicSequence;

	[SerializeField]
	private CallingCompanionMethods callingCompanionMethods;

	[SerializeField]
	private Vector3 teleportPosition;
}
