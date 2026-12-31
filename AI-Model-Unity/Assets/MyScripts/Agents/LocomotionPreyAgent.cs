
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgentsExamples;
using Unity.MLAgents.Sensors;

[RequireComponent(typeof(JointDriveController))]
public class LocomotionPreyAgent : Agent
{
    // ==============================
    // Components
    // ==============================

    private LocomotionEnvironment m_Environment;
    private JointDriveController m_JdController;
    private OrientationCubeController m_OrientationCube;
    private MovementGoalVisualizer m_GoalVisualizer;
    private DistanceSensor m_DistanceSensor;
    private TerrainHeightSensor m_TerrainHeightSensor;
    private BodyStateMonitor m_BodyStateMonitor;

    private Rigidbody[] m_BodyRigidbodies;
    private Collider[] m_BodyColliders;

    // ==============================
    // Body Parts
    // ==============================

    [Header("Body Parts")]
    public Transform body;
    public Transform leg0;
    public Transform leg1;
    public Transform leg2;
    public Transform leg3;
    public Transform leg4;
    public Transform leg5;

    // ==============================
    // Movement Goal
    // ==============================

    [Header("Movement Goal")]
    [SerializeField] private Vector3 m_TargetVelocity;  // 현재 목표 이동 벡터
    [SerializeField] private float m_GoalTimeRemaining; // 현재 목표 남은 유지 시간
    [SerializeField] private bool m_IsStopGoal;         // 현재 명령이 정지 명령인지 여부

    // ==============================
    // Debug
    // ==============================

    [Header("Reward Debug")]
    [SerializeField] private Vector3 m_ActualVelocity;
    [SerializeField] private float m_VelocityReward;

    // ==============================
    // Initialization
    // ==============================

    public override void Initialize()
    {
        m_Environment =
            GetComponentInParent<LocomotionEnvironment>();

        m_JdController =
            GetComponent<JointDriveController>();

        m_OrientationCube =
            GetComponentInChildren<OrientationCubeController>();

        m_GoalVisualizer =
            GetComponent<MovementGoalVisualizer>();

        m_DistanceSensor =
            GetComponent<DistanceSensor>();

        m_TerrainHeightSensor =
            GetComponent<TerrainHeightSensor>();

        m_BodyStateMonitor = 
            GetComponent<BodyStateMonitor>();

        // 신체 및 관절 등록
        m_JdController.SetupBodyPart(body);
        m_JdController.SetupBodyPart(leg0);
        m_JdController.SetupBodyPart(leg1);
        m_JdController.SetupBodyPart(leg2);
        m_JdController.SetupBodyPart(leg3);
        m_JdController.SetupBodyPart(leg4);
        m_JdController.SetupBodyPart(leg5);

        m_Environment.ConfigureAgent(this);

        // Rigidbody 참조 저장
        m_BodyRigidbodies =
            new Rigidbody[m_JdController.bodyPartsList.Count];

        for (int i = 0; i < m_BodyRigidbodies.Length; i++)
        {
            m_BodyRigidbodies[i] =
                m_JdController.bodyPartsList[i].rb;
        }

        // 신체 Collider 배열 저장
        m_BodyColliders = GetComponentsInChildren<Collider>();
    }

    public override void OnEpisodeBegin()
    {
        // 전복 지속 시간 초기화
        m_BodyStateMonitor.ResetState();

        // 환경 초기화
        m_Environment.ResetEnvironment();

        // 기본 신체 자세 복원
        foreach (var bodyPart in m_JdController.bodyPartsDict.Values)
        {
            bodyPart.Reset(bodyPart);
        }

        // 관절 구동 상태 초기화
        LocomotionBodyReset.ResetJointDrives(m_JdController);

        Physics.SyncTransforms();

        // 시작 위치 및 방향 생성
        Vector3 spawnPosition =
            m_Environment.GetSpawnPosition();

        Quaternion spawnRotation =
            m_Environment.GetSpawnRotation();

        // 전체 신체 이동 및 회전
        LocomotionBodyReset.ResetPose(
            m_JdController.bodyPartsDict[body].rb,
            m_BodyRigidbodies,
            spawnPosition,
            spawnRotation
        );

        // 초기 관절 자세 랜덤화
        if (m_Environment.randomizeJointPose)
        {
            LocomotionBodyReset.RandomizeJointPose(
                m_JdController,
                m_Environment.jointRandomAngle
            );
        }

        Physics.SyncTransforms();

        // 초기 생성 높이 보정
        if (m_Environment.useSpawnHeightCorrection)
        {
            LocomotionBodyReset.CorrectSpawnHeightOnTerrain(
                m_BodyRigidbodies,
                m_BodyColliders,
                m_Environment,
                m_Environment.spawnGroundClearance
            );

            Physics.SyncTransforms();
        }

        GenerateNewMovementGoal(forceMovement: true);

        UpdateOrientationObjects();
    }

    // ==============================
    // Observations
    // ==============================

    public override void CollectObservations(VectorSensor sensor)
    {
        var cubeTransform = m_OrientationCube.transform;
        var bodyRb = m_JdController.bodyPartsDict[body].rb;

        // 목표 이동 속도
        Vector3 localTargetVelocity =
            cubeTransform.InverseTransformDirection(
                m_TargetVelocity
            );

        sensor.AddObservation(
            localTargetVelocity /
            Mathf.Max(m_Environment.maxTargetSpeed, 0.0001f)
        );

        // 몸체 각속도
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(
                bodyRb.angularVelocity
            ) / 50f
        );

        // 몸체 기울기
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(body.up)
        );

        // 지면까지의 거리
        RaycastHit hit;
        float maxRaycastDist = 10f;

        if (Physics.Raycast(
            body.position,
            Vector3.down,
            out hit,
            maxRaycastDist))
        {
            sensor.AddObservation(
                hit.distance / maxRaycastDist
            );
        }
        else
        {
            sensor.AddObservation(1f);
        }

        // 신체 및 관절 상태
        foreach (var bodyPart in m_JdController.bodyPartsList)
        {
            CollectObservationBodyPart(bodyPart, sensor);
        }

        // 주변 환경 거리
        float[] distances = m_DistanceSensor.Scan();

        for (int i = 0; i < distances.Length; i++)
        {
            sensor.AddObservation(distances[i]);
        }

        // 실제 질량 중심 이동 속도
        Vector3 actualVelocity =
            LocomotionReward.GetCenterOfMassVelocity(
                m_BodyRigidbodies
            );

        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(
                actualVelocity
            )
        );

        // 하향 지형 감지
        m_TerrainHeightSensor.Scan();

        // 주변 상대 높이
        foreach (float height in
            m_TerrainHeightSensor.NormalizedHeights)
        {
            sensor.AddObservation(height);
        }

        // 주변 표면 감지 여부
        foreach (bool detected in
            m_TerrainHeightSensor.HitDetected)
        {
            sensor.AddObservation(detected);
        }

        // 기준 지면 감지 여부
        sensor.AddObservation(
            m_TerrainHeightSensor.ReferenceDetected
        );
    }

    public void CollectObservationBodyPart(
        BodyPart bp,
        VectorSensor sensor)
    {
        // 지면 접촉 여부
        sensor.AddObservation(bp.groundContact.touchingGround);

        if (bp.rb.transform != body)
        {
            // 관절 구동력
            sensor.AddObservation(
                bp.currentStrength /
                m_JdController.maxJointForceLimit
            );

            // 몸체 기준 상대 회전
            Quaternion relativeRotation =
                Quaternion.Inverse(body.rotation) *
                bp.rb.rotation;

            sensor.AddObservation(relativeRotation);

            // 몸체 기준 상대 각속도
            Vector3 relativeAngularVelocity =
                bp.rb.angularVelocity -
                m_JdController.bodyPartsDict[body].rb.angularVelocity;

            sensor.AddObservation(
                body.InverseTransformDirection(
                    relativeAngularVelocity
                ) / 50f
            );
        }
    }

    // ==============================
    // Actions
    // ==============================

    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
        var bpDict = m_JdController.bodyPartsDict;
        var continuousActions = actionBuffers.ContinuousActions;

        int i = -1;

        // 다리 6개의 목표 회전
        bpDict[leg0].SetJointTargetRotation(
            continuousActions[++i], continuousActions[++i], 0);

        bpDict[leg1].SetJointTargetRotation(
            continuousActions[++i], continuousActions[++i], 0);

        bpDict[leg2].SetJointTargetRotation(
            continuousActions[++i], continuousActions[++i], 0);

        bpDict[leg3].SetJointTargetRotation(
            continuousActions[++i], continuousActions[++i], 0);

        bpDict[leg4].SetJointTargetRotation(
            continuousActions[++i], continuousActions[++i], 0);

        bpDict[leg5].SetJointTargetRotation(
            continuousActions[++i], continuousActions[++i], 0);

        // 다리 6개의 관절 구동력
        bpDict[leg0].SetJointStrength(continuousActions[++i]);
        bpDict[leg1].SetJointStrength(continuousActions[++i]);
        bpDict[leg2].SetJointStrength(continuousActions[++i]);
        bpDict[leg3].SetJointStrength(continuousActions[++i]);
        bpDict[leg4].SetJointStrength(continuousActions[++i]);
        bpDict[leg5].SetJointStrength(continuousActions[++i]);
    }

    // ==============================
    // Movement Goal
    // ==============================

    private void GenerateNewMovementGoal(bool forceMovement = false)
    {
        // 정지 명령 생성 여부 결정
        bool shouldStop =
            !forceMovement &&       // 강제 이동 명령 아님
            m_Environment.useDynamicGoal && // 동적 목표 변경 기능 활성화
            m_Environment.useStopGoal &&    // 정지 학습기능 활성화
            !m_IsStopGoal &&                // 이전 명령이 정지 명령이 아님
            Random.value < m_Environment.stopGoalProbability;   // 설정된 확률 만족

        if (shouldStop)
        {
            // 정지 명령
            m_IsStopGoal = true;

            m_TargetVelocity = Vector3.zero;

            m_GoalTimeRemaining =
                m_Environment.GetRandomStopDuration();
        }
        else
        {
            // 이동 또는 재출발 명령
            m_IsStopGoal = false;

            // 새 이동 목표를 생성할 때 경계 고려
            m_TargetVelocity = m_Environment.GetSafeTargetVelocity(body.position);

            m_GoalTimeRemaining =
                m_Environment.GetRandomGoalDuration();
        }
    }

    private void UpdateMovementGoal()
    {
        // 경계 방향 이동 목표 보정
        if (!m_IsStopGoal &&
            m_Environment.ShouldCorrectBoundaryGoal(
                body.position, m_TargetVelocity))
        {
            GenerateNewMovementGoal(forceMovement: true);
            return;
        }

        // 기존 동적 목표 갱신
        if (!m_Environment.useDynamicGoal)
            return;

        m_GoalTimeRemaining -= Time.fixedDeltaTime;

        if (m_GoalTimeRemaining <= 0f)
            GenerateNewMovementGoal();
    }

    // ==============================
    // Physics & Reward
    // ==============================

    void FixedUpdate()
    {
        // 신체 실패 상태 검사
        BodyFailureType failureType =
            m_BodyStateMonitor.CheckFailure(
                Time.fixedDeltaTime
            );

        if (failureType != BodyFailureType.None)
        {
            AddReward(
                m_BodyStateMonitor.GetFailurePenalty(failureType)
            );

            EndEpisode();
            return;
        }

        UpdateOrientationObjects();

        // 질량 중심 이동 속도
        m_ActualVelocity =
            LocomotionReward.GetCenterOfMassVelocity(
                m_BodyRigidbodies
            );

        // 목표 속도 추종 보상
        m_VelocityReward =
            LocomotionReward.CalculateVelocityReward(
                m_ActualVelocity,
                m_TargetVelocity,
                m_Environment.velocityTolerance
            );

        // 시뮬레이션 시간에 비례한 보상 지급
        AddReward(
            m_VelocityReward *
            m_Environment.movementRewardScale *
            Time.fixedDeltaTime
        );

        // 몸체 접촉 패널티 
        AddReward(
            m_BodyStateMonitor.GetBodyContactPenalty(
                Time.fixedDeltaTime
            )
        );

        UpdateMovementGoal();
    }

    // ==============================
    // Orientation
    // ==============================

    void UpdateOrientationObjects()
    {
        Vector3 forwardDirection = body.forward;
        forwardDirection.y = 0f;

        Quaternion lookRotation =
            forwardDirection.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(forwardDirection)
            : m_OrientationCube.transform.rotation;

        m_OrientationCube.transform.SetPositionAndRotation(
            body.position,
            lookRotation
        );
    }

    // ==============================
    // Visualization
    // ==============================

    void Update()
    {
        if (m_GoalVisualizer != null)
        {
            m_GoalVisualizer.DrawGoal(
                body.position,
                m_TargetVelocity
            );
        }
    }
}
