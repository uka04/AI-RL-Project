using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgentsExamples;
using Unity.MLAgents.Sensors;
using Random = UnityEngine.Random;

[RequireComponent(typeof(JointDriveController))] // Required to set joint forces
public class LocomotionPreyAgent : Agent
{
    private LocomotionEnvironment m_Environment;
    private Rigidbody[] m_BodyRigidbodies;

    [Header("Walk Speed")]
    [Range(0.1f, m_maxWalkingSpeed)]
    [SerializeField]
    [Tooltip(
        "The speed the agent will try to match.\n\n" +
        "TRAINING:\n" +
        "For VariableSpeed envs, this value will randomize at the start of each training episode.\n" +
        "Otherwise the agent will try to match the speed set here.\n\n" +
        "INFERENCE:\n" +
        "During inference, VariableSpeed agents will modify their behavior based on this value " +
        "whereas the CrawlerDynamic & CrawlerStatic agents will run at the speed specified during training "
    )]
    //The walking speed to try and achieve
    private float m_TargetWalkingSpeed = m_maxWalkingSpeed;

    const float m_maxWalkingSpeed = 5; //The max walking speed

    [Header("Movement Goal")]
    [SerializeField]
    private Vector3 m_TargetVelocity;

    private MovementGoalVisualizer m_GoalVisualizer; // 이동 목표 시각화

    //The current target walking speed. Clamped because a value of zero will cause NaNs
    public float TargetWalkingSpeed
    {
        get { return m_TargetWalkingSpeed; }
        set { m_TargetWalkingSpeed = Mathf.Clamp(value, .1f, m_maxWalkingSpeed); }
    }

    [Header("Body Parts")][Space(10)] public Transform body;
    public Transform leg0;
    public Transform leg1;
    public Transform leg2;
    public Transform leg3;
    public Transform leg4;
    public Transform leg5;

    //This will be used as a stabilized model space reference point for observations
    //Because ragdolls can move erratically during training, using a stabilized reference transform improves learning
    OrientationCubeController m_OrientationCube;

    //The indicator graphic gameobject that points towards the target
    DirectionIndicator m_DirectionIndicator;
    JointDriveController m_JdController;
    private DistanceSensor m_DistanceSensor;

    [Header("Foot Grounded Visualization")]
    [Space(10)]
    public bool useFootGroundedVisualization;

    public MeshRenderer foot0;
    public MeshRenderer foot1;
    public MeshRenderer foot2;
    public MeshRenderer foot3;
    public Material groundedMaterial;
    public Material unGroundedMaterial;

    public override void Initialize()
    {
        m_OrientationCube = GetComponentInChildren<OrientationCubeController>();
        m_DirectionIndicator = GetComponentInChildren<DirectionIndicator>();
        m_JdController = GetComponent<JointDriveController>();
        m_GoalVisualizer = GetComponent<MovementGoalVisualizer>();
        m_DistanceSensor = GetComponent<DistanceSensor>();

        //Setup each body part
        m_JdController.SetupBodyPart(body);
        m_JdController.SetupBodyPart(leg0);
        m_JdController.SetupBodyPart(leg1);
        m_JdController.SetupBodyPart(leg2);
        m_JdController.SetupBodyPart(leg3);
        m_JdController.SetupBodyPart(leg4);
        m_JdController.SetupBodyPart(leg5);

        m_Environment = GetComponentInParent<LocomotionEnvironment>();
        m_Environment.ConfigureAgent(this);

        m_BodyRigidbodies = new Rigidbody[m_JdController.bodyPartsList.Count];

        for (int i = 0; i < m_BodyRigidbodies.Length; i++)
        {
            m_BodyRigidbodies[i] = m_JdController.bodyPartsList[i].rb;
        }
    }

    public override void OnEpisodeBegin()
    {
        // 기본 신체 자세 복원
        foreach (var bodyPart in m_JdController.bodyPartsDict.Values)
        {
            bodyPart.Reset(bodyPart);
        }

        // 관절 구동 상태 초기화
        LocomotionBodyReset.ResetJointDrives(m_JdController);

        // 기본 자세 복원 후 동기화
        Physics.SyncTransforms();

        // 환경에서 시작 위치와 방향 가져오기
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

        // 관절 랜덤화
        if (m_Environment.randomizeJointPose)
        {
            LocomotionBodyReset.RandomizeJointPose(
                m_JdController,
                m_Environment.jointRandomAngle
            );
        }

        // 새로운 자세 적용 후 동기화
        Physics.SyncTransforms();

        // 환경에서 목표 이동 벡터 가져오기
        m_TargetVelocity = m_Environment.GetRandomTargetVelocity();

        UpdateOrientationObjects();
    }

    /// <summary>
    /// Add relevant information on each body part to observations.
    /// </summary>
    public void CollectObservationBodyPart(BodyPart bp, VectorSensor sensor)
    {
        //GROUND CHECK
        sensor.AddObservation(bp.groundContact.touchingGround); // Is this bp touching the ground

        if (bp.rb.transform != body)
        {
            sensor.AddObservation(bp.currentStrength / m_JdController.maxJointForceLimit);

            // 상대 회전
            Quaternion relativeRotation =
                Quaternion.Inverse(body.rotation) * bp.rb.rotation;

            sensor.AddObservation(relativeRotation);

            // 상대 각속도
            Vector3 relativeAngularVelocity =
                bp.rb.angularVelocity -
                m_JdController.bodyPartsDict[body].rb.angularVelocity;

            sensor.AddObservation(
                body.InverseTransformDirection(relativeAngularVelocity) / 50f);
        }
    }

    /// <summary>
    /// Loop over body parts to add them to observation.
    /// </summary>
    public override void CollectObservations(VectorSensor sensor)
    {
        var cubeTransform = m_OrientationCube.transform;
        var bodyRb = m_JdController.bodyPartsDict[body].rb;

        LocomotionReward.GetCenterOfMassVelocity(m_BodyRigidbodies);

        // 월드 좌표계의 이동방향을 Orientation Cube의 로컬 좌표계로 변환
        Vector3 localTargetVelocity = 
            m_OrientationCube.transform.InverseTransformDirection(
            m_TargetVelocity
            );

        // 목표 이동 벡터를 정규화된 범위로 전달하기 위한 정규화
        sensor.AddObservation(
            localTargetVelocity /
            Mathf.Max(m_Environment.maxTargetSpeed, 0.0001f)
        );

        // Body의 각속도
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(
                bodyRb.angularVelocity) / 50f);

        // Body의 기울기
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(body.up));

        // 지면까지의 거리
        RaycastHit hit;
        float maxRaycastDist = 10;

        if (Physics.Raycast(body.position, Vector3.down,
            out hit, maxRaycastDist))
        {
            sensor.AddObservation(hit.distance / maxRaycastDist);
        }
        else
        {
            sensor.AddObservation(1f);
        }

        // 기존 신체 및 관절 관측 정보
        foreach (var bodyPart in m_JdController.bodyPartsList)
        {
            CollectObservationBodyPart(bodyPart, sensor);
        }

        // 주변 환경 거리 관측
        float[] distances = m_DistanceSensor.Scan();

        for (int i = 0; i < distances.Length; i++)
        {
            sensor.AddObservation(distances[i]);
        }
    }

    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
        // The dictionary with all the body parts in it are in the jdController
        var bpDict = m_JdController.bodyPartsDict;

        var continuousActions = actionBuffers.ContinuousActions;
        int i = -1;
        // 다리 6개의 목표 회전 설정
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

        // 다리 6개의 관절 구동력 설정
        bpDict[leg0].SetJointStrength(continuousActions[++i]);
        bpDict[leg1].SetJointStrength(continuousActions[++i]);
        bpDict[leg2].SetJointStrength(continuousActions[++i]);
        bpDict[leg3].SetJointStrength(continuousActions[++i]);
        bpDict[leg4].SetJointStrength(continuousActions[++i]);
        bpDict[leg5].SetJointStrength(continuousActions[++i]);
    }

    // 물리 프레임
    void FixedUpdate()
    {
        // 낙하 감지
        if (m_Environment.IsFall(body.position))
        {
            EndEpisode();
            return;
        }

        UpdateOrientationObjects();

        // 전체 신체의 질량 중심 이동 속도
        m_ActualVelocity =
            LocomotionReward.GetCenterOfMassVelocity(
                m_BodyRigidbodies
            );

        // 목표 이동 속도 추종 보상
        m_VelocityReward =
            LocomotionReward.CalculateVelocityReward(
                m_ActualVelocity,
                m_TargetVelocity,
                m_Environment.velocityTolerance
            );

        // 시뮬레이션 시간에 비례하여 보상 지급
        AddReward(
            m_VelocityReward *
            m_Environment.movementRewardScale *
            Time.fixedDeltaTime 
            // 물리 연산 빈도가 달라져도 동일한 시뮬레이션 시간 동안 지급되는 보상량을 일정하게 유지
        );
    }

    void Update()   // 물리 연산주기와 관계없이 렌더링 프레임마다 화살표를 표시 
    {
        if (m_GoalVisualizer != null)
        {
            m_GoalVisualizer.DrawGoal(
                body.position,
                m_TargetVelocity
            );
        }
    }

    // 자신의 몸체 방향 에 맞춰 orientation cube 업데이트 앞이 Z축
    void UpdateOrientationObjects()
    {
        Vector3 forwardDirection = body.forward;
        forwardDirection.y = 0;

        Quaternion lookRotation =
            forwardDirection.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(forwardDirection)
            : m_OrientationCube.transform.rotation;

        m_OrientationCube.transform.SetPositionAndRotation(
            body.position, lookRotation);

        if (m_DirectionIndicator)
        {
            m_DirectionIndicator.MatchOrientation(
                m_OrientationCube.transform);
        }
    }

    /// <summary>
    ///Returns the average velocity of all of the body parts
    ///Using the velocity of the body only has shown to result in more erratic movement from the limbs
    ///Using the average helps prevent this erratic movement
    /// </summary>
    Vector3 GetAvgVelocity()
    {
        Vector3 velSum = Vector3.zero;
        Vector3 avgVel = Vector3.zero;

        //ALL RBS
        int numOfRb = 0;
        foreach (var item in m_JdController.bodyPartsList)
        {
            numOfRb++;
            velSum += item.rb.linearVelocity;
        }

        avgVel = velSum / numOfRb;
        return avgVel;
    }

    [Header("Reward Debug")]

    [SerializeField]
    private Vector3 m_ActualVelocity;

    [SerializeField]
    private float m_VelocityReward;

    /// <summary>
    /// Normalized value of the difference in actual speed vs goal walking speed.
    /// </summary>
    public float GetMatchingVelocityReward(Vector3 velocityGoal, Vector3 actualVelocity)
    {
        //distance between our actual velocity and goal velocity
        var velDeltaMagnitude = Mathf.Clamp(Vector3.Distance(actualVelocity, velocityGoal), 0, TargetWalkingSpeed);

        //return the value on a declining sigmoid shaped curve that decays from 1 to 0
        //This reward will approach 1 if it matches perfectly and approach zero as it deviates
        return Mathf.Pow(1 - Mathf.Pow(velDeltaMagnitude / TargetWalkingSpeed, 2), 2);
    }
}
