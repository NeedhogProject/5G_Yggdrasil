/*
 * WeaponGripOffset.cs
 * 무기마다 손에 쥐는 위치를 따로 정하는 컴포넌트 (무기 모델 프리팹 루트에 부착)
 *  - 무기 모델이 손(WeaponHolder)에 붙은 뒤, 무기의 긴 방향을 따라 미끄러뜨려 잡는 자리를 바꿈
 *  - 창은 자루 가운데쯤, 단검과 장검은 손잡이 쪽을 잡게 조절
 *  - 플레이 중에 인스펙터 값을 바꾸면 바로 반영됨 (맞춘 값은 프리팹에 다시 입력)
 * 내 캐릭터(PlayerEquipment)와 멀티 분신(NetworkPlayerAvatar) 모두 같은 프리팹을 쓰므로 둘 다 적용
 * 담당: 김보민 (12.08)
 */

using UnityEngine;

public class WeaponGripOffset : MonoBehaviour
{
    [Header("긴 방향으로 미끄러뜨리기")]
    [Tooltip("무기 길이 대비 비율. 0 이면 그대로, 0.3 이면 길이의 30% 만큼 이동. 반대로 가면 부호를 바꾸기")]
    [SerializeField][Range(-0.5f, 0.5f)] private float slideAlongLength = 0f;

    [Header("추가 조정 (손 기준)")]
    [SerializeField] private Vector3 extraPosition = Vector3.zero;
    [SerializeField] private Vector3 extraRotation = Vector3.zero;

    private Vector3 _vBasePosition;
    private Quaternion _qBaseRotation;
    private Vector3 _vLongAxis = Vector3.zero;   // 무기 루트 기준 가장 긴 방향
    private float _fLength = 0f;                  // 그 방향 길이
    private bool _bReady = false;

    private void Start()
    {
        // 손에 붙은 직후의 자리 (PlayerEquipment 가 0 으로 맞춤)
        _vBasePosition = transform.localPosition;
        _qBaseRotation = transform.localRotation;
        MeasureLength();
        _bReady = true;
        Apply();
    }

    // 플레이 중 인스펙터에서 값을 바꾸면 바로 반영
    private void OnValidate()
    {
        if (_bReady == true && Application.isPlaying == true)
        {
            Apply();
        }
    }

    // 무기 모델의 가장 긴 방향과 길이를 잼 (무기 루트 기준)
    private void MeasureLength()
    {
        bool bFound = false;
        Vector3 vMin = Vector3.zero;
        Vector3 vMax = Vector3.zero;
        Matrix4x4 toRoot = transform.worldToLocalMatrix;

        MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            if (filters[i].sharedMesh == null)
            {
                continue;
            }
            Encapsulate(filters[i].sharedMesh.bounds, toRoot * filters[i].transform.localToWorldMatrix, ref bFound, ref vMin, ref vMax);
        }
        SkinnedMeshRenderer[] skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i].sharedMesh == null)
            {
                continue;
            }
            Encapsulate(skins[i].sharedMesh.bounds, toRoot * skins[i].transform.localToWorldMatrix, ref bFound, ref vMin, ref vMax);
        }
        if (bFound == false)
        {
            return;
        }

        Vector3 vSize = vMax - vMin;
        if (vSize.x >= vSize.y && vSize.x >= vSize.z)
        {
            _vLongAxis = Vector3.right;
            _fLength = vSize.x;
        }
        else if (vSize.y >= vSize.z)
        {
            _vLongAxis = Vector3.up;
            _fLength = vSize.y;
        }
        else
        {
            _vLongAxis = Vector3.forward;
            _fLength = vSize.z;
        }
    }

    // 메쉬 상자의 꼭짓점 8개를 무기 루트 기준으로 바꿔 범위를 넓힘
    private static void Encapsulate(Bounds _bounds, Matrix4x4 _matrix, ref bool _bFound, ref Vector3 _vMin, ref Vector3 _vMax)
    {
        Vector3 c = _bounds.center;
        Vector3 e = _bounds.extents;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(
                c.x + ((i & 1) == 0 ? -e.x : e.x),
                c.y + ((i & 2) == 0 ? -e.y : e.y),
                c.z + ((i & 4) == 0 ? -e.z : e.z));
            Vector3 p = _matrix.MultiplyPoint3x4(corner);
            if (_bFound == false)
            {
                _vMin = p;
                _vMax = p;
                _bFound = true;
            }
            else
            {
                _vMin = Vector3.Min(_vMin, p);
                _vMax = Vector3.Max(_vMax, p);
            }
        }
    }

    // 잡는 자리 적용
    private void Apply()
    {
        Quaternion qExtra = Quaternion.Euler(extraRotation);
        Quaternion qRotation = _qBaseRotation * qExtra;

        // 무기 루트 기준 이동량을 손 기준으로 바꿈 (루트 크기 반영)
        Vector3 vSlideLocal = _vLongAxis * (_fLength * slideAlongLength);
        Vector3 vSlideScaled = Vector3.Scale(vSlideLocal, transform.localScale);
        transform.localRotation = qRotation;
        transform.localPosition = _vBasePosition + qRotation * vSlideScaled + extraPosition;
    }
}
