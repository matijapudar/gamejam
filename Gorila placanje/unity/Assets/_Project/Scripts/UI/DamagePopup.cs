using UnityEngine;
using TMPro;

/// <summary>
/// Broj stete koji poleti i nestane. Prefab (pravi ga UI dizajner): UI objekat sa TMP_Text.
/// HUDBinder ga stvara na mestu pogotka.
/// </summary>
public class DamagePopup : MonoBehaviour
{
    [SerializeField] TMP_Text text;
    [SerializeField] float lifetime = 0.9f;
    [SerializeField] float riseSpeed = 70f;       // piksela u sekundi
    [SerializeField] Color normalColor = new Color(1f, 0.42f, 0.54f);
    [SerializeField] Color bigColor = new Color(1f, 0.83f, 0.3f);
    [SerializeField] float bigScale = 1.4f;

    float age;
    Color color;
    RectTransform rt;

    void Awake()
    {
        rt = transform as RectTransform;
        if (text == null) text = GetComponentInChildren<TMP_Text>();
    }

    public void Show(string value, bool big)
    {
        if (text == null) return;
        text.text = value;
        color = big ? bigColor : normalColor;
        text.color = color;
        transform.localScale = Vector3.one * (big ? bigScale : 1f);
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        if (rt != null) rt.anchoredPosition += Vector2.up * riseSpeed * Time.unscaledDeltaTime;
        if (text != null)
        {
            Color c = color;
            c.a = Mathf.Clamp01(1f - age / lifetime) * color.a;
            text.color = c;
        }
        if (age >= lifetime) Destroy(gameObject);
    }
}
