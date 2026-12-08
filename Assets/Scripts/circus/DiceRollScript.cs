using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DiceRollScript : MonoBehaviour
{
    Rigidbody rb;
    Vector3 pos;
    [SerializeField] private float maxRandForce, startRollingForce;
    [SerializeField] private Soundeffects soundEffects;
    float forceX, forceY, forceZ;
    public string diceFaceNumb;
    public bool isLanded = false;
    public bool firstThrown = false;
    private bool canRoll = true;
    void Awake()
    {
        Initialize();
    }
    private void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        pos = transform.position;
        transform.position = pos;
        diceFaceNumb = string.Empty;
        isLanded = false;
        firstThrown = false;
        transform.rotation = new Quaternion(
        Random.Range(0, 360),
        Random.Range(0, 360),
        Random.Range(0, 360), 0);
    }

    
    void Update()
    {
        if (SceneManager.GetActiveScene().name != "Circus")
        {
            return;
        }

        if(rb != null)
        {
            if(canRoll && Input.GetMouseButtonDown(0) && (isLanded || !firstThrown))
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                RaycastHit[] hits = Physics.RaycastAll(ray);
                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider.GetComponentInParent<DiceRollScript>() == this)
                    {
                        BeginRoll();
                        break;
                    }
                }
            }
        }
    }

    public void RollAutomatically()
    {
        if (rb == null || (firstThrown && !isLanded))
        {
            return;
        }

        BeginRoll();
    }

    private void BeginRoll()
    {
        if (soundEffects == null)
        {
            Debug.LogError("The dice roll sound effects have not been assigned.", this);
        }
        else
        {
            soundEffects.OnDice();
        }

        firstThrown = true;
        isLanded = false;
        diceFaceNumb = string.Empty;
        RollDice();
    }

    public void MarkLanded(string faceName)
    {
        if (!isLanded)
        {
            soundEffects?.StopDice();
        }

        isLanded = true;
        diceFaceNumb = faceName;
    }

                private void RollDice()
                {
                    rb.isKinematic = false;
                    forceX = Random.Range(0, maxRandForce);
                    forceY = Random.Range(0, maxRandForce);
                    forceZ = Random.Range(0, maxRandForce);
                    rb.AddForce(Vector3.up * Random.Range(800, startRollingForce));
                    rb .AddTorque(forceX, forceY, forceZ);
                }
                public void ResetDice()
                {
                    if (!canRoll)
                    {
                        return;
                    }

                    soundEffects?.StopDice();
                    rb.isKinematic = false;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = true;
                    firstThrown = false;
                    isLanded = false;
                    diceFaceNumb = string.Empty;
                    transform.position = pos;
                
        }

    public void SetRollAllowed(bool allowed)
    {
        canRoll = allowed;
    }
    }

