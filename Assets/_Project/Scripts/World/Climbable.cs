using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Merdevine / lijana po kojoj igrac moze da se penje.
/// BoxCollider2D (postaje trigger) treba da ide od POVRSINE donje platforme
/// do malo IZNAD povrsine gornje platforme (topExtra, podrazumevano 0.3).
/// Layer mora da se sudara sa "Player" (npr. layer "Ladder").
/// Dev B moze da ih gasi/pali i pomera (efekat merdevina) - igrac se sam pusti ako nestanu.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class Climbable : MonoBehaviour
{
    [Tooltip("Koliko trigger viri iznad gornje platforme (u jedinicama).")]
    public float topExtra = 0.3f;

    public static readonly List<Climbable> All = new List<Climbable>();

    BoxCollider2D box;

    void Awake()
    {
        box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
    }

    public float CenterX { get { return box.bounds.center.x; } }
    public float BottomY { get { return box.bounds.min.y; } }
    /// <summary>Visina povrsine gornje platforme.</summary>
    public float TopY { get { return box.bounds.max.y - topExtra; } }

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    public Bounds ZoneBounds { get { return box.bounds; } }

    void OnDisable()
    {
        All.Remove(this);
        if (PlayerController.Instance != null) PlayerController.Instance.NotifyLadderGone(this);
    }

    void OnDrawGizmos()
    {
        BoxCollider2D b = box != null ? box : GetComponent<BoxCollider2D>();
        if (b == null) return;
        Bounds bb = b.bounds;
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
        Gizmos.DrawWireCube(bb.center, bb.size);
        Gizmos.color = Color.yellow;
        float top = bb.max.y - topExtra;
        Gizmos.DrawLine(new Vector3(bb.min.x - 0.2f, top), new Vector3(bb.max.x + 0.2f, top));
    }
}
