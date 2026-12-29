using UnityEngine;

public class DistanceSensor : MonoBehaviour
{
    [Header("Sensor Settings")]

    [Min(1)]
    public int rayCount = 24;

    [Min(0.01f)]
    public float maxDistance = 20f;

    public float heightOffset = 0f;

    [Header("Reference Settings")]

    public Transform orientationReference;

    public Transform selfRoot;  // 센서가 소속된 에이전트의 최상위 Transform

    [Header("Debug")]
    public bool showRays = true;

    public Color hitColor = Color.red;

    public Color missColor = Color.green;

    [SerializeField]
    private float[] distances;

    // 최적화 세팅
    [Header("Performance Settings")]

    [Min(1)]
    public int hitBufferSize = 32;

    private RaycastHit[] m_HitBuffer;

    // 센서가 초기화될 때 충돌 결과를 저장할 배열 미리 생성
    void Awake()
    {
        m_HitBuffer =
            new RaycastHit[Mathf.Max(1, hitBufferSize)];
    }

    // 센서가 호출되는 시점에 따라, 거리 측정 결과를 반환하는 함수
    public float[] Scan()
    {
        int count = Mathf.Max(1, rayCount);
        float range = Mathf.Max(0.01f, maxDistance);

        // 거리 관측값 배열 초기화
        if (distances == null ||
            distances.Length != count)
        {
            distances = new float[count];
        }

        // 충돌 결과 버퍼 초기화 확인
        if (m_HitBuffer == null)
        {
            m_HitBuffer =
                new RaycastHit[Mathf.Max(1, hitBufferSize)];
        }

        // Ray 시작 위치
        Vector3 origin =
            orientationReference.position
            + Vector3.up * heightOffset;

        // Ray 사이의 각도
        float angleStep = 360f / count;

        for (int i = 0; i < count; i++)
        {
            float angle = angleStep * i;

            // Ray 방향 계산
            Vector3 direction =
                Quaternion.AngleAxis(
                    angle,
                    Vector3.up
                ) * orientationReference.forward;

            int hitCount;

            // Raycast 실행 및 버퍼 자동 확장
            while (true)
            {
                hitCount = Physics.RaycastNonAlloc(
                    origin,
                    direction,
                    m_HitBuffer,
                    range,
                    Physics.AllLayers,
                    QueryTriggerInteraction.Ignore
                );

                // 버퍼 공간이 충분하면 종료
                if (hitCount < m_HitBuffer.Length)
                    break;

                // 버퍼가 가득 차면 2배로 확장
                m_HitBuffer =
                    new RaycastHit[m_HitBuffer.Length * 2];
            }

            float nearestDistance = range;

            // 감지된 Collider 검사
            for (int j = 0; j < hitCount; j++)
            {
                RaycastHit hit = m_HitBuffer[j];

                // 자신의 신체라면 무시
                if (IsSelf(hit.collider))
                    continue;

                // 가장 가까운 외부 물체 선택
                if (hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                }
            }

            // 감지 거리 정규화 (0 ~ 1)
            distances[i] = nearestDistance / range;

            // Ray 시각화
            if (showRays)
            {
                Color rayColor =
                    nearestDistance < range
                    ? hitColor
                    : missColor;

                Debug.DrawRay(
                    origin,
                    direction * nearestDistance,
                    rayColor
                );
            }
        }

        return distances;
    }

    private bool IsSelf(Collider hitCollider)
    {
        if (selfRoot == null)
            return false;
        // 감지된 물체의 Transform
        Transform hitTransform = hitCollider.transform;

        // 에이전트의 최상위 오브젝트인지 확인
        return hitTransform == selfRoot ||
               hitTransform.IsChildOf(selfRoot);
    }
}