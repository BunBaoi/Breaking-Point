using UnityEngine;

public class ClimbableItem : MonoBehaviour
{
	[Header("Climbing Item Settings")]
	public string climbableTag = "Climbable";

	public bool isClimbable = true;

	private void Start()
	{
		base.gameObject.tag = climbableTag;
	}

	public void EnableClimbing()
	{
		isClimbable = true;
	}

	public void DisableClimbing()
	{
		isClimbable = false;
	}
}
