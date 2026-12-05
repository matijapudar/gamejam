using UnityEngine;

/// <summary>
/// Unity 6 je preimenovao Rigidbody2D.velocity u linearVelocity.
/// Ove dve metode rade u obe verzije: rb.GetVel() i rb.SetVel(v).
/// </summary>
public static class Rb2DExt
{
    public static Vector2 GetVel(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVel(this Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
