
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class ModelAgent : Agent
{
    private Rigidbody rb;
    private Transform target;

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

    // AI가 선택한 행동을 실제 물리 움직임으로 변환하는 함수
    public override void OnActionReceived(ActionBuffers actions)
    {
        float moveX = actions.ContinuousActions[0];
        float moveZ = actions.ContinuousActions[1];

        Vector3 movement = new Vector3(moveX, 0f, moveZ);

        rb.AddForce(movement * moveForce);

        // 매 행동마다 작은 시간 비용 부여
        AddReward(-0.001f);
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
