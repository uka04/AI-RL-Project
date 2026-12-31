using UnityEngine;

[DefaultExecutionOrder(-100)]   // 기본 실행 순서를 사용하는 스크립트보다 먼저 실행하도록 지정
public class TerrainRandomizer : MonoBehaviour
{
    [Header("Terrain References")]
    public SlopeTerrainGenerator[] slopeTerrains;   // 무작위화 할 경사 지형 목록

    [Header("Shape Randomization")]
    public bool randomizeShape = true;      // 지형 형태 무작위화 여부

    public Vector2 widthRange =
        new Vector2(15f, 25f);      // 최대 최소 너비

    public Vector2 slopeLengthRange =   // 한쪽 경사면의 최소 최대 길이
        new Vector2(10f, 20f);

    public Vector2 slopeAngleRange =    // 최소 최대 경사각
        new Vector2(5f, 15f);

    [Header("Position Randomization")]
    public bool randomizePosition = true;   // 위치 무작위화 여부

    public Vector2 positionRange =      // X, Z축 배치 범위
        new Vector2(15f, 15f);

    [Header("Rotation Randomization")]
    public bool randomizeRotation = true;   // 회전 무작위화 여부

    public Vector2 rotationRange =      // Y축 최소 최대 회전각
        new Vector2(0f, 360f);

    // 지형 모양 무작위화
    public void RandomizeTerrainShapes()
    {
        if (slopeTerrains == null)
            return;

        foreach (SlopeTerrainGenerator terrain in slopeTerrains)
        {
            if (terrain == null)
                continue;

            if (randomizeShape)
            {
                terrain.width = GetRandomValue(
                    widthRange, 0.1f, float.MaxValue);

                terrain.slopeLength = GetRandomValue(
                    slopeLengthRange, 0.1f, float.MaxValue);

                terrain.slopeAngle = GetRandomValue(
                    slopeAngleRange, 1f, 60f);
            }

            terrain.GenerateTerrain();
        }
    }

    // 지형 위치 무작위화
    public void RandomizeTerrainTransforms()
    {
        if (slopeTerrains == null)
            return;

        foreach (SlopeTerrainGenerator terrain in slopeTerrains)
        {
            if (terrain == null)
                continue;

            Transform terrainTransform = terrain.transform;

            if (randomizePosition)
            {
                Vector3 position = terrainTransform.localPosition;  // 병렬 환경의 상대 좌표

                float rangeX = Mathf.Abs(positionRange.x);  // 음수 입력 방지
                float rangeZ = Mathf.Abs(positionRange.y);

                position.x = Random.Range(-rangeX, rangeX);
                position.z = Random.Range(-rangeZ, rangeZ);

                terrainTransform.localPosition = position;
            }

            if (randomizeRotation)
            {
                float angle = GetRandomValue(
                    rotationRange, 0f, 360f);

                terrainTransform.localRotation =        // 병렬 환경의 상대 회전
                    Quaternion.Euler(0f, angle, 0f);    // 경사 지형 자체가 기울어지지 않도록 함
            }
        }
    }

    private void Awake()
    {
        RandomizeTerrainShapes();
    }

    // Inspector에서 범위를 잘 못 입력해도 유효한 값을 생성
    private float GetRandomValue(
        Vector2 range, float minLimit, float maxLimit)
    {
        float min = Mathf.Clamp(
            Mathf.Min(range.x, range.y),
            minLimit, maxLimit);

        float max = Mathf.Clamp(
            Mathf.Max(range.x, range.y),
            minLimit, maxLimit);

        return Random.Range(min, max);
    }
}