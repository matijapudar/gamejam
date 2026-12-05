using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Pusta video petlju na naslovnom ekranu. Dok video ne dobije prvu sliku, vidi se nepomicna slika ispod njega
/// (nema crnog ekrana). Kad se panel ugasi (igra krene), video se zaustavlja.
/// </summary>
[RequireComponent(typeof(VideoPlayer))]
public class TitleVideo : MonoBehaviour
{
    [SerializeField] RawImage target;

    VideoPlayer vp;

    void Awake() { vp = GetComponent<VideoPlayer>(); }

    void OnEnable()
    {
        if (target != null) target.color = new Color(1f, 1f, 1f, 0f);
        vp.sendFrameReadyEvents = true;
        vp.frameReady += OnFrame;
        vp.Play();
    }

    void OnDisable()
    {
        vp.frameReady -= OnFrame;
        vp.Stop();
    }

    void OnFrame(VideoPlayer p, long frame)
    {
        if (target != null) target.color = Color.white;
        vp.frameReady -= OnFrame;
        vp.sendFrameReadyEvents = false;
    }
}
