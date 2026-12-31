using UnityEngine;
using Unity.MLAgents;

public class LocomotionEnvironment : MonoBehaviour
{
    [Header("Terrain Randomization Settings")]
    public TerrainRandomizer terrainRandomizer;

    public bool randomizeTerrainOnEpisodeBegin = true;

    public void ResetEnvironment()
    {
        if (randomizeTerrainOnEpisodeBegin &&
            terrainRandomizer != null)
        {
            terrainRandomizer.RandomizeTerrainTransforms();
        }
    }

    [Header("Spawn Settings")]
    public Transform agentSpawnPoint;

    public bool randomizePosition = true;
    public bool randomizeRotation = true;

    public Vector2 spawnRange = new Vector2(3f, 3f);

    public Vector3 GetSpawnPosition()
    {
        Vector3 position = agentSpawnPoint.position;

        if (randomizePosition)
        {
            Vector3 offset = new Vector3(
                Random.Range(-spawnRange.x, spawnRange.x),
                0f,
                Random.Range(-spawnRange.y, spawnRange.y)
            );

            position += agentSpawnPoint.TransformDirection(offset);
        }

        return position;
    }

    public Quaternion GetSpawnRotation()
    {
        Quaternion spawnRotation = agentSpawnPoint.rotation;

        // 기존 수평 방향 랜덤화
        if (randomizeRotation)
        {
            spawnRotation = Quaternion.AngleAxis(
                Random.Range(0f, 360f),
                Vector3.up
            ) * spawnRotation;
        }

        // 몸체 자세 랜덤화
        if (randomizeBodyPose)
        {
            spawnRotation =
                GetRandomBodyPoseRotation() * spawnRotation;
        }

        return spawnRotation;
    }

    private Quaternion GetRandomBodyPoseRotation()
    {
        // 확률 범위 보정
        float tiltedProbability =
            Mathf.Clamp01(tiltedPoseProbability);

        float invertedProbability =
            Mathf.Clamp(
                invertedPoseProbability,
                0f,
                1f - tiltedProbability
            );

        float randomValue = Random.value;
        float angle;

        // 기울어진 자세
        if (randomValue < tiltedProbability)
        {
            angle = Random.Range(
                minTiltAngle,
                maxTiltAngle
            );
        }
        // 뒤집힌 자세
        else if (
            randomValue < tiltedProbability + invertedProbability
        )
        {
            angle = Random.Range(
                minInvertedAngle,
                maxInvertedAngle
            );
        }
        // 정상 자세
        else
        {
            return Quaternion.identity;
        }

        // 임의의 수평 회전축 생성
        Vector3 rotationAxis =
            Quaternion.AngleAxis(
                Random.Range(0f, 360f),
                Vector3.up
            ) * Vector3.right;

        return Quaternion.AngleAxis(angle, rotationAxis);
    }

    [Header("Body Pose Randomization Settings")]
    public bool randomizeBodyPose = false;  // 몸체 자세 랜덤화 활성화

    [Range(0f, 1f)]
    public float tiltedPoseProbability = 0.1f;  // 기울어진 자세 생성 확률

    [Range(0f, 1f)]
    public float invertedPoseProbability = 0.05f;  // 뒤집힌 자세 생성 확률

    [Range(0f, 180f)]
    public float minTiltAngle = 30f; // 최소 기울기 각도

    [Range(0f, 180f)]
    public float maxTiltAngle = 90f; // 최대 기울기 각도

    [Range(0f, 180f)]
    public float minInvertedAngle = 150f; // 최소 뒤집힌 각도

    [Range(0f, 180f)]
    public float maxInvertedAngle = 180f; // 최대 뒤집힌 각도

    [Header("Spawn Height Correction Settings")]
    public bool useSpawnHeightCorrection = true;  // 스폰 높이 보정 기능 활성화 여부

    public Collider groundCollider;  // 기준 지면 collieder

    [Min(0f)]
    public float spawnGroundClearance = 0.05f;  // 지면과의 신체 사이의 최소 간격

    [Header("Joint Randomization Settings")]
    public bool randomizeJointPose = true;

    [Range(0f, 15f)]
    public float jointRandomAngle = 5f;

    [Header("Episode Settings")]
    [Min(1)]
    public int maxEpisodeSteps = 5000;
    public bool endOnFall = true;
    public float fallHeight = -5f;

    [Header("Overturn Settings")]
    public bool endOnOverturn = true;   // 전복 시 Episode 종료 여부

    [Range(90f, 180f)]
    public float overturnAngle = 120f;  // 전복으로 판단할 몸체 기울기

    [Min(0f)]
    public float overturnDuration = 1f; // 전복 상태가 유지되어야 하는 시간 (초)

    [Min(0f)]
    public float overturnPenalty = 2f;  // 전복 실패 시 부여할 패널티

    public void ConfigureAgent(Agent agent)
    {
        agent.MaxStep = maxEpisodeSteps;
    }

    public bool IsFall(Vector3 bodyPosition)
    {
        if (!endOnFall)
            return false;

        Vector3 localPosition =
            transform.InverseTransformPoint(bodyPosition);

        return localPosition.y < fallHeight;
    }

    public bool IsOverturned(Transform body)
    {
        if (!endOnOverturn)
            return false;

        float threshold = Mathf.Cos(
            overturnAngle * Mathf.Deg2Rad
        );

        float upDot = Vector3.Dot(
            body.up,
            Vector3.up
        );

        return upDot <= threshold;
    }

    [Header("Movement Goal Settings")]
    [Min(0f)]
    public float minTargetSpeed = 0.5f;

    [Min(0f)]
    public float maxTargetSpeed = 5f;

    [Header("Dynamic Goal Settings")]
    public bool useDynamicGoal = true;  // 동적 목표 변경 기능 활성화 여부

    [Min(0.1f)] public float minGoalDuration = 3f;  // 목표 유지 최소 시간
    [Min(0.1f)] public float maxGoalDuration = 8f;  // 목표 유지 최대 시간

    [Header("Boundary Goal Settings")]
    public bool useBoundaryGoalCorrection = true;   // 경계 목표 보정 기능 활성화 여부

    [Min(0f)]
    public float boundaryMargin = 6f;   // Ground 끝에서 확보할 안전 거리

    [Min(0.1f)]
    public float goalPredictionTime = 2f;   // 목표 속도로 이동했을 때 위치 예측 시간

    [Min(1)]
    public int maxGoalGenerationAttempts = 16;

    public bool ShouldCorrectBoundaryGoal(
    Vector3 bodyPosition,
    Vector3 targetVelocity)
    {
        if (!useBoundaryGoalCorrection || groundCollider == null)
            return false;

        Bounds bounds = groundCollider.bounds;

        float minX = bounds.min.x + boundaryMargin;
        float maxX = bounds.max.x - boundaryMargin;

        float minZ = bounds.min.z + boundaryMargin;
        float maxZ = bounds.max.z - boundaryMargin;

        // 안전 범위가 유효하지 않으면 보정하지 않음
        if (minX >= maxX || minZ >= maxZ)
            return false;

        // 목표 속도를 기준으로 미래 위치 예측
        Vector3 predictedPosition =
            bodyPosition + targetVelocity * goalPredictionTime;

        // X축 경계 판단
        if (targetVelocity.x > 0f && predictedPosition.x > maxX)
            return true;

        if (targetVelocity.x < 0f && predictedPosition.x < minX)
            return true;

        // Z축 경계 판단
        if (targetVelocity.z > 0f && predictedPosition.z > maxZ)
            return true;

        if (targetVelocity.z < 0f && predictedPosition.z < minZ)
            return true;

        return false;
    }

    public Vector3 GetSafeTargetVelocity(Vector3 bodyPosition)
    {
        // 경계 보정 기능이 비활성화된 경우
        if (!useBoundaryGoalCorrection || groundCollider == null)
            return GetRandomTargetVelocity();

        // 안전한 무작위 이동 목표 탐색
        for (int i = 0; i < maxGoalGenerationAttempts; i++)
        {
            Vector3 targetVelocity = GetRandomTargetVelocity();

            if (!ShouldCorrectBoundaryGoal(
                bodyPosition, targetVelocity))
            {
                return targetVelocity;
            }
        }

        // 안전한 목표를 찾지 못한 경우 중심 방향 사용
        Vector3 direction =
            groundCollider.bounds.center - bodyPosition;

        direction.y = 0f;

        float speed = Random.Range(
            minTargetSpeed, maxTargetSpeed);

        Vector3 fallbackVelocity =
            direction.normalized * speed;

        // 중심 방향도 안전하지 않다면 정지
        if (ShouldCorrectBoundaryGoal(
            bodyPosition, fallbackVelocity))
        {
            return Vector3.zero;
        }

        return fallbackVelocity;
    }

    [Header("Stop Goal Settings")]
    public bool useStopGoal = true;     // 정지 명령 기능 활성화 여부

    [Range(0f, 1f)]
    public float stopGoalProbability = 0.1f;    // 정지 명령 발생 확률

    [Min(0.1f)]
    public float minStopDuration = 3f;  // 정지 명령 최소 유지 시간

    [Min(0.1f)]
    public float maxStopDuration = 5f;  // 정지 명령 최대 유지 시간

    public Vector3 GetRandomTargetVelocity()
    {
        float angle = Random.Range(0f, 360f); // 무작위 이동 방향 생성

        Vector3 direction =
            Quaternion.AngleAxis(angle, Vector3.up) // Y축 기준 회전 생성
            * Vector3.forward;                      // 회전 시킬 기준 방향

        float speed = Random.Range(  // 무작위 목표 속도 생성
            minTargetSpeed,                         
            maxTargetSpeed
        );

        return direction * speed;    // 최종 목표 이동 벡터 반환
    }

    public float GetRandomGoalDuration()
    {
        float minDuration = Mathf.Max(0.1f, minGoalDuration);
        float maxDuration = Mathf.Max(minDuration, maxGoalDuration);

        return Random.Range(minDuration, maxDuration);  // 무작위 목표 유지 시간 반환
    }

    public float GetRandomStopDuration()
    {
        float minDuration = Mathf.Max(0.1f, minStopDuration);
        float maxDuration = Mathf.Max(minDuration, maxStopDuration);

        return Random.Range(minDuration, maxDuration);
    }

    [Header("Reward Settings")]

    [Min(0.01f)]
    public float velocityTolerance = 2f;

    [Min(0f)]
    public float movementRewardScale = 1f;

    [Min(0f)]
    public float fallPenalty = 1f;

    [Header("Body Contact Penalty Settings")]
    public bool useBodyContactPenalty = true;

    [Min(0f)]
    public float bodyContactPenaltyPerSecond = 0.1f;

    [Header("Ground Detection Settings")]
    public LayerMask groundLayerMask;   // 감지할 지면 layer

    [Min(0.1f)]
    public float groundRaycastHeight = 30f; // 생성 기준 위치보다 높은 raycast 시작 높이

    [Min(0.1f)]
    public float groundRaycastDistance = 60f; // 아래방향 최대 탐색 거리

    public bool TryGetGroundHeight(
    Vector3 position, out float groundHeight)
    {
        Vector3 rayOrigin = new Vector3(
            position.x,
            agentSpawnPoint.position.y + groundRaycastHeight,
            position.z
        );

        if (Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            groundRaycastDistance,
            groundLayerMask,
            QueryTriggerInteraction.Ignore))
        {
            groundHeight = hit.point.y;
            return true;
        }

        groundHeight = 0f;
        return false;
    }
}