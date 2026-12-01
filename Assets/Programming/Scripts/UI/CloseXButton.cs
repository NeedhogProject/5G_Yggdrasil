/*
 * CloseXButton.cs
 * 창 오른쪽 위 X 버튼 - 누르면 그 창에 원래 있던 닫기 버튼을 대신 눌러준다
 * 그래서 창마다 닫는 방식(메뉴로 돌아가기, 완전히 닫기 등)이 원래 닫기 버튼과 똑같다
 * 메뉴 Yggdrasil/창마다 X 버튼 넣기 로 만들어진다
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class CloseXButton : MonoBehaviour
{
    [Tooltip("X 를 누르면 대신 눌러줄 원래 닫기 버튼")]
    [SerializeField] private Button linkedCloseButton;

    public void SetLinkedButton(Button target)
    {
        linkedCloseButton = target;
    }

    private void Awake()
    {
        Button myButton = GetComponent<Button>();
        myButton.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        if (linkedCloseButton == null)
        {
            Debug.LogWarning("[CloseXButton] 연결된 닫기 버튼이 없음: " + gameObject.name);
            return;
        }
        linkedCloseButton.onClick.Invoke();
    }
}
