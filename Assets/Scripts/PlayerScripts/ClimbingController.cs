using UnityEngine;

public class ClimbingController : MonoBehaviour
{
	[Header("Climbing Parameters")]
	public float climbSpeed = 5f;

	public float maxArmReach = 2f;

	public float pullForce = 20f;

	[Header("Hand Transforms")]
	public Transform leftHandTransform;

	public Transform rightHandTransform;

	public Transform cameraTransform;

	[Header("Climbing States")]
	private bool leftHandHolding;

	private bool rightHandHolding;

	private Vector3 leftHandHoldPosition;

	private Vector3 rightHandHoldPosition;

	private Vector3 leftHandOriginalLocalPos;

	private Vector3 rightHandOriginalLocalPos;

	private CharacterController characterController;

	private PlayerMovement playerMovement;

	private void Start()
	{
		characterController = GetComponent<CharacterController>();
		playerMovement = GetComponent<PlayerMovement>();
		leftHandOriginalLocalPos = leftHandTransform.localPosition;
		rightHandOriginalLocalPos = rightHandTransform.localPosition;
	}

	public bool TryGrab(bool isLeftHand, string climbableTag)
	{
		if (Physics.Raycast(isLeftHand ? leftHandTransform.position : rightHandTransform.position, cameraTransform.forward, out var hitInfo, maxArmReach) && hitInfo.collider.CompareTag(climbableTag))
		{
			if (isLeftHand)
			{
				leftHandHolding = true;
				leftHandHoldPosition = hitInfo.point;
			}
			else
			{
				rightHandHolding = true;
				rightHandHoldPosition = hitInfo.point;
			}
			return true;
		}
		return false;
	}

	public void Release(bool isLeftHand)
	{
		if (isLeftHand)
		{
			leftHandHolding = false;
		}
		else
		{
			rightHandHolding = false;
		}
	}

	public bool IsHolding()
	{
		if (!leftHandHolding)
		{
			return rightHandHolding;
		}
		return true;
	}

	public void HandleClimbingMovement()
	{
		float axis = Input.GetAxis("Vertical");
		float axis2 = Input.GetAxis("Horizontal");
		Vector3 motion = (cameraTransform.up * axis + cameraTransform.right * axis2).normalized * climbSpeed * Time.deltaTime;
		characterController.Move(motion);
		if (leftHandHolding)
		{
			PullTowardsPoint(leftHandHoldPosition);
		}
		if (rightHandHolding)
		{
			PullTowardsPoint(rightHandHoldPosition);
		}
	}

	private void PullTowardsPoint(Vector3 point)
	{
		Vector3 normalized = (point - base.transform.position).normalized;
		characterController.Move(normalized * pullForce * Time.deltaTime);
	}

	public void UpdateHandPositions()
	{
		if (leftHandHolding)
		{
			leftHandTransform.position = leftHandHoldPosition;
		}
		else
		{
			leftHandTransform.localPosition = Vector3.Lerp(leftHandTransform.localPosition, leftHandOriginalLocalPos, Time.deltaTime * 10f);
		}
		if (rightHandHolding)
		{
			rightHandTransform.position = rightHandHoldPosition;
		}
		else
		{
			rightHandTransform.localPosition = Vector3.Lerp(rightHandTransform.localPosition, rightHandOriginalLocalPos, Time.deltaTime * 10f);
		}
	}

	public void ResetClimbingState()
	{
		leftHandHolding = false;
		rightHandHolding = false;
	}
}
