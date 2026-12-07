/*
 * EnemySpawnAppear.cs
 * 몬스터가 생길 때 갑자기 나타나지 않고 자연스럽게 커지며 등장하는 연출
 *  - 모델(애니메이터가 붙은 자식)만 0 에서 원래 크기까지 살짝 튀어 오르듯 키운다
 *  - 몬스터 몸(콜라이더, 길찾기)은 건드리지 않아서 이동과 판정에는 영향 없음
 *  - appearEffect 에 이펙트 프리팹을 넣으면 발밑에 같이 생겼다가 사라진다 (비워도 됨)
 *  - 몬스터 프리팹 루트에 붙인다 (메뉴 Yggdrasil/몬스터 등장 연출 붙이기)
 * 담당: 김보민
 */

using System.Collections;
using UnityEngine;

public class EnemySpawnAppear : MonoBehaviour
{
    [SerializeField] private float duration = 0.6f;         // 등장 시간(초)
    [SerializeField] private float overshoot = 1.6f;        // 튀어 오르는 정도 (0 이면 부드럽게만)
    [SerializeField] private GameObject appearEffect = null; // 등장 이펙트 (선택)
    [SerializeField] private float effectLifetime = 2f;     // 이펙트 지우기까지 시간(초)

    private Transform _visual;      // 크기를 바꿀 모델
    private Vector3 _visualScale;   // 원래 크기

    private void Awake()
    {
        _visual = FindVisual();
        if (_visual != null)
        {
            _visualScale = _visual.localScale;
            _visual.localScale = Vector3.zero;
        }
    }

    private void Start()
    {
        if (appearEffect != null)
        {
            GameObject fx = Instantiate(appearEffect, transform.position, Quaternion.identity);
            Destroy(fx, effectLifetime);
        }
        if (_visual != null)
        {
            StartCoroutine(Grow());
        }
    }

    // 꺼졌다 켜질 때 크기가 0 으로 남지 않게
    private void OnDisable()
    {
        if (_visual != null)
        {
            _visual.localScale = _visualScale;
        }
    }

    private IEnumerator Grow()
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            _visual.localScale = _visualScale * EaseOutBack(k);
            yield return null;
        }
        _visual.localScale = _visualScale;
    }

    // 끝에서 살짝 넘쳤다가 돌아오는 곡선
    private float EaseOutBack(float x)
    {
        float c1 = overshoot;
        float c3 = c1 + 1f;
        float a = x - 1f;
        return 1f + c3 * a * a * a + c1 * a * a;
    }

    // 애니메이터가 붙은 자식 모델 (루트에 있으면 렌더러를 가진 첫 자식)
    private Transform FindVisual()
    {
        Animator anim = GetComponentInChildren<Animator>(true);
        if (anim != null && anim.transform != transform)
        {
            return anim.transform;
        }
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.GetComponentInChildren<Renderer>(true) != null && child.GetComponentInChildren<Canvas>(true) == null)
            {
                return child;
            }
        }
        return null;
    }
}
