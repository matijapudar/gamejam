using UnityEngine;

/// <summary>
/// Efekat Teske noge: igrac hoda sporije i skace nize. Trajanje je u polju duration.
/// Menja brojeve u GameConfig (moveSpeed, carrySpeed, jumpVelocity) i na kraju vraca originale.
/// EffectManager ga sam doda na objekat Effects ako ga nema (scena se ne menja).
/// </summary>
public class HeavyFeetEffect : MonoBehaviour
{
    [SerializeField] float duration = 10.4f;
    [Tooltip("Mnozilac brzine hodanja (1 = normalno).")]
    [SerializeField] float speedMultiplier = 0.6f;
    [Tooltip("Mnozilac brzine odskoka pri skoku (1 = normalno). Visina skoka je otprilike kvadrat ovoga.")]
    [SerializeField] float jumpMultiplier = 0.8f;

    float origMove, origCarry, origJump;
    bool active;

    public float Duration { get { return duration; } }
    public bool IsActive { get { return active; } }

    public void Begin()
    {
        if (active) End();
        var c = GameConfig.I;
        origMove = c.moveSpeed;
        origCarry = c.carrySpeed;
        origJump = c.jumpVelocity;
        c.moveSpeed = origMove * speedMultiplier;
        c.carrySpeed = origCarry * speedMultiplier;
        c.jumpVelocity = origJump * jumpMultiplier;
        active = true;
    }

    public void End()
    {
        if (!active) return;
        var c = GameConfig.I;
        c.moveSpeed = origMove;
        c.carrySpeed = origCarry;
        c.jumpVelocity = origJump;
        active = false;
    }

    // ako se igra ugasi usred efekta, GameConfig asset ne sme da ostane promenjen
    void OnDisable() { End(); }
    void OnDestroy() { End(); }
}
