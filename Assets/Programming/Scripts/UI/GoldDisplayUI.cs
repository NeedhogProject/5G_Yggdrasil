/*
 * GoldDisplayUI.cs
 * 창 안에 보유 달란을 표시 (학자 감정, 각인술사, 대장장이 강화 창 오른쪽 위)
 * 창이 켜져 있는 동안 PlayerStats 달란 변화를 받아 숫자를 갱신한다
 * 메뉴 Yggdrasil/NPC 창에 보유 달란 넣기 로 만들어진다
 * 담당: 김보민
 */

using TMPro;
using UnityEngine;

public class GoldDisplayUI : MonoBehaviour
{
    [Tooltip("달란 숫자를 표시할 글자")]
    [SerializeField] private TMP_Text goldText;

    // 지금 연결된 PlayerStats (씬이 바뀌면 다시 연결)
    private PlayerStats _boundStats = null;

    public void SetText(TMP_Text text)
    {
        goldText = text;
    }

    private void OnEnable()
    {
        Bind();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Update()
    {
        if (PlayerStats.Instance != _boundStats)
        {
            Bind();
        }
    }

    // PlayerStats 달란 변화 구독 후 지금 값으로 갱신
    private void Bind()
    {
        Unbind();

        _boundStats = PlayerStats.Instance;
        if (_boundStats == null)
        {
            return;
        }

        _boundStats.OnGoldChanged += HandleGoldChanged;
        HandleGoldChanged(_boundStats.gold);
    }

    private void Unbind()
    {
        if (_boundStats != null)
        {
            _boundStats.OnGoldChanged -= HandleGoldChanged;
        }
        _boundStats = null;
    }

    // 세 자리마다 쉼표
    private void HandleGoldChanged(int gold)
    {
        if (goldText == null)
        {
            return;
        }
        goldText.text = gold.ToString("N0");
    }
}
