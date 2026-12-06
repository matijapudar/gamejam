using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CONTINUE? ekran posle smrti: odbrojavanje, cena u gemovima i tri dugmeta.
///   Nastavi (Enter)  -> skida gemove na serveru i vraca igraca tamo gde je pao
///   Kupi gemove      -> otvara prodavnicu (odbrojavanje stoji dok je otvorena)
///   Odustani         -> KRAJ IGRE
/// Panel pravi UI dizajner.
/// </summary>
public class ContinueBinder : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text countdownText;
    [SerializeField] TMP_Text costText;
    [SerializeField] TMP_Text gemsText;
    [SerializeField] Button continueButton;
    [SerializeField] TMP_Text continueLabel;
    [SerializeField] Button shopButton;
    [SerializeField] Button giveUpButton;
    [SerializeField] ShopBinder shop;

    void Awake()
    {
        if (continueButton != null) continueButton.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ContinueWithGems(); });
        if (giveUpButton != null) giveUpButton.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.GiveUp(); });
        if (shopButton != null) shopButton.onClick.AddListener(() => { if (shop != null) shop.Open(); });
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable() { GameEvents.GameStateChanged += OnState; }
    void OnDisable() { GameEvents.GameStateChanged -= OnState; }

    void OnState(GameState s)
    {
        if (panel != null) panel.SetActive(s == GameState.Continue);
        if (s != GameState.Continue && shop != null) shop.Close();
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Continue) return;

        var ps = PaymentService.I;
        int cost = ps.RespawnCost;
        bool enough = ps.Gems >= cost;

        if (countdownText != null) countdownText.text = Mathf.CeilToInt(gm.ContinueTimeLeft).ToString();
        if (costText != null) costText.text = cost + " gemova";
        if (gemsText != null) gemsText.text = "Imaš: " + ps.Gems;
        if (continueButton != null) continueButton.interactable = enough && !gm.ContinueBusy;
        if (continueLabel != null) continueLabel.text = gm.ContinueBusy ? "..." : (enough ? "NASTAVI" : "NEMAŠ DOVOLJNO");
    }
}
