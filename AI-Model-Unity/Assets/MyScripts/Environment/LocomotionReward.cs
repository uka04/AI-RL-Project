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

    public static float CalculateVelocityReward(
        Vector3 actualVelocity,
        Vector3 targetVelocity,
        float tolerance)
    {
        // 수평 이동만 평가
        actualVelocity.y = 0f;
        targetVelocity.y = 0f;

        float errorSquared =
            (targetVelocity - actualVelocity).sqrMagnitude;

        tolerance = Mathf.Max(tolerance, 0.0001f);

        return Mathf.Exp(
            -errorSquared / (tolerance * tolerance)
        );
    }
}