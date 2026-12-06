using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Kad mis predje preko dugmeta, dugme postaje izabrano (isto kao strelicama),
/// pa pecurka-kursor i "selected" izgled prate i mis i tastaturu.
/// PauseMenuBinder ga sam dodaje na svoja dugmad.
/// </summary>
public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        Selectable s = GetComponent<Selectable>();
        if (s != null && !s.interactable) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
