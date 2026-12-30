using UnityEngine;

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
}