using UnityEngine;
using Unity.MLAgentsExamples;
public enum BodyFailureType // body 상태 실패 유형
{
    None,
    Fall,
    Overturn
}

[DisallowMultipleComponent] // 동일 오브젝트에 컴포넌트 중복 추가 방지

public class BodyStateMonitor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform body;    // 신체 상태 판단의 기준이 되는 몸체
    private GroundContact m_BodyGroundContact;

    private LocomotionEnvironment m_Environment;    // 학습 환경 및 실패 조건 설정 참조

    // 상위 오브젝트에서 환경 컴포넌트 탐색
    private void Awake()
    {
        m_Environment =
            GetComponentInParent<LocomotionEnvironment>();

        m_BodyGroundContact =
        body.GetComponent<GroundContact>();
    }

    // 전복 지속시간 초기화
    public void ResetState()
    {
        m_OverturnTimer = 0f;
    }

    // 몸체 접촉 패널티 계산 함수 (직접 부여 X
    public float GetBodyContactPenalty(float deltaTime)
    {
        if (!m_Environment.useBodyContactPenalty)
            return 0f;

        if (m_BodyGroundContact == null)
            return 0f;

        if (!m_BodyGroundContact.touchingGround)
            return 0f;

        return -m_Environment.bodyContactPenaltyPerSecond
            * deltaTime;
    }

    public BodyFailureType CheckFailure(float deltaTime)
    {
        // 추락 검사
        if (m_Environment.IsFall(body.position))
        {
            return BodyFailureType.Fall;
        }

        // 전복 검사
        if (CheckOverturn(deltaTime))
        {
            return BodyFailureType.Overturn;
        }

        return BodyFailureType.None;
    }

    public float GetFailurePenalty(
    BodyFailureType failureType)
    {
        switch (failureType)
        {
            case BodyFailureType.Fall:
                return 0f;

            case BodyFailureType.Overturn:
                return GetOverturnPenalty();

            default:
                return 0f;
        }
    }
    [Header("Overturn Debug")]
    [SerializeField] private float m_OverturnTimer;

    public bool CheckOverturn(float deltaTime)
    {
        if (m_Environment.IsOverturned(body))
        {
            m_OverturnTimer += deltaTime;

            return m_OverturnTimer >=
                m_Environment.overturnDuration;
        }

        m_OverturnTimer = 0f;

        return false;
    }

    // 전복 패널티 반환 함수
    public float GetOverturnPenalty()
    {
        return -m_Environment.overturnPenalty;
    }
}