/*
 * DroppedItemModelFitter.cs
 * 바닥에 떨어진 아이템 모델 크기 맞추기 — 모델마다 제각각인 크기를 같은 크기로 줄이거나 키우고 가운데로 옮긴다
 * DroppedItem 프리팹에 같이 붙여서 쓴다 (DroppedItem.cs 는 건드리지 않음)
 * 모델이 생기면 임시 구슬(MeshRenderer)은 숨기고, 모델이 없으면 구슬을 그대로 보여준다
 * 방향은 아이템 프리팹(Prefab3D) 맨 위 오브젝트에 아트팀이 정해둔 회전을 따른다 (DroppedItem 이 0 으로 덮어쓰는 것을 되돌림)
 * 담당: 김보민
 */

using System.Reflection;
using UnityEngine;

public class DroppedItemModelFitter : MonoBehaviour
{
    [Header("크기")]
    [Tooltip("모델의 가장 긴 변 길이 (월드 단위). 모든 드롭 아이템이 이 크기로 맞춰진다")]
    [SerializeField] private float targetSize = 0.8f;

    [Tooltip("무기의 가장 긴 변 길이 (월드 단위). 칼은 가늘고 길어서 따로 크게 잡는다")]
    [SerializeField] private float weaponTargetSize = 1.6f;

    [Tooltip("모델 중심을 바닥에서 얼마나 띄울지 (월드 단위)")]
    [SerializeField] private float heightOffset = 0.3f;

    [Header("방향")]
    [Tooltip("아이템 프리팹 맨 위 오브젝트의 회전을 그대로 쓴다 (프리팹에서 세워둔 방향)")]
    [SerializeField] private bool usePrefabRotation = true;

    [Tooltip("모든 드롭 아이템에 추가로 더할 회전 (도 단위)")]
    [SerializeField] private Vector3 extraRotation = Vector3.zero;

    [Header("임시 구슬")]
    [Tooltip("모델이 있으면 DroppedItem 자체의 구슬 모양을 숨긴다")]
    [SerializeField] private bool hidePlaceholder = true;

    [Header("대기")]
    [Tooltip("모델이 생길 때까지 기다리는 최대 프레임 수 (그 안에 없으면 구슬만 보임)")]
    [SerializeField] private int maxWaitFrames = 10;

    private bool _bFitted = false;
    private int _nWaitedFrames = 0;
    private Renderer _placeholderRenderer = null;

    private void Awake()
    {
        _placeholderRenderer = GetComponent<Renderer>();
    }

    // DroppedItem 이 모델을 만든 뒤에 맞추도록 LateUpdate 에서 확인한다
    private void LateUpdate()
    {
        if (_bFitted == true)
        {
            return;
        }

        Transform model = FindModel();
        if (model == null)
        {
            _nWaitedFrames = _nWaitedFrames + 1;
            if (_nWaitedFrames >= maxWaitFrames)
            {
                // 모델이 없는 아이템은 구슬만 보이게 두고 끝낸다
                _bFitted = true;
            }
            return;
        }

        FitModel(model);
        _bFitted = true;
    }

    // DroppedItem 이 Instantiate 한 자식 모델 찾기 (첫 번째 자식)
    private Transform FindModel()
    {
        if (transform.childCount == 0)
        {
            return null;
        }
        return transform.GetChild(0);
    }

    // 모델 크기와 위치 맞추기
    private void FitModel(Transform model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return;
        }

        // 방향 먼저 맞추기 (크기 계산이 방향에 따라 달라지므로)
        Quaternion baseRotation = Quaternion.identity;
        if (usePrefabRotation == true)
        {
            baseRotation = GetPrefabRotation();
        }
        model.localRotation = baseRotation * Quaternion.Euler(extraRotation);

        // 루트 기준(회전 영향 없이) 모델의 크기 계산
        Bounds localBounds = GetBoundsInRootSpace(renderers);
        Vector3 rootScale = transform.lossyScale;
        float sizeX = localBounds.size.x * Mathf.Abs(rootScale.x);
        float sizeY = localBounds.size.y * Mathf.Abs(rootScale.y);
        float sizeZ = localBounds.size.z * Mathf.Abs(rootScale.z);
        float maxSize = Mathf.Max(sizeX, Mathf.Max(sizeY, sizeZ));

        if (maxSize <= 0.0001f)
        {
            return;
        }

        // 크기 맞추기 (무기는 따로)
        float wantSize = targetSize;
        ItemData data = GetItemData();
        if (data is WeaponData)
        {
            wantSize = weaponTargetSize;
        }
        float factor = wantSize / maxSize;
        model.localScale = model.localScale * factor;

        // 크기를 바꾼 뒤 다시 계산해서 가운데로 옮기기
        Bounds fittedBounds = GetBoundsInRootSpace(renderers);
        Vector3 centerOffset = fittedBounds.center;
        model.localPosition = model.localPosition - centerOffset;

        // 바닥에서 띄우기 (루트 스케일을 나눠 월드 높이로 맞춤)
        float scaleY = Mathf.Abs(rootScale.y);
        if (scaleY > 0.0001f)
        {
            model.localPosition = model.localPosition + new Vector3(0f, heightOffset / scaleY, 0f);
        }

        if (hidePlaceholder == true && _placeholderRenderer != null)
        {
            _placeholderRenderer.enabled = false;
        }
    }

    // 이 드롭 아이템의 원본 프리팹(Prefab3D) 맨 위 회전값 (못 찾으면 회전 없음)
    private Quaternion GetPrefabRotation()
    {
        ItemData data = GetItemData();
        if (data == null || data.Prefab3D == null)
        {
            return Quaternion.identity;
        }
        return data.Prefab3D.transform.localRotation;
    }

    // 이 드롭 아이템의 데이터 (못 찾으면 null)
    // 위험: DroppedItem 의 private 필드 _itemInstance 를 이름으로 읽는다. 이름이 바뀌면 null 로 동작 (기본 크기, 회전 없음)
    private ItemData GetItemData()
    {
        DroppedItem dropped = GetComponent<DroppedItem>();
        if (dropped == null)
        {
            return null;
        }

        FieldInfo field = typeof(DroppedItem).GetField("_itemInstance", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field == null)
        {
            return null;
        }

        ItemInstance instance = field.GetValue(dropped) as ItemInstance;
        if (instance == null)
        {
            return null;
        }
        return instance.Data;
    }

    // 렌더러들의 월드 경계 상자를 루트 로컬 좌표로 바꿔 합친다
    private Bounds GetBoundsInRootSpace(Renderer[] renderers)
    {
        bool bHasBounds = false;
        Bounds result = new Bounds(Vector3.zero, Vector3.zero);

        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds worldBounds = renderers[i].bounds;
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;

            for (int corner = 0; corner < 8; corner++)
            {
                float x = (corner & 1) == 0 ? min.x : max.x;
                float y = (corner & 2) == 0 ? min.y : max.y;
                float z = (corner & 4) == 0 ? min.z : max.z;
                Vector3 local = transform.InverseTransformPoint(new Vector3(x, y, z));

                if (bHasBounds == false)
                {
                    result = new Bounds(local, Vector3.zero);
                    bHasBounds = true;
                }
                else
                {
                    result.Encapsulate(local);
                }
            }
        }

        return result;
    }
}
