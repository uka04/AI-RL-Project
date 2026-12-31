using UnityEngine;
using Unity.MLAgentsExamples;

public static class LocomotionBodyReset
{

    public static void ResetPose(
        Rigidbody rootBody,
        Rigidbody[] bodyParts,
        Vector3 spawnPosition,
        Quaternion spawnRotation)
    {
        Vector3 originalPosition = rootBody.position;
        Quaternion originalRotation = rootBody.rotation;

        Quaternion rotationDelta =
            spawnRotation * Quaternion.Inverse(originalRotation);

        Vector3[] positions = new Vector3[bodyParts.Length];
        Quaternion[] rotations = new Quaternion[bodyParts.Length];

        // 모든 신체 부위의 새로운 위치와 회전 계산
        for (int i = 0; i < bodyParts.Length; i++)
        {
            Rigidbody rb = bodyParts[i];

            Vector3 offset = rb.position - originalPosition;

            positions[i] =
                spawnPosition + rotationDelta * offset;

            rotations[i] =
                rotationDelta * rb.rotation;
        }

        // 계산된 위치와 회전 적용
        for (int i = 0; i < bodyParts.Length; i++)
        {
            Rigidbody rb = bodyParts[i];

            rb.position = positions[i];
            rb.rotation = rotations[i];

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    // 관절이 있는 신체 부위 초기화
    public static void ResetJointDrives(
    JointDriveController controller)
    {
        foreach (var bodyPart in controller.bodyPartsList)
        {
            if (bodyPart.joint == null)
                continue;

            bodyPart.joint.targetRotation = Quaternion.identity;

            bodyPart.currentEularJointRotation = Vector3.zero;

            bodyPart.currentXNormalizedRot = Mathf.InverseLerp(
                bodyPart.joint.lowAngularXLimit.limit,
                bodyPart.joint.highAngularXLimit.limit,
                0f
            );

            bodyPart.currentYNormalizedRot = Mathf.InverseLerp(
                -bodyPart.joint.angularYLimit.limit,
                bodyPart.joint.angularYLimit.limit,
                0f
            );

            bodyPart.currentZNormalizedRot = Mathf.InverseLerp(
                -bodyPart.joint.angularZLimit.limit,
                bodyPart.joint.angularZLimit.limit,
                0f
            );

            bodyPart.SetJointStrength(-1f);
        }
    }

    // 관절이 있는 신체 부위 랜덤화
    public static void RandomizeJointPose(
    JointDriveController controller,
    float maxAngle)
    {
        foreach (var bodyPart in controller.bodyPartsList)
        {
            ConfigurableJoint joint = bodyPart.joint;

            if (joint == null)
                continue;

            Rigidbody rb = bodyPart.rb;

            // 관절의 월드 좌표상 연결 지점
            Vector3 scaledAnchor = Vector3.Scale(
                joint.anchor,
                rb.transform.lossyScale
            );

            Vector3 anchorPosition =
                rb.position + rb.rotation * scaledAnchor;

            // 관절의 회전축
            Vector3 xAxis = joint.axis.normalized;

            Vector3 zAxis = Vector3.Cross(
                xAxis, joint.secondaryAxis
            ).normalized;

            Vector3 yAxis = Vector3.Cross(
                zAxis, xAxis
            ).normalized;

            float xAngle = 0f;
            float yAngle = 0f;

            // X축 랜덤 각도
            if (joint.angularXMotion ==
                ConfigurableJointMotion.Limited)
            {
                xAngle = Random.Range(
                    Mathf.Max(-maxAngle,
                        joint.lowAngularXLimit.limit),
                    Mathf.Min(maxAngle,
                        joint.highAngularXLimit.limit)
                );
            }

            // Y축 랜덤 각도
            if (joint.angularYMotion ==
                ConfigurableJointMotion.Limited)
            {
                float limit = Mathf.Min(
                    maxAngle, joint.angularYLimit.limit
                );

                yAngle = Random.Range(-limit, limit);
            }

            // 관절의 로컬 회전
            Quaternion localDelta =
                Quaternion.AngleAxis(xAngle, xAxis) *
                Quaternion.AngleAxis(yAngle, yAxis);

            // 월드 좌표계 회전으로 변환
            Quaternion worldDelta =
                rb.rotation * localDelta *
                Quaternion.Inverse(rb.rotation);

            // Anchor를 기준으로 위치와 회전 변경
            rb.position = anchorPosition +
                worldDelta * (rb.position - anchorPosition);

            rb.rotation = worldDelta * rb.rotation;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public static void CorrectSpawnHeight(
    Rigidbody[] bodyParts,
    Collider[] bodyColliders,
    float groundHeight,
    float clearance)
    {
        float lowestPoint = float.PositiveInfinity;

        // 전체 신체의 가장 낮은 지점 탐색
        foreach (Collider col in bodyColliders)
        {
            if (col == null ||
                !col.enabled ||
                !col.gameObject.activeInHierarchy ||
                col.isTrigger)
            {
                continue;
            }

            lowestPoint = Mathf.Min(
                lowestPoint,
                col.bounds.min.y
            );
        }

        // 유효한 Collider가 없는 경우
        if (float.IsPositiveInfinity(lowestPoint))
            return;

        // 필요한 높이 보정량 계산
        float heightOffset = Mathf.Max(
            0f,
            groundHeight + clearance - lowestPoint
        );

        if (heightOffset <= 0f)
            return;

        Vector3 offset = Vector3.up * heightOffset;

        // 전체 신체를 동일한 거리만큼 이동
        foreach (Rigidbody rb in bodyParts)
        {
            rb.position += offset;
        }
    }

    // 실제 지형에 따른 높이 보정
    public static void CorrectSpawnHeightOnTerrain(
    Rigidbody[] bodyParts,
    Collider[] bodyColliders,
    LocomotionEnvironment environment,
    float clearance)
    {
        float requiredOffset = 0f;

        foreach (Collider col in bodyColliders)
        {
            if (col == null ||
                !col.enabled ||
                !col.gameObject.activeInHierarchy ||
                col.isTrigger)
                continue;

            Bounds bounds = col.bounds;

            // Collider의 수평 범위를 3 x 3으로 검사
            for (int x = 0; x < 3; x++)
            {
                for (int z = 0; z < 3; z++)
                {
                    Vector3 samplePosition = new Vector3(
                        Mathf.Lerp(
                            bounds.min.x,
                            bounds.max.x,
                            x * 0.5f),
                        bounds.center.y,
                        Mathf.Lerp(
                            bounds.min.z,
                            bounds.max.z,
                            z * 0.5f)
                    );

                    if (environment.TryGetGroundHeight(
                        samplePosition, out float groundHeight))
                    {
                        float offset =
                            groundHeight + clearance - bounds.min.y;

                        requiredOffset = Mathf.Max(
                            requiredOffset, offset);
                    }
                }
            }
        }

        if (requiredOffset <= 0f)
            return;

        Vector3 positionOffset = Vector3.up * requiredOffset;

        foreach (Rigidbody rb in bodyParts)
        {
            rb.position += positionOffset;
        }
    }
}