// EscapeButtonClick.cs
// 창이 켜져 있을 때 ESC 를 누르면 지정한 버튼(보통 취소/닫기)을 대신 눌러 준다.
// 버튼을 누른 것과 똑같이 동작하므로, 버튼에 연결된 닫기 처리가 그대로 실행된다.
// 버튼이 잠겨 있으면(interactable 꺼짐, 예: 접속 중) ESC 도 무시한다.
// 사용법: 닫고 싶은 창(예: 타이틀 JoinPanel)에 붙이고 targetButton 에 취소 버튼을 연결.
//         PauseMenuManager 의 watchedPanelNames 에도 그 창 이름을 넣어야 ESC 로 설정창이 같이 열리지 않는다.
// 담당: 김보민

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EscapeButtonClick : MonoBehaviour
{
    [Tooltip("ESC 를 누르면 대신 눌러 줄 버튼 (보통 취소 버튼)")]
    [SerializeField] private Button targetButton;

    // 이 컴포넌트가 ESC 를 처리한 프레임 번호 (PauseMenuManager 가 같은 ESC 로 설정창을 열지 않게 확인용)
    public static int LastHandledFrame = -1;

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame == false)
        {
            return;
        }
        if (targetButton == null)
        {
            return;
        }

        // 잠긴 버튼이거나 꺼진 버튼이면 무시 (접속 중 취소 방지)
        if (targetButton.interactable == false || targetButton.gameObject.activeInHierarchy == false)
        {
            return;
        }

        LastHandledFrame = Time.frameCount;
        targetButton.onClick.Invoke();
    }
}
