/*
 * KeyRingHUD.cs
 * 파티가 보유한 현재 층 열쇠를 화면 오른쪽 위에 아이콘으로 보여 준다 (누가 얻었든 공동 표시)
 * 열쇠마다 방향이 달라 방향별로 칸을 따로 만든다. 열쇠 아이콘이 없으면 방향 글자(북, 동, 남, 서)로 대신한다
 * 열쇠 목록은 PartyKeyRing 이 이미 파티 전원에게 맞춰 두므로 여기서는 그리기만 한다
 * 게임 시작 때 스스로 만들어지고 씬이 바뀌어도 유지된다 (씬에 배치할 필요 없음)
 * 담당: 정건희 (12.11)
 */

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KeyRingHUD : MonoBehaviour
{
    private const string FONT_NAME = "Eulyoo1945-Regular SDF";
    private const float ICON_SIZE = 64f;
    private const float ICON_GAP = 10f;
    private const float MARGIN_RIGHT = 32f;   // 화면 오른쪽에서 떨어진 거리
    private const float MARGIN_TOP = 32f;     // 화면 위에서 떨어진 거리

    private static readonly Color BACK_COLOR = new Color(0.07f, 0.06f, 0.05f, 0.85f);
    private static readonly Color GOLD = new Color(0.86f, 0.70f, 0.38f, 1f);

    private static KeyRingHUD s_instance;

    private RectTransform _trRow;
    private readonly List<GameObject> _listIcon = new List<GameObject>();
    private StemManager _stemManager;   // 층이 바뀌었는지 확인용
    private TMP_FontAsset _font;

    // 게임 시작 때 한 번 생성
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (s_instance != null)
        {
            return;
        }
        GameObject obj = new GameObject("KeyRingHUD");
        DontDestroyOnLoad(obj);
        s_instance = obj.AddComponent<KeyRingHUD>();
    }

    private void Awake()
    {
        BuildUI();
        PartyKeyRing.OnChanged += Refresh;
    }

    private void OnDestroy()
    {
        PartyKeyRing.OnChanged -= Refresh;
        if (s_instance == this)
        {
            s_instance = null;
        }
    }

    // 층(StemManager)이 바뀌면 그 층 열쇠로 다시 그림
    private void Update()
    {
        if (_stemManager != StemManager.Instance)
        {
            _stemManager = StemManager.Instance;
            Refresh();
        }
    }

    // 보유한 현재 층 열쇠를 방향 순서대로 다시 그림
    private void Refresh()
    {
        for (int i = 0; i < _listIcon.Count; i++)
        {
            Destroy(_listIcon[i]);
        }
        _listIcon.Clear();

        List<FloorKeyData> listKey = PartyKeyRing.GetCurrentFloorKeys();
        listKey.Sort((a, b) => ((int)a.KeyDirection).CompareTo((int)b.KeyDirection));

        for (int i = 0; i < listKey.Count; i++)
        {
            _listIcon.Add(CreateIcon(listKey[i]));
        }
    }

    // 열쇠 한 칸 (금색 테두리 바탕 위에 아이콘, 없으면 방향 글자)
    private GameObject CreateIcon(FloorKeyData _key)
    {
        GameObject objSlot = new GameObject("Key_" + _key.KeyDirection);
        objSlot.transform.SetParent(_trRow, false);
        Image imgBack = objSlot.AddComponent<Image>();
        imgBack.color = BACK_COLOR;
        imgBack.raycastTarget = false;
        Outline outline = objSlot.AddComponent<Outline>();
        outline.effectColor = GOLD;
        outline.effectDistance = new Vector2(2f, -2f);
        LayoutElement layout = objSlot.AddComponent<LayoutElement>();
        layout.preferredWidth = ICON_SIZE;
        layout.preferredHeight = ICON_SIZE;

        if (_key.itemIcon != null)
        {
            GameObject objIcon = new GameObject("Icon");
            objIcon.transform.SetParent(objSlot.transform, false);
            Image imgIcon = objIcon.AddComponent<Image>();
            imgIcon.sprite = _key.itemIcon;
            imgIcon.preserveAspect = true;
            imgIcon.raycastTarget = false;
            RectTransform trIcon = imgIcon.rectTransform;
            trIcon.anchorMin = Vector2.zero;
            trIcon.anchorMax = Vector2.one;
            trIcon.offsetMin = new Vector2(6f, 6f);
            trIcon.offsetMax = new Vector2(-6f, -6f);
            return objSlot;
        }

        GameObject objText = new GameObject("Direction");
        objText.transform.SetParent(objSlot.transform, false);
        TextMeshProUGUI text = objText.AddComponent<TextMeshProUGUI>();
        text.text = GetDirectionText(_key.KeyDirection);
        text.fontSize = 34f;
        text.color = GOLD;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        if (FindFont() != null)
        {
            text.font = _font;
        }
        RectTransform trText = text.rectTransform;
        trText.anchorMin = Vector2.zero;
        trText.anchorMax = Vector2.one;
        trText.offsetMin = Vector2.zero;
        trText.offsetMax = Vector2.zero;
        return objSlot;
    }

    private string GetDirectionText(KeyDirection _eDir)
    {
        switch (_eDir)
        {
            case KeyDirection.North:
                return "북";
            case KeyDirection.South:
                return "남";
            case KeyDirection.East:
                return "동";
            default:
                return "서";
        }
    }

    // 프로젝트 한글 글꼴 (KeyNoticeUI 와 같은 글꼴)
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

    // 캔버스와 오른쪽 위 가로 줄 생성
    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 850;   // HUD 위, 안내 카드(900) 아래

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject objRow = new GameObject("Row");
        objRow.transform.SetParent(transform, false);
        _trRow = objRow.AddComponent<RectTransform>();
        _trRow.anchorMin = new Vector2(1f, 1f);
        _trRow.anchorMax = new Vector2(1f, 1f);
        _trRow.pivot = new Vector2(1f, 1f);
        _trRow.anchoredPosition = new Vector2(-MARGIN_RIGHT, -MARGIN_TOP);
        _trRow.sizeDelta = new Vector2(ICON_SIZE * 4f + ICON_GAP * 3f, ICON_SIZE);

        HorizontalLayoutGroup group = objRow.AddComponent<HorizontalLayoutGroup>();
        group.childAlignment = TextAnchor.UpperRight;
        group.spacing = ICON_GAP;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = false;
        group.childForceExpandHeight = false;
    }
}
