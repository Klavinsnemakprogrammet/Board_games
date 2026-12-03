using UnityEngine;

public class SideDetectorScript : MonoBehaviour
{
    private DiceRollScript diceRollScript;
    private Rigidbody diceRigidbody;

    private void Awake()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
        if (diceRollScript != null)
        {
            diceRigidbody = diceRollScript.GetComponent<Rigidbody>();
            if (diceRigidbody == null)
            {
                Debug.LogError("The dice does not have a Rigidbody.", diceRollScript);
            }
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (diceRollScript == null)
        {
            Debug.LogError("Dice roll script not found in scene.", this);
            return;
        }

        if (diceRigidbody == null)
        {
            return;
        }

        if (!diceRollScript.firstThrown || !diceRigidbody.IsSleeping())
        {
            diceRollScript.isLanded = false;
            return;
        }

        diceRollScript.isLanded = true;
        diceRollScript.diceFaceNumb = other.name;
    }
}
