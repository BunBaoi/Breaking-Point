using UnityEngine;

public class FaceCamera : MonoBehaviour
{
	private Transform playerCam;

	private void Start()
	{
		playerCam = GameObject.FindGameObjectWithTag("PlayerCamera").transform;
	}

	private void LateUpdate()
	{
		if (playerCam != null)
		{
			base.transform.LookAt(playerCam);
			base.transform.rotation = Quaternion.Euler(0f, base.transform.rotation.eulerAngles.y + 180f, 0f);
		}
	}
}
