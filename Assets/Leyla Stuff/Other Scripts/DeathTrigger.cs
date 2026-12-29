using UnityEngine;

public class DeathTrigger : MonoBehaviour
{
    [SerializeField]
    private bool inTrigger;

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        // For Inspector debugging only.
        inTrigger = true;

        PlayerStats playerStats =
            other.GetComponentInParent<PlayerStats>();

        if (playerStats == null)
        {
            return;
        }

        // Do not kill the player while loading a checkpoint.
        if (SaveManager.Instance != null &&
            SaveManager.Instance.IsLoadingGame)
        {
            return;
        }

        // Do not kill an already dead player.
        if (!playerStats.IsAlive)
        {
            return;
        }

        // Respect camp protection.
        if (playerStats.IsInCamp)
        {
            return;
        }

        Debug.Log("[DeathTrigger] Killing player: " + other.name);

        playerStats.PlayerDeath();
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            inTrigger = false;
        }
    }

    private void OnDisable()
    {
        inTrigger = false;
    }
}