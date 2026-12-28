using UnityEngine;

public class MovementGoalVisualizer : MonoBehaviour
{
    [Header("Visualization Settings")]
    public bool showGoal = true;

    public Color goalColor = Color.green;

    [Min(0f)]
    public float arrowScale = 1f;

    public float heightOffset = 0.5f;

    public void DrawGoal(
        Vector3 bodyPosition,
        Vector3 targetVelocity)
    {
        if (!showGoal)
            return;

        Vector3 origin =
            bodyPosition + Vector3.up * heightOffset;

        Vector3 arrow =
            targetVelocity * arrowScale;

        if (arrow.sqrMagnitude < 0.0001f)
            return;

        Vector3 end = origin + arrow;

        // 화살표 몸통
        Debug.DrawLine(origin, end, goalColor);

        // 화살표 머리
        Vector3 backward = -arrow.normalized;

        Vector3 right =
            Quaternion.AngleAxis(30f, Vector3.up)
            * backward;

        Vector3 left =
            Quaternion.AngleAxis(-30f, Vector3.up)
            * backward;

        float headLength = arrow.magnitude * 0.2f;

        Debug.DrawLine(
            end,
            end + right * headLength,
            goalColor
        );

        Debug.DrawLine(
            end,
            end + left * headLength,
            goalColor
        );
    }
}