using UnityEngine;
using Unity.MLAgents;

public class LocomotionEnvironment : MonoBehaviour
{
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
        if (randomizeRotation)
        {
            return Quaternion.AngleAxis(
                Random.Range(0f, 360f),
                Vector3.up
            ) * agentSpawnPoint.rotation;
        }

        return agentSpawnPoint.rotation;
    }

    [Header("Joint Randomization Settings")]
    public bool randomizeJointPose = true;

    [Range(0f, 15f)]
    public float jointRandomAngle = 5f;

    [Header("Episode Settings")]
    [Min(1)]
    public int maxEpisodeSteps = 5000;
    public bool endOnFall = true;
    public float fallHeight = -5f;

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

    [Header("Movement Goal Settings")]
    [Min(0f)]
    public float minTargetSpeed = 0.5f;

    [Min(0f)]
    public float maxTargetSpeed = 5f;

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

    [Header("Reward Settings")]

    [Min(0.01f)]
    public float velocityTolerance = 2f;

    [Min(0f)]
    public float movementRewardScale = 1f;

    [Min(0f)]
    public float fallPenalty = 1f;
}