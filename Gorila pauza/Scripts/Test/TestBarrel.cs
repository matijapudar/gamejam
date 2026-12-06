using UnityEngine;

/// <summary>
/// SAMO ZA TESTIRANJE (Dev A) dok Dev B ne zavrsi pravo bure.
/// Stavi na sprite sa BoxCollider2D na layeru "Barrel" i Rigidbody2D (ili bez njega).
/// Bure "miruje" kad mu je brzina mala; PickUp ga unisti.
/// Obrisi kad stigne Dev B-ov Barrel.
/// </summary>
public class TestBarrel : MonoBehaviour, IPickupBarrel
{
    [SerializeField] bool alwaysResting = true;
    Rigidbody2D rb;

    void Awake() { rb = GetComponent<Rigidbody2D>(); }

    public bool IsResting
    {
        get
        {
            if (alwaysResting || rb == null) return true;
            return rb.GetVel().magnitude < 0.1f;
        }
    }

    public void PickUp() { Destroy(gameObject); }
}
