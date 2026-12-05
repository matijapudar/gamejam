using UnityEngine;

/// <summary>
/// Efekat zamene mesta: igrac ide gore u gorilinu kucicu (beskonacno buradi, gadja nadole),
/// gorila ide dole na start igraca, hoda i gadja igraca u luku. Na kraju se oba vrate.
/// Igrac = FindWithTag("Player"), gorila = FindWithTag("Boss"), oba preko ISwapParticipant.
/// Stoji na objektu Effects, pokrece ga EffectManager.
/// </summary>
public class SwapEffect : MonoBehaviour
{
    [Tooltip("Gde igrac stoji tokom zamene (gore, u gorilinoj kucici). Prazno = tamo gde je gorila.")]
    [SerializeField] Transform playerPoint;
    [Tooltip("Gde gorila stoji tokom zamene (dole, start igraca). Prazno = gde je igrac bio na pocetku nivoa.")]
    [SerializeField] Transform gorillaPoint;

    ISwapParticipant player, gorilla;
    Vector3 playerStart;
    bool hasPlayerStart, active;

    public bool IsActive { get { return active; } }

    /// <summary>Da li u sceni postoje i igrac i gorila koji umeju da se zamene.</summary>
    public bool CanRun { get { return Participant("Player") != null && Participant("Boss") != null; } }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) { playerStart = p.transform.position; hasPlayerStart = true; }
    }

    public void Begin()
    {
        if (active) return;
        GameObject p = GameObject.FindWithTag("Player");
        GameObject g = GameObject.FindWithTag("Boss");
        player = p != null ? p.GetComponent<ISwapParticipant>() : null;
        gorilla = g != null ? g.GetComponent<ISwapParticipant>() : null;
        if (player == null || gorilla == null)
        {
            Debug.LogWarning("SwapEffect: nema igraca ili gorile sa ISwapParticipant (tagovi Player / Boss).", this);
            return;
        }

        Vector3 top = playerPoint != null ? playerPoint.position : g.transform.position;
        Vector3 bottom = gorillaPoint != null ? gorillaPoint.position : (hasPlayerStart ? playerStart : p.transform.position);

        active = true;
        player.EnterSwap(top);
        gorilla.EnterSwap(bottom);
    }

    public void End()
    {
        if (!active) return;
        active = false;
        if (IsAlive(player)) player.ExitSwap();
        if (IsAlive(gorilla)) gorilla.ExitSwap();
    }

    static ISwapParticipant Participant(string tag)
    {
        GameObject go = GameObject.FindWithTag(tag);
        return go != null ? go.GetComponent<ISwapParticipant>() : null;
    }

    // interfejs ne zna za Unity "unisten objekat", pa proveravamo preko Object
    static bool IsAlive(ISwapParticipant s)
    {
        Object o = s as Object;
        return o != null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        if (playerPoint != null) Gizmos.DrawWireSphere(playerPoint.position, 0.3f);
        if (gorillaPoint != null) Gizmos.DrawWireSphere(gorillaPoint.position, 0.3f);
    }
}
