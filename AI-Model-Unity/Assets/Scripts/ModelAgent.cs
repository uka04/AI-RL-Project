using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class ModelAgent : Agent
{
    private Rigidbody rb;
    private Transform target;

    private float previousDistanceToTarget;

    public float moveForce = 10f;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        target = GameObject.Find("Target").transform;

        MaxStep = 500;
    }

    public override void OnEpisodeBegin()
    {
        // 모델 초기화
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.localPosition = new Vector3(0f, 0.5f, 0f);

        // 목표물 위치 무작위 설정
        float randomX = Random.Range(-4f, 4f);
        float randomZ = Random.Range(-4f, 4f);

        target.localPosition = new Vector3(
            randomX, 0.5f, randomZ
        );

        // 새 에피소드의 최초 거리 저장
        previousDistanceToTarget = GetDistanceToTarget();
    }

    // 모델이 현재 상황을 관찰하는 함수
    public override void CollectObservations(VectorSensor sensor)
    {
        // 목표물까지의 상대 위치
        Vector3 direction = target.localPosition
                          - transform.localPosition;

        sensor.AddObservation(direction / 10f);

        // 현재 이동 속도
        sensor.AddObservation(rb.linearVelocity.x / 10f);
        sensor.AddObservation(rb.linearVelocity.z / 10f);
    }

    // 목표물까지의 거리 계산
    private float GetDistanceToTarget()
    {
        Vector2 agentPosition = new Vector2(
            transform.localPosition.x,
            transform.localPosition.z
        );

        Vector2 targetPosition = new Vector2(
            target.localPosition.x,
            target.localPosition.z
        );

        return Vector2.Distance(agentPosition, targetPosition);
    }

    // AI가 선택한 행동을 실제 물리 움직임으로 변환하는 함수
    public override void OnActionReceived(ActionBuffers actions)
    {
        float moveX = actions.ContinuousActions[0];
        float moveZ = actions.ContinuousActions[1];

        Vector3 movement = new Vector3(moveX, 0f, moveZ);

        rb.AddForce(movement * moveForce);

        // 현재 Target까지의 거리 계산
        float currentDistance = GetDistanceToTarget();

        // 가까워졌으면 양수, 멀어졌으면 음수
        float distanceReward = previousDistanceToTarget - currentDistance;

        // 거리 변화에 따른 보상 지급
        AddReward(distanceReward * 0.1f);

        // 다음 비교를 위해 거리 갱신
        previousDistanceToTarget = currentDistance;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Target"))
        {
            AddReward(1.0f);
            EndEpisode();
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var actions = actionsOut.ContinuousActions;

        actions[0] = Input.GetAxis("Horizontal");
        actions[1] = Input.GetAxis("Vertical");
    }
}
