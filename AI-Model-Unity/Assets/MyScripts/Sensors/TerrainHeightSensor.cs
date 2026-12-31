using UnityEngine;

[DisallowMultipleComponent]
public class TerrainHeightSensor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform orientationReference;    // 감지 방향 및 위치 기준
    [SerializeField] private Transform selfRoot;    // 자신의 신체를 감지 대상에서 제외하기 위한 참조

    [Header("Sensor Settings")]
    [Min(1)]
    public int directionCount = 8;  // 수평면에서 감지할 방향 수

    [Min(0.1f)]
    public float nearDistance = 2f; // 근거리 감지 반경

    [Min(0.1f)]
    public float farDistance = 5f;  // 원거리 감지 반경

    [Min(0f)]
    public float rayStartHeight = 2f;   // 기준 위치에서 Ray시작점을 높이는 거리

    [Min(0.1f)]
    public float rayLength = 10f;   // 수직 하향 Ray의 최대 길이

    [Min(0.1f)]
    public float heightNormalizationRange = 5f; // 높이 정규화 기준

    [Header("Detection Results")]
    [SerializeField] private float[] m_HitHeights;  // 감지된 표면의 y좌표
    [SerializeField] private bool[] m_HitDetected;  // 각 ray의 충돌 성공 여부

    private RaycastHit[] m_HitBuffer =      // ray 충돌 결과를 저장하는 재사용 배열
        new RaycastHit[32];

    [SerializeField] private float m_ReferenceHeight;
    [SerializeField] private bool m_ReferenceDetected;

    [SerializeField] private float[] m_NormalizedHeights;
    public float[] NormalizedHeights => 
    m_NormalizedHeights;        // 정규화된 상대 높이 배열 반환

    public bool[] HitDetected =>
        m_HitDetected;          // 주변 표면 감지 여부 배열 반환

    public bool ReferenceDetected =>
        m_ReferenceDetected;    // 기준 지면 감지 여부 반환


    // 수직 하향 Ray를 발사하여 자신의 신체를 제외한 가장 가까운 표면의 충돌 지점을 반환 한다
    private bool TryGetSurface(
    Vector3 origin,
    out Vector3 hitPoint)
    {
        int hitCount;

        while (true)
        {
            hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                m_HitBuffer,
                rayLength,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore
            );

            if (hitCount < m_HitBuffer.Length)
                break;

            System.Array.Resize(
                ref m_HitBuffer,
                m_HitBuffer.Length * 2
            );
        }

        float nearestDistance = float.PositiveInfinity;

        bool detected = false;
        hitPoint = Vector3.zero;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = m_HitBuffer[i];

            Transform hitTransform =
                hit.collider.transform;

            if (hitTransform == selfRoot ||
                hitTransform.IsChildOf(selfRoot))
            {
                continue;
            }

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                hitPoint = hit.point;
                detected = true;
            }
        }

        if (showRays)
        {
            Debug.DrawRay(
                origin,
                Vector3.down *
                    (detected ? nearestDistance : rayLength),
                GetRayColor(detected, hitPoint)
            );
        }

        return detected;
    }

    // 개별 감지 지점의 충돌 여부와 표면 높이를 배열에 저장한다.
    private void ScanPoint(Vector3 origin, int index)
    {
        bool detected = TryGetSurface(
            origin,
            out Vector3 hitPoint
        );

        m_HitDetected[index] = detected;

        m_HitHeights[index] = detected
            ? hitPoint.y
            : 0f;
    }

    // 기준 지면과 모든 주변 감지 지점을 탐색하고 정규화된 높이 데이터를 생성한다.
    public void Scan()
    {
        if (orientationReference == null ||
            selfRoot == null)
        {
            return;
        }

        int count = Mathf.Max(1, directionCount);
        int totalRayCount = count * 2;

        if (m_HitHeights == null ||
            m_HitHeights.Length != totalRayCount ||
            m_HitDetected == null ||
            m_HitDetected.Length != totalRayCount ||
            m_NormalizedHeights == null ||
            m_NormalizedHeights.Length != totalRayCount)
        {
            m_HitHeights = new float[totalRayCount];
            m_HitDetected = new bool[totalRayCount];
            m_NormalizedHeights = new float[totalRayCount];
        }

        Vector3 basePosition =
            orientationReference.position +
            Vector3.up * rayStartHeight;

        m_ReferenceDetected = false;

        // 현재 위치의 기준 지면 감지
        m_ReferenceDetected = TryGetSurface(
            basePosition,
            out Vector3 referenceHit
        );

        m_ReferenceHeight = m_ReferenceDetected
            ? referenceHit.y
            : 0f;

        float angleStep = 360f / count;

        for (int i = 0; i < count; i++)
        {
            float angle = i * angleStep;

            Vector3 direction =
                Quaternion.AngleAxis(angle, Vector3.up)
                * orientationReference.forward;

            Vector3 nearOrigin =
                basePosition + direction * nearDistance;

            Vector3 farOrigin =
                basePosition + direction * farDistance;

            ScanPoint(nearOrigin, i * 2);
            ScanPoint(farOrigin, i * 2 + 1);
        }

        // 상대 높이 계산 및 정규화
        CalculateNormalizedHeights();
    }

    // 기준 지면과 각 감지 지점의 높이 차이를 계산하여 -1~1 범위로 정규화한다.
    // 기준 지면 감지 실패와 주변 표면 감지 실패도 정규화
    private void CalculateNormalizedHeights()
    {
        float range = Mathf.Max(
            0.1f,
            heightNormalizationRange
        );

        for (int i = 0; i < m_HitHeights.Length; i++)
        {
            // 주변 표면 감지 실패
            if (!m_HitDetected[i])
            {
                m_NormalizedHeights[i] = -1f;
                continue;
            }

            // 기준 지면 감지 실패
            if (!m_ReferenceDetected)
            {
                m_NormalizedHeights[i] = 0f;
                continue;
            }

            float heightDifference =
                m_HitHeights[i] - m_ReferenceHeight;

            m_NormalizedHeights[i] = Mathf.Clamp(
                heightDifference / range,
                -1f,
                1f
            );
        }
    }

    [Header("Debug Settings")]
    public bool showRays = true;    // 디버그 Ray 시각화 여부

    public Color hitColor = Color.green;    // 기준 지면과 비슷한 높이
    public Color missColor = Color.red;     // 기준 지면보다 높은 표면
    public Color higherColor = Color.blue;  // 기준 지면보다 낮은 표면
    public Color lowerColor = Color.yellow; // 표면 감지 실패

    [Min(0f)]
    public float heightColorThreshold = 0.05f;

    // 기준 지면과 충돌 지점의 높이 차이에 따라 디버그 ray 색상을 결정한다
    private Color GetRayColor(
    bool detected,
    Vector3 hitPoint)
    {
        if (!detected)
            return missColor;

        if (!m_ReferenceDetected)
            return hitColor;

        float difference =
            hitPoint.y - m_ReferenceHeight;

        if (difference > heightColorThreshold)
            return higherColor;

        if (difference < -heightColorThreshold)
            return lowerColor;

        return hitColor;
    }
}