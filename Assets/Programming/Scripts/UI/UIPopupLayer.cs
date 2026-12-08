/*
 * UIPopupLayer.cs
 * 확인창(구매, 판매, 예/아니오)을 인벤토리 수량 글자보다 위에 그리게 하는 도우미
 * 위험: 인벤토리 칸 수량 글자는 자체 Canvas 정렬 35 로 떠 있어서, 정렬이 없는 확인창 위로 비쳐 보임 (12.08)
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;

public static class UIPopupLayer
{
    // 확인창 정렬 순서 (수량 글자 35 보다 위, 툴팁 80 보다 아래)
    public const int POPUP_ORDER = 60;

    // 창에 자체 Canvas 를 붙여 정렬 순서를 올림 (클릭되도록 GraphicRaycaster 도 같이)
    public static void BringToFront(GameObject _popup)
    {
        if (_popup == null)
        {
            return;
        }

        Canvas canvas = _popup.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = _popup.AddComponent<Canvas>();
        }
        canvas.overrideSorting = true;
        canvas.sortingOrder = POPUP_ORDER;

        if (_popup.GetComponent<GraphicRaycaster>() == null)
        {
            _popup.AddComponent<GraphicRaycaster>();
        }
    }
}
