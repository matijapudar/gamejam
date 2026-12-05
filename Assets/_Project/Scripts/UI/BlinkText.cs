using UnityEngine;
using TMPro;

/// <summary>
/// Treperi tekst (npr. "PRITISNI ENTER"). Radi i kad je Time.timeScale = 0.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class BlinkText : MonoBehaviour
{
    [SerializeField] float period = 1f;

    TMP_Text text;

    void Awake() { text = GetComponent<TMP_Text>(); }

    void Update()
    {
        text.enabled = Mathf.Repeat(Time.unscaledTime, period) < period * 0.6f;
    }
}
