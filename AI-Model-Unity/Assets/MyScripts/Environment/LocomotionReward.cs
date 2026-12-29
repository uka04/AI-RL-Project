using UnityEngine;

public static class LocomotionReward
{
    public static Vector3 GetCenterOfMassVelocity(
        Rigidbody[] bodyParts)
    {
        Vector3 totalVelocity = Vector3.zero;
        float totalMass = 0f;

        foreach (Rigidbody rb in bodyParts)
        {
            totalVelocity += rb.linearVelocity * rb.mass;
            totalMass += rb.mass;
        }

        if (totalMass <= 0f)
            return Vector3.zero;

        return totalVelocity / totalMass;
    }

    // 이동 보상 계산 함수
    public static float CalculateVelocityReward(
    Vector3 actualVelocity,
    Vector3 targetVelocity,
    float tolerance)
    {
        // 수평 이동 속도만 평가
        actualVelocity.y = 0f;
        targetVelocity.y = 0f;

        // 목표 속도와 실제 속도의 오차 제곱
        float errorSquared =
            (targetVelocity - actualVelocity).sqrMagnitude;

        // 0으로 나누는 상황 방지
        tolerance = Mathf.Max(tolerance, 0.0001f);

        // 정규화된 속도 오차
        float normalizedErrorSquared =
            errorSquared / (tolerance * tolerance);

        // 역수 기반 이동 보상
        return 1f / (1f + normalizedErrorSquared);
    }
}