/*
 * CheatKeys.cs
 * 발표 시연용 치트 키 (Development Build 와 에디터에서만 동작, 일반 빌드에서는 만들어지지 않음)
 * F6: 이동 메뉴 (마을, 1층, 2층, 3층, 보스 구역 앞). 멀티 세션 중이면 파티 이동으로 요청
 * F7: 무적 켜기/끄기. 켤 때 체력과 정신력을 최대로 회복하고 오른쪽 아래에 "무적" 표시
 * F8: 가까운 몬스터(보스 머리 포함) 하나 즉시 처치
 * F9: 각인 방어구 지급 메뉴 (불, 물, 바람, 땅, 어둠). 고른 원소가 각인된 방어구 4부위 지급 (DebugGiveSetArmor 와 같은 방어구)
 * 치트 이동 뒤에는 카메라 추적을 다시 켠다 (집 안에서 이동하면 카메라가 고정 상태로 남아 빈 화면이 되던 문제, 12.14)
 * 게임 시작 때 스스로 만들어지고 씬이 바뀌어도 유지된다 (씬에 배치할 필요 없음)
 * 기존 디버그 도구(F1~F5)와 키가 겹치지 않게 F6~F9 사용
 * 담당: 정건희 (12.13)
 */

using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CheatKeys : MonoBehaviour
{
    private const string FONT_NAME = "Eulyoo1945-Regular SDF";
    private const string BOSS_ZONE_NAME = "BossArenaZone";
    private const int BOSS_FLOOR = 3;
    private const float KILL_RANGE = 20f;            // F8 처치 대상 최대 거리 (바닥 거리)
    private const float BOSS_FRONT_MARGIN = 3f;      // 보스 구역 경계에서 바깥으로 떨어진 거리
    private const float NAVMESH_SNAP_RANGE = 6f;
    private const float ARRIVE_DELAY = 0.5f;         // 층 도착 후 시작 지점 배치가 끝날 때까지 대기
    private const float PENDING_TIMEOUT = 15f;       // 이동 요청이 거절됐을 때 대기 해제

    private static readonly Color BACK_COLOR = new Color(0.07f, 0.06f, 0.05f, 0.9f);
    private static readonly Color GOLD = new Color(0.86f, 0.70f, 0.38f, 1f);
    private static readonly string[] ARR_SET_ARMOR = { "D-001-1", "D-002-1", "D-003-1", "D-004-1" };   // 투구, 갑옷, 바지, 신발 (테이블 Id)

    private static CheatKeys s_instance;

    private GameObject _objMenu;
    private GameObject _objRuneMenu;
    private GameObject _objInvincibleLabel;
    private TMP_FontAsset _font;
    private bool _bInvincible = false;
    private bool _bPendingBossFront = false;
    private int _nPendingFloor = -1;                 // 치트로 이동 중인 층 (-1 이면 없음)
    private float _fPendingStartTime = 0f;
    private float _fFloorReadyTime = -1f;

    // 게임 시작 때 한 번 생성 (Development Build 와 에디터만)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Debug.isDebugBuild == false)
        {
            return;
        }
        if (s_instance != null)
        {
            return;
        }
        GameObject obj = new GameObject("CheatKeys");
        DontDestroyOnLoad(obj);
        s_instance = obj.AddComponent<CheatKeys>();
    }

    private void Awake()
    {
        BuildUI();
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
        }
    }

    private void Update()
    {
        // 무적은 켜져 있는 동안 매 프레임 유지 (다른 연출이 끄더라도 다시 켬)
        if (_bInvincible == true && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.IsInvincible = true;
        }

        UpdatePendingArrival();

        if (Keyboard.current == null)
        {
            return;
        }
        if (IsPlaying() == false)
        {
            CloseMenu();
            return;
        }

        if (Keyboard.current.f6Key.wasPressedThisFrame == true)
        {
            ToggleMenu(_objMenu);
        }
        if (Keyboard.current.f7Key.wasPressedThisFrame == true)
        {
            ToggleInvincible();
        }
        if (Keyboard.current.f8Key.wasPressedThisFrame == true)
        {
            KillNearestEnemy();
        }
        if (Keyboard.current.f9Key.wasPressedThisFrame == true)
        {
            ToggleMenu(_objRuneMenu);
        }
    }

    // 마을이나 던전에서 플레이 중일 때만 동작
    private bool IsPlaying()
    {
        if (GameManager.Instance == null || PlayerController.Instance == null)
        {
            return false;
        }
        return GameManager.Instance.IsPlaying == true && GameManager.Instance.IsSceneLoading == false;
    }

    // 메뉴 열기/닫기 (다른 메뉴는 닫음)
    private void ToggleMenu(GameObject _objTarget)
    {
        bool bOpen = _objTarget.activeSelf == false;
        CloseMenu();
        _objTarget.SetActive(bOpen);
    }

    private void CloseMenu()
    {
        if (_objMenu != null && _objMenu.activeSelf == true)
        {
            _objMenu.SetActive(false);
        }
        if (_objRuneMenu != null && _objRuneMenu.activeSelf == true)
        {
            _objRuneMenu.SetActive(false);
        }
    }

    // 각인 메뉴 선택: 0 불, 1 물, 2 바람, 3 땅, 4 어둠 (RuneElement 값과 같음)
    private void OnSelectRune(int _nIndex)
    {
        CloseMenu();
        if (IsPlaying() == false)
        {
            return;
        }
        GiveRuneSet((RuneElement)_nIndex);
    }

    // 고른 원소가 각인된 방어구 4부위 지급 (DebugGiveSetArmor 와 같은 방식)
    private void GiveRuneSet(RuneElement _eElement)
    {
        if (InventorySystem.Instance == null || ItemDataRegistry.Instance == null)
        {
            Debug.LogWarning("[CheatKeys] InventorySystem 또는 ItemDataRegistry 를 찾을 수 없음");
            return;
        }

        for (int i = 0; i < ARR_SET_ARMOR.Length; i++)
        {
            ArmorData dataArmor = ItemDataRegistry.Instance.FindByName(ARR_SET_ARMOR[i]) as ArmorData;
            if (dataArmor == null)
            {
                Debug.LogWarning("[CheatKeys] 방어구를 찾지 못함: " + ARR_SET_ARMOR[i]);
                continue;
            }

            ArmorInstance armorInstance = new ArmorInstance(dataArmor);
            // 테이블 기본 각인이 있으면 SetRune 이 거부되므로 먼저 비움
            armorInstance.ClearRunes();
            armorInstance.SetRune(_eElement);

            if (InventorySystem.Instance.AddItem(armorInstance) == true)
            {
                Debug.Log("[CheatKeys] 방어구 지급: " + dataArmor.itemName + " (각인 " + _eElement + ")");
            }
            else
            {
                Debug.LogWarning("[CheatKeys] 인벤토리가 가득 차 지급 실패: " + dataArmor.itemName);
            }
        }
    }

    // 메뉴 선택: 0 마을, 1~3 층, 4 보스 구역 앞
    private void OnSelectDestination(int _nIndex)
    {
        CloseMenu();
        if (IsPlaying() == false)
        {
            return;
        }

        if (_nIndex == 4)
        {
            GoToBossFront();
            return;
        }
        MoveToFloor(_nIndex);
    }

    // 층 이동 (멀티 세션 중이면 파티 이동 요청, 아니면 바로 이동)
    private void MoveToFloor(int _nFloor)
    {
        if (GameManager.Instance.CurrentFloor == _nFloor)
        {
            Debug.Log("[CheatKeys] 이미 " + _nFloor + "층(0은 마을)에 있음");
            return;
        }
        _nPendingFloor = _nFloor;
        _fPendingStartTime = Time.unscaledTime;
        _fFloorReadyTime = -1f;
        if (NetworkPlayerAvatar.RequestPartyMove(_nFloor) == true)
        {
            return;
        }
        GameManager.Instance.GoToFloor(_nFloor);
    }

    // 보스 구역 앞: 3층이면 바로 순간이동, 아니면 3층으로 이동한 뒤 도착하면 순간이동
    private void GoToBossFront()
    {
        if (GameManager.Instance.CurrentFloor == BOSS_FLOOR)
        {
            TeleportToBossFront();
            return;
        }
        _bPendingBossFront = true;
        MoveToFloor(BOSS_FLOOR);
    }

    // 치트 이동한 층에 도착하면 카메라 추적을 켜고, 보스 구역 앞이면 순간이동
    private void UpdatePendingArrival()
    {
        if (_nPendingFloor < 0)
        {
            return;
        }
        if (Time.unscaledTime - _fPendingStartTime > PENDING_TIMEOUT)
        {
            _nPendingFloor = -1;
            _bPendingBossFront = false;
            Debug.LogWarning("[CheatKeys] 층 도착을 확인하지 못해 도착 후 처리 취소");
            return;
        }
        if (IsPlaying() == false || GameManager.Instance.CurrentFloor != _nPendingFloor)
        {
            _fFloorReadyTime = -1f;
            return;
        }
        if (_fFloorReadyTime < 0f)
        {
            _fFloorReadyTime = Time.unscaledTime;
            return;
        }
        if (Time.unscaledTime - _fFloorReadyTime < ARRIVE_DELAY)
        {
            return;
        }

        _nPendingFloor = -1;
        if (_bPendingBossFront == true)
        {
            _bPendingBossFront = false;
            TeleportToBossFront();
            return;
        }
        EnableCameraFollow();
    }

    // 카메라 추적을 켜고 플레이어 위치로 즉시 이동 (GameManager 복귀 처리와 같은 방식)
    private void EnableCameraFollow()
    {
        CameraFollow camFollow = FindFirstObjectByType<CameraFollow>();
        if (camFollow == null)
        {
            return;
        }
        camFollow.SetFollowEnabled(true);
        camFollow.SnapToTarget();
    }

    // 보스 구역 경계 바깥, 보스 반대쪽 지점의 NavMesh 위로 이동
    private void TeleportToBossFront()
    {
        GameObject objZone = GameObject.Find(BOSS_ZONE_NAME);
        BoxCollider colZone = null;
        if (objZone != null)
        {
            colZone = objZone.GetComponent<BoxCollider>();
        }
        if (colZone == null || BossNidhogg.Instance == null)
        {
            Debug.LogWarning("[CheatKeys] " + BOSS_ZONE_NAME + " 또는 보스를 찾지 못함");
            EnableCameraFollow();
            return;
        }

        Bounds bounds = colZone.bounds;
        Vector3 vCenter = bounds.center;
        Vector3 vDir = vCenter - GetBossHeadsCenter();
        vDir.y = 0f;
        if (vDir.sqrMagnitude < 0.01f)
        {
            vDir = Vector3.left;
        }
        vDir.Normalize();

        // 중심에서 방향을 따라 상자 경계까지의 거리
        float fEdgeX = Mathf.Abs(vDir.x) > 0.001f ? bounds.extents.x / Mathf.Abs(vDir.x) : float.MaxValue;
        float fEdgeZ = Mathf.Abs(vDir.z) > 0.001f ? bounds.extents.z / Mathf.Abs(vDir.z) : float.MaxValue;
        float fEdge = Mathf.Min(fEdgeX, fEdgeZ);
        Vector3 vTarget = vCenter + vDir * (fEdge + BOSS_FRONT_MARGIN);

        NavMeshHit hit;
        if (NavMesh.SamplePosition(vTarget, out hit, NAVMESH_SNAP_RANGE, NavMesh.AllAreas) == false)
        {
            Debug.LogWarning("[CheatKeys] 보스 구역 앞에서 NavMesh 를 찾지 못함: " + vTarget);
            EnableCameraFollow();
            return;
        }

        MovePlayerTo(hit.position);
        EnableCameraFollow();
        Debug.Log("[CheatKeys] 보스 구역 앞으로 이동: " + hit.position);
    }

    // 보스 머리들의 평균 위치 (보스 루트는 머리와 떨어져 있어 머리 기준으로 방향을 잡음)
    private Vector3 GetBossHeadsCenter()
    {
        BossHead[] arrHead = FindObjectsByType<BossHead>(FindObjectsSortMode.None);
        if (arrHead.Length == 0)
        {
            return BossNidhogg.Instance.transform.position;
        }
        Vector3 vSum = Vector3.zero;
        for (int i = 0; i < arrHead.Length; i++)
        {
            vSum += arrHead[i].transform.position;
        }
        return vSum / arrHead.Length;
    }

    // GameManager.MovePlayerTo 와 같은 방식 (안전 위치 초기화 후 Rigidbody 위치 지정)
    private void MovePlayerTo(Vector3 _vPosition)
    {
        PlayerController.Instance.ResetSafePosition();
        Rigidbody rbPlayer = PlayerController.Instance.GetComponent<Rigidbody>();
        if (rbPlayer != null)
        {
            rbPlayer.position = _vPosition;
            rbPlayer.linearVelocity = Vector3.zero;
        }
        // 카메라 스냅이 바로 새 위치를 쓰도록 Transform 도 함께 옮김
        PlayerController.Instance.transform.position = _vPosition;
    }

    // 무적 켜기/끄기. 켤 때 체력과 정신력 최대 회복
    private void ToggleInvincible()
    {
        if (PlayerStats.Instance == null)
        {
            return;
        }

        _bInvincible = _bInvincible == false;
        PlayerStats.Instance.IsInvincible = _bInvincible;
        _objInvincibleLabel.SetActive(_bInvincible);

        if (_bInvincible == true)
        {
            PlayerStats.Instance.ModifyHealth(PlayerStats.Instance.MaxHealth);
            PlayerStats.Instance.ModifyMental(PlayerStats.Instance.MaxMental);
        }
        Debug.Log("[CheatKeys] 무적 " + (_bInvincible == true ? "켜짐 (체력, 정신력 회복)" : "꺼짐"));
    }

    // 가장 가까운 처치 가능한 적 하나에 큰 피해 (멀티는 기존 피해 전달 경로를 그대로 탐)
    private void KillNearestEnemy()
    {
        Vector3 vPlayer = PlayerController.Instance.transform.position;
        EnemyBase[] arrEnemy = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        EnemyBase enemyTarget = null;
        float fBest = KILL_RANGE * KILL_RANGE;

        for (int i = 0; i < arrEnemy.Length; i++)
        {
            EnemyBase enemy = arrEnemy[i];
            if (enemy == null || enemy.IsDamageable == false || enemy.isActiveAndEnabled == false)
            {
                continue;
            }
            Vector3 vDiff = enemy.transform.position - vPlayer;
            vDiff.y = 0f;
            float fDist = vDiff.sqrMagnitude;
            if (fDist < fBest)
            {
                fBest = fDist;
                enemyTarget = enemy;
            }
        }

        if (enemyTarget == null)
        {
            Debug.Log("[CheatKeys] " + KILL_RANGE + "m 안에 처치할 수 있는 적이 없음");
            return;
        }

        float fDamage = enemyTarget.MaxHealth * 100f + 99999f;
        Debug.Log("[CheatKeys] 처치: " + enemyTarget.name);
        enemyTarget.TakeDamage(fDamage);
    }

    // 프로젝트 한글 글꼴 (KeyRingHUD 와 같은 글꼴)
    private TMP_FontAsset FindFont()
    {
        if (_font != null)
        {
            return _font;
        }
        TMP_FontAsset[] arrFont = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < arrFont.Length; i++)
        {
            if (arrFont[i] != null && arrFont[i].name == FONT_NAME)
            {
                _font = arrFont[i];
                break;
            }
        }
        return _font;
    }

    // 캔버스, 이동 메뉴, 무적 표시 생성
    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950;   // 안내 카드(900) 위

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // 이동 메뉴 (가운데)
        _objMenu = CreateMenu("MoveMenu", "치트 이동 (F6 닫기)");
        CreateButton(_objMenu.transform, "마을", () => OnSelectDestination(0));
        CreateButton(_objMenu.transform, "1층", () => OnSelectDestination(1));
        CreateButton(_objMenu.transform, "2층", () => OnSelectDestination(2));
        CreateButton(_objMenu.transform, "3층", () => OnSelectDestination(3));
        CreateButton(_objMenu.transform, "보스 구역 앞", () => OnSelectDestination(4));

        // 각인 방어구 메뉴 (가운데)
        _objRuneMenu = CreateMenu("RuneMenu", "각인 방어구 (F9 닫기)");
        CreateButton(_objRuneMenu.transform, "불", () => OnSelectRune(0));
        CreateButton(_objRuneMenu.transform, "물", () => OnSelectRune(1));
        CreateButton(_objRuneMenu.transform, "바람", () => OnSelectRune(2));
        CreateButton(_objRuneMenu.transform, "땅", () => OnSelectRune(3));
        CreateButton(_objRuneMenu.transform, "어둠", () => OnSelectRune(4));

        // 무적 표시 (오른쪽 아래)
        _objInvincibleLabel = CreateText(transform, "무적", 24f, 40f);
        RectTransform trLabel = _objInvincibleLabel.GetComponent<RectTransform>();
        trLabel.anchorMin = new Vector2(1f, 0f);
        trLabel.anchorMax = new Vector2(1f, 0f);
        trLabel.pivot = new Vector2(1f, 0f);
        trLabel.anchoredPosition = new Vector2(-24f, 16f);
        trLabel.sizeDelta = new Vector2(120f, 40f);
        _objInvincibleLabel.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.BottomRight;
        _objInvincibleLabel.SetActive(false);
    }

    // 글자 한 줄 생성
    private GameObject CreateText(Transform _trParent, string _strText, float _fSize, float _fHeight)
    {
        GameObject objText = new GameObject("Text");
        objText.transform.SetParent(_trParent, false);
        TextMeshProUGUI text = objText.AddComponent<TextMeshProUGUI>();
        text.text = _strText;
        text.fontSize = _fSize;
        text.color = GOLD;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        if (FindFont() != null)
        {
            text.font = _font;
        }
        LayoutElement layout = objText.AddComponent<LayoutElement>();
        layout.preferredHeight = _fHeight;
        return objText;
    }

    // 가운데 메뉴 창 생성 (제목 포함, 닫힌 상태로 시작)
    private GameObject CreateMenu(string _strName, string _strTitle)
    {
        GameObject objMenu = new GameObject(_strName);
        objMenu.transform.SetParent(transform, false);
        Image imgBack = objMenu.AddComponent<Image>();
        imgBack.color = BACK_COLOR;
        Outline outline = objMenu.AddComponent<Outline>();
        outline.effectColor = GOLD;
        outline.effectDistance = new Vector2(2f, -2f);
        RectTransform trMenu = imgBack.rectTransform;
        trMenu.anchorMin = new Vector2(0.5f, 0.5f);
        trMenu.anchorMax = new Vector2(0.5f, 0.5f);
        trMenu.pivot = new Vector2(0.5f, 0.5f);
        trMenu.sizeDelta = new Vector2(360f, 470f);

        VerticalLayoutGroup group = objMenu.AddComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset(24, 24, 20, 24);
        group.spacing = 12f;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;

        CreateText(objMenu.transform, _strTitle, 30f, 50f);
        objMenu.SetActive(false);
        return objMenu;
    }

    // 메뉴 버튼 생성
    private void CreateButton(Transform _trParent, string _strLabel, UnityAction _action)
    {
        GameObject objButton = new GameObject("Button_" + _strLabel);
        objButton.transform.SetParent(_trParent, false);
        Image imgButton = objButton.AddComponent<Image>();
        imgButton.color = new Color(0.18f, 0.15f, 0.12f, 1f);
        Button button = objButton.AddComponent<Button>();
        button.targetGraphic = imgButton;
        button.onClick.AddListener(_action);
        LayoutElement layout = objButton.AddComponent<LayoutElement>();
        layout.preferredHeight = 60f;

        GameObject objText = CreateText(objButton.transform, _strLabel, 26f, 60f);
        RectTransform trText = objText.GetComponent<RectTransform>();
        trText.anchorMin = Vector2.zero;
        trText.anchorMax = Vector2.one;
        trText.offsetMin = Vector2.zero;
        trText.offsetMax = Vector2.zero;
    }
}
