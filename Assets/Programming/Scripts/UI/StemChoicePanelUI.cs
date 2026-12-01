/*
 * StemChoicePanelUI.cs
 * 줄기 위/아래 선택 창 — 2층처럼 위아래로 갈 수 있는 줄기에서 E 를 누르면 뜨는 창
 * 창 하나를 여러 줄기가 같이 쓰므로, 버튼을 누르면 플레이어가 범위 안에 들어가 있는 줄기에 위/아래를 전달한다
 * (범위 안 줄기가 없을 때만 가장 가까운 줄기 사용)
 * ESC 나 닫기 버튼으로 닫으면 아무 데도 가지 않는다
 * 담당: 김보민
 */

using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class StemChoicePanelUI : MonoBehaviour
{
    [Header("버튼")]
    [SerializeField] private Button upButton;
    [SerializeField] private Button downButton;
    [SerializeField] private Button closeButton;

    [Header("줄기 찾기")]
    [Tooltip("플레이어에게서 이 거리 안의 줄기만 대상으로 한다")]
    [SerializeField] private float searchRange = 25f;

    // StemConnector 의 플레이어 범위 안 여부 (정건희 파일이라 읽기만 함)
    private static FieldInfo s_inRangeField = typeof(StemConnector).GetField("_playerInRange", BindingFlags.Instance | BindingFlags.NonPublic);

    private void Awake()
    {
        if (upButton != null)
        {
            upButton.onClick.AddListener(OnUpClicked);
        }
        if (downButton != null)
        {
            downButton.onClick.AddListener(OnDownClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }
    }

    private void Update()
    {
        // 씬에 켜진 채로 저장됐거나 줄기에서 멀어졌으면 닫는다 (층 도착하자마자 뜨는 것 방지)
        if (IsAnyStemInRange() == false)
        {
            Close();
            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame == false)
        {
            return;
        }

        // 같은 ESC 로 설정창이 열리지 않게 표시 (PauseMenuManager 가 확인)
        EscapeButtonClick.LastHandledFrame = Time.frameCount;
        Close();
    }

    private void OnUpClicked()
    {
        StemConnector stem = FindNearestStem();
        gameObject.SetActive(false);
        if (stem != null)
        {
            stem.OnChooseUp();
        }
    }

    private void OnDownClicked()
    {
        StemConnector stem = FindNearestStem();
        gameObject.SetActive(false);
        if (stem != null)
        {
            stem.OnChooseDown();
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }

    // 플레이어가 범위 안에 들어가 있는 줄기가 하나라도 있는지
    private bool IsAnyStemInRange()
    {
        if (s_inRangeField == null)
        {
            return true;
        }

        StemConnector[] stems = FindObjectsByType<StemConnector>(FindObjectsSortMode.None);
        for (int i = 0; i < stems.Length; i++)
        {
            object inRange = s_inRangeField.GetValue(stems[i]);
            if (inRange is bool && (bool)inRange == true)
            {
                return true;
            }
        }
        return false;
    }

    // 플레이어가 범위 안에 있는 줄기 우선, 없으면 가장 가까운 줄기 (searchRange 안, 없으면 null)
    private StemConnector FindNearestStem()
    {
        StemConnector[] stems = FindObjectsByType<StemConnector>(FindObjectsSortMode.None);

        // 1순위: E 를 눌러 창을 띄운 줄기 (플레이어가 트리거 안에 있음)
        if (s_inRangeField != null)
        {
            for (int i = 0; i < stems.Length; i++)
            {
                object inRange = s_inRangeField.GetValue(stems[i]);
                if (inRange is bool && (bool)inRange == true)
                {
                    return stems[i];
                }
            }
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[StemChoicePanelUI] Player 태그 오브젝트를 찾지 못함");
            return null;
        }

        StemConnector nearest = null;
        float nearestDist = searchRange;

        for (int i = 0; i < stems.Length; i++)
        {
            // 줄기 위치는 오브젝트 중심이 아니라 트리거 모양 기준으로 잰다 (높이는 뺌)
            Vector3 stemPoint = stems[i].transform.position;
            Collider col = stems[i].GetComponent<Collider>();
            if (col != null)
            {
                stemPoint = col.bounds.ClosestPoint(player.transform.position);
            }
            Vector3 offset = player.transform.position - stemPoint;
            offset.y = 0f;
            float dist = offset.magnitude;
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = stems[i];
            }
        }

        if (nearest == null)
        {
            Debug.LogWarning("[StemChoicePanelUI] 가까운 줄기가 없음 (거리 " + searchRange.ToString() + " 안)");
        }
        return nearest;
    }
}
