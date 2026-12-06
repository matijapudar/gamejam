using UnityEngine;

/// <summary>
/// Glatka slika na brzim racunarima i ekranima sa visokim osvezavanjem (144/165/240 Hz).
///  - fizika radi 60 puta u sekundi (umesto 50): kretanje bureta, Maria i gorile je ravnomernije
///  - VSync ukljucen: broj slika u sekundi prati ekran, bez cepanja slike i trzanja
///  - u editoru (gde VSync iz Quality podesavanja ne vazi) slike su ogranicene na osvezavanje ekrana
/// Sama se ukljuci pri pokretanju igre, nista ne treba podesavati.
/// </summary>
public static class FrameSettings
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        Time.fixedDeltaTime = 1f / 60f;
        QualitySettings.vSyncCount = 1;
#if UNITY_EDITOR
        double hz = Screen.currentResolution.refreshRateRatio.value;
        Application.targetFrameRate = hz > 1 ? Mathf.RoundToInt((float)hz) : 60;
#else
        Application.targetFrameRate = -1;   // VSync odlucuje
#endif
    }
}
