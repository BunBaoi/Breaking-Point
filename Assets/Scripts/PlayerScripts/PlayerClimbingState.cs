using UnityEngine;

public class PlayerClimbingState : MonoBehaviour
{
	[Header("Climbing References")]
	public ClimbingController climbingController;

	public PlayerMovement playerMovement;

	[Header("Climbing Input")]
	public KeyCode leftGrabKey = KeyCode.Mouse0;

	public KeyCode rightGrabKey = KeyCode.Mouse1;

	[Header("Climbing State")]
	private bool isClimbing;

	public bool canClimb = true;

	private void Start()
	{
		if (climbingController == null)
		{
			climbingController = GetComponent<ClimbingController>();
		}
		if (playerMovement == null)
		{
			playerMovement = GetComponent<PlayerMovement>();
		}
	}

	private void Update()
	{
		if (canClimb)
		{
			HandleClimbingInput();
			UpdateClimbingState();
		}
		else if (isClimbing)
		{
			ExitClimbingState();
		}
	}

	private void HandleClimbingInput()
	{
		if (Input.GetKeyDown(leftGrabKey))
		{
			if (climbingController.TryGrab(isLeftHand: true, "Climbable"))
			{
				isClimbing = true;
			}
		}
		else if (Input.GetKeyUp(leftGrabKey))
		{
			climbingController.Release(isLeftHand: true);
		}
		if (Input.GetKeyDown(rightGrabKey))
		{
			if (climbingController.TryGrab(isLeftHand: false, "Climbable"))
			{
				isClimbing = true;
			}
		}
		else if (Input.GetKeyUp(rightGrabKey))
		{
			climbingController.Release(isLeftHand: false);
		}
	}

	private void UpdateClimbingState()
	{
		if (isClimbing)
		{
			playerMovement.enabled = false;
			if (climbingController.IsHolding())
			{
				climbingController.HandleClimbingMovement();
				climbingController.UpdateHandPositions();
			}
			else
			{
				ExitClimbingState();
			}
		}
	}

	public void ExitClimbingState()
	{
		isClimbing = false;
		climbingController.ResetClimbingState();
		playerMovement.enabled = true;
	}

	public void DisableClimbing()
	{
		canClimb = false;
		ExitClimbingState();
	}

	public void EnableClimbing()
	{
		canClimb = true;
	}
}
