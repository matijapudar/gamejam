using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efekat Merdevine: sve merdevine (Climbable) nestanu, a posle laddersHiddenTime se pojave na nasumicnim LadderSlot-ovima.
/// Pravila:
///  - svaki par susednih spratova (LadderSlot.floor) dobije bar jedne merdevine
///  - dve merdevine nikad u istom slotu
///  - nikad na slotu cija je grana trenutno slomljena
///  - prvo se biraju slotovi gde merdevine NISU bile, da se stvarno premeste
/// Merdevine OSTAJU na novom mestu i ne vracaju se na kraju efekta (odluka Dev B).
/// Igrac koji je bio na merdevinama sam ih pusti (Climbable.OnDisable).
/// Stoji na objektu Effects, pokrece ga EffectManager.
/// </summary>
public class LadderShuffle : MonoBehaviour
{
    [Tooltip("Merdevine koje se premestaju. Prazno = sve Climbable u sceni.")]
    [SerializeField] List<Climbable> ladders = new List<Climbable>();
    [Tooltip("Na startu namesti svake merdevine tacno na najblizi slot (kolajder i visina sprite-a).")]
    [SerializeField] bool snapToSlotsAtStart = true;
    [Tooltip("Do koje udaljenosti (dno merdevina - slot) se merdevine racunaju kao da stoje na slotu.")]
    [SerializeField] float snapDistance = 1.5f;
    [Tooltip("Koliko dugo nove merdevine trepcu kad se pojave.")]
    [SerializeField] float appearBlinkTime = 0.6f;

    readonly Dictionary<Climbable, LadderSlot> current = new Dictionary<Climbable, LadderSlot>();
    Coroutine showRoutine;
    bool hidden;

    public bool CanRun { get { return ladders.Count > 0 && LadderSlot.All.Count > 0; } }

    void Start()
    {
        if (ladders.Count == 0) ladders.AddRange(WorldUtil.FindAll<Climbable>(true));
        ladders.RemoveAll(l => l == null);
        foreach (LadderSlot s in LadderSlot.All) s.EnsureMeasured();

        // zapamti na kom slotu stoji koja merdevina (i po zelji je tacno namesti)
        List<LadderSlot> taken = new List<LadderSlot>();
        foreach (Climbable l in ladders)
        {
            if (!l.isActiveAndEnabled) continue;
            LadderSlot s = NearestSlot(new Vector2(l.CenterX, l.BottomY), taken);
            if (s == null) continue;
            taken.Add(s);
            current[l] = s;
            if (snapToSlotsAtStart) s.ApplyTo(l);
        }
    }

    public void Begin()
    {
        StopAllCoroutines();
        showRoutine = null;
        foreach (Climbable l in ladders)
        {
            if (l == null) continue;
            SetRenderers(l, true);
            l.gameObject.SetActive(false);
        }
        hidden = true;
        showRoutine = StartCoroutine(ShowAfter(GameConfig.I.laddersHiddenTime));
    }

    /// <summary>Kraj efekta. Merdevine ostaju gde jesu; ako je efekat prekinut dok su sakrivene, odmah se pojave.</summary>
    public void End()
    {
        if (!hidden) return;
        if (showRoutine != null) { StopCoroutine(showRoutine); showRoutine = null; }
        PlaceAll();
    }

    IEnumerator ShowAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        showRoutine = null;
        PlaceAll();
    }

    void PlaceAll()
    {
        hidden = false;

        // slobodni slotovi: prvo novi (gde merdevine nisu bile), pa stari; obe grupe izmesane
        List<LadderSlot> fresh = new List<LadderSlot>();
        List<LadderSlot> old = new List<LadderSlot>();
        List<int> floors = new List<int>();
        foreach (LadderSlot s in LadderSlot.All)
        {
            if (s == null) continue;
            s.EnsureMeasured();
            if (!floors.Contains(s.floor)) floors.Add(s.floor);
            // TODO(dogovor): merdevine vs. slomljena grana (8.5) - slot na slomljenoj grani se samo preskace
            if (s.IsBlocked) continue;
            if (current.ContainsValue(s)) old.Add(s);
            else fresh.Add(s);
        }
        floors.Sort();
        Shuffle(fresh);
        Shuffle(old);
        List<LadderSlot> free = new List<LadderSlot>(fresh);
        free.AddRange(old);

        List<Climbable> toPlace = new List<Climbable>();
        foreach (Climbable l in ladders) if (l != null) toPlace.Add(l);
        Shuffle(toPlace);
        if (toPlace.Count < floors.Count)
            Debug.LogWarning("LadderShuffle: manje merdevina (" + toPlace.Count + ") nego parova spratova (" + floors.Count + ").", this);
        current.Clear();

        // 1) svaki par spratova dobije bar jedne merdevine
        foreach (int f in floors)
        {
            if (toPlace.Count == 0) break;
            LadderSlot s = free.Find(x => x.floor == f);
            if (s == null)
            {
                Debug.LogWarning("LadderShuffle: par spratova " + f + " nema slobodan slot (grana slomljena?).", this);
                continue;
            }
            Place(Pop(toPlace), s, free);
        }

        // 2) ostale merdevine na preostale slotove
        while (toPlace.Count > 0 && free.Count > 0) Place(Pop(toPlace), free[0], free);

        if (toPlace.Count > 0)
            Debug.LogWarning("LadderShuffle: nema dovoljno slobodnih slotova, " + toPlace.Count + " merdevina ostaje sakriveno. Dodaj LadderSlot-ove.", this);
    }

    void Place(Climbable l, LadderSlot s, List<LadderSlot> free)
    {
        free.Remove(s);
        s.ApplyTo(l);
        l.gameObject.SetActive(true);
        current[l] = s;
        SetRenderers(l, true);
        if (appearBlinkTime > 0f) StartCoroutine(Blink(l));
    }

    IEnumerator Blink(Climbable l)
    {
        float t = 0f;
        while (t < appearBlinkTime)
        {
            if (l == null) yield break;
            t += Time.deltaTime;
            SetRenderers(l, Mathf.Repeat(t, 0.12f) > 0.06f);
            yield return null;
        }
        if (l != null) SetRenderers(l, true);
    }

    LadderSlot NearestSlot(Vector2 p, List<LadderSlot> exclude)
    {
        LadderSlot best = null;
        float bestDist = snapDistance;
        foreach (LadderSlot s in LadderSlot.All)
        {
            if (s == null || exclude.Contains(s)) continue;
            float d = Vector2.Distance(p, s.transform.position);
            if (d <= bestDist) { bestDist = d; best = s; }
        }
        return best;
    }

    static void SetRenderers(Climbable l, bool on)
    {
        foreach (SpriteRenderer r in l.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = on;
    }

    static T Pop<T>(List<T> list)
    {
        T last = list[list.Count - 1];
        list.RemoveAt(list.Count - 1);
        return last;
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }
}
