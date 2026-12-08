using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 originalScale;
    private Button btn;

    void Awake()
    {
        originalScale = transform.localScale;
        btn = GetComponent<Button>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Chỉ chạy hiệu ứng và phát tiếng nếu nút đang được phép bấm (interactable)
        if (btn != null && !btn.interactable) return;

        // Phát tiếng click thông qua GameManager (tự động tôn trọng nút tắt/bật SFX)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayButtonClickSound();
        }

        transform.DOKill();
        transform.DOScale(originalScale * 0.9f, 0.1f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (btn != null && !btn.interactable) return;

        transform.DOKill();
        transform.DOScale(originalScale, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    void OnDisable()
    {
        transform.DOKill();
        transform.localScale = originalScale;
    }
}