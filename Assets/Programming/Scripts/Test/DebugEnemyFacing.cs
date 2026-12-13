// DebugEnemyFacing.cs
// 게임 중 F10 을 누르면 모든 몬스터 머리 위에 파란 선(몸통이 보는 앞쪽)을 그린다.
// 파란 선이 플레이어를 가리키는데 얼굴이 다른 쪽이면 모델 각도 문제 (몬스터 방향 맞추기 창으로 수정),
// 파란 선부터 플레이어를 안 가리키면 AI 가 몸을 돌리는 문제다.
// 사용법: 아무 데도 붙이지 않아도 에디터와 개발 빌드에서 자동으로 생긴다. F10 으로 켜고 끈다 (F8 은 CheatKeys 처치 키라 12.13 에 F10 으로 옮김).
// 담당: 김보민

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class DebugEnemyFacing : MonoBehaviour
{
    private const float LINE_HEIGHT = 2.2f;     // 선을 그릴 높이
    private const float LINE_LENGTH = 2.5f;     // 선 길이
    private const float FIND_INTERVAL = 0.5f;   // 몬스터 다시 찾는 간격

    private bool _bOn = false;
    private float _fFindTimer = 0f;
    private EnemyAI[] _enemies = new EnemyAI[0];
    private List<LineRenderer> _lines = new List<LineRenderer>();
    private List<TextMesh> _labels = new List<TextMesh>();
    private Material _mat = null;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        GameObject go = new GameObject("DebugEnemyFacing");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<DebugEnemyFacing>();
    }
#endif

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.f10Key.wasPressedThisFrame == true)
        {
            _bOn = (_bOn == false);
            Debug.Log("[몬스터방향] 앞쪽 선 " + (_bOn == true ? "켜짐" : "꺼짐"));
            if (_bOn == false)
            {
                HideAll();
            }
        }

        if (_bOn == false)
        {
            return;
        }

        _fFindTimer -= Time.deltaTime;
        if (_fFindTimer <= 0f)
        {
            _fFindTimer = FIND_INTERVAL;
            _enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        }

        int nUsed = 0;
        for (int i = 0; i < _enemies.Length; i++)
        {
            EnemyAI ai = _enemies[i];
            if (ai == null || ai.gameObject.activeInHierarchy == false)
            {
                continue;
            }
            LineRenderer line = GetLine(nUsed);
            nUsed++;
            Transform t = ai.transform;
            Vector3 vStart = t.position + Vector3.up * LINE_HEIGHT;
            Vector3 vFlat = t.forward;
            vFlat.y = 0f;
            if (vFlat.sqrMagnitude < 0.0001f)
            {
                vFlat = Vector3.forward;
            }
            vFlat.Normalize();
            line.SetPosition(0, vStart);
            line.SetPosition(1, vStart + vFlat * LINE_LENGTH);
            line.gameObject.SetActive(true);

            // 상태와 대상 유무 글씨 (카메라 쪽을 보게)
            TextMesh label = _labels[nUsed - 1];
            label.text = ai.CurrentState.ToString() + (ai.HasTarget == true ? " / 대상O" : " / 대상X") + (ai.enabled == false ? " / AI꺼짐" : "");
            label.transform.position = vStart + Vector3.up * 0.6f;
            Camera cam = Camera.main;
            if (cam != null)
            {
                label.transform.rotation = cam.transform.rotation;
            }
        }
        for (int i = nUsed; i < _lines.Count; i++)
        {
            _lines[i].gameObject.SetActive(false);
        }
    }

    // 선 하나 가져오기 (모자라면 새로 만듦)
    private LineRenderer GetLine(int _nIndex)
    {
        if (_nIndex < _lines.Count)
        {
            return _lines[_nIndex];
        }
        if (_mat == null)
        {
            _mat = new Material(Shader.Find("Sprites/Default"));
        }
        GameObject go = new GameObject("FacingLine");
        go.transform.SetParent(transform, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.material = _mat;
        line.startWidth = 0.15f;
        line.endWidth = 0.02f;   // 끝이 가늘어져 방향이 보임
        line.startColor = new Color(0.2f, 0.6f, 1f);
        line.endColor = new Color(0.2f, 0.6f, 1f);
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _lines.Add(line);

        GameObject labelGo = new GameObject("FacingLabel");
        labelGo.transform.SetParent(go.transform, false);
        TextMesh label = labelGo.AddComponent<TextMesh>();
        label.characterSize = 0.08f;
        label.fontSize = 48;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = Color.yellow;
        _labels.Add(label);
        return line;
    }

    private void HideAll()
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            _lines[i].gameObject.SetActive(false);
        }
    }
}
