using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgentsExamples;
using Unity.MLAgents.Sensors;
using Random = UnityEngine.Random;

[RequireComponent(typeof(JointDriveController))] // Required to set joint forces
public class EscapePreyAgent : Agent
{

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

    //The current target walking speed. Clamped because a value of zero will cause NaNs
    public float TargetWalkingSpeed
    {
        get { return m_TargetWalkingSpeed; }
        set { m_TargetWalkingSpeed = Mathf.Clamp(value, .1f, m_maxWalkingSpeed); }
    }

    //The direction an agent will walk during training.
    [Header("Target & Distance")]
    public Transform predatorTarget; // 포식자 타겟 변수
    private Transform m_Target; //Target the agent will walk towards during training.
    private float previousDistance;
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
        m_Target = predatorTarget;

        m_OrientationCube = GetComponentInChildren<OrientationCubeController>();
        m_DirectionIndicator = GetComponentInChildren<DirectionIndicator>();
        m_JdController = GetComponent<JointDriveController>();

        //Setup each body part
        m_JdController.SetupBodyPart(body);
        m_JdController.SetupBodyPart(leg0);
        m_JdController.SetupBodyPart(leg1);
        m_JdController.SetupBodyPart(leg2);
        m_JdController.SetupBodyPart(leg3);
        m_JdController.SetupBodyPart(leg4);
        m_JdController.SetupBodyPart(leg5);
    }

    /// <summary>
    /// Loop over body parts and reset them to initial conditions.
    /// </summary>
    public override void OnEpisodeBegin()
    {
        foreach (var bodyPart in m_JdController.bodyPartsDict.Values)
        {
            bodyPart.Reset(bodyPart);
        }

        //Random start rotation to help generalize
        body.rotation = Quaternion.Euler(0, Random.Range(0.0f, 360.0f), 0);

        UpdateOrientationObjects();

        // 현재 몸체와 타겟 사이의 거리 계산
        previousDistance = Vector3.Distance(body.position, m_Target.position);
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
        var avgVel = GetAvgVelocity();

        // 자신의 평균 이동 속도
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(avgVel));

        // Body의 각속도
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(
                bodyRb.angularVelocity) / 50f);

        // Body의 기울기
        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(body.up));

        // Predator의 상대 위치
        sensor.AddObservation(
            cubeTransform.InverseTransformPoint(m_Target.position));

        // Predator의 상대 속도
        Vector3 relativeVelocity =
            m_Target.GetComponent<Rigidbody>().linearVelocity
            - bodyRb.linearVelocity;

        sensor.AddObservation(
            cubeTransform.InverseTransformDirection(relativeVelocity));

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
        UpdateOrientationObjects();

        // 현재 Predator와의 거리
        float currentDistance = Vector3.Distance(
            body.position, m_Target.position);

        // 거리 변화량
        float distanceDelta = currentDistance - previousDistance;

        // 거리 기반 보상
        AddReward(distanceDelta * 0.01f);

        // 생존 보상
        AddReward(0.001f);

        // 다음 물리 프레임을 위해 거리 저장
        previousDistance = currentDistance;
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
