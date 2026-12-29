using UnityEngine;

public class TrainingEnvironmentSpawner : MonoBehaviour
{
    [Header("Environment Settings")]

    public GameObject environmentPrefab;    // 생성할 학습 환경의 프리팹

    [Header("Grid Settings")]

    [Min(1)]
    public int rows = 3;

    [Min(1)]
    public int columns = 3;

    [Min(0.01f)]
    public float spacing = 140f;

    void Awake()
    {   // Scene이 시작될 때 환경을 생성
        SpawnEnvironments();
    }

    private void SpawnEnvironments()
    {
        if (environmentPrefab == null)
        {
            Debug.LogError(
                "Environment Prefab is not assigned.",
                this
            );

            return;
        }

        int rowCount = Mathf.Max(1, rows);
        int columnCount = Mathf.Max(1, columns);

        float gridSpacing =
            Mathf.Max(0.01f, spacing);

        float offsetX =     // 전체 환경이 생성 관리자의 중심을 기준으로 배치되도록 보정 값 
            (columnCount - 1) * gridSpacing * 0.5f;

        float offsetZ =
            (rowCount - 1) * gridSpacing * 0.5f;

        int index = 1;

        for (int row = 0; row < rowCount; row++)
        {
            for (int column = 0;
                 column < columnCount;
                 column++)
            {
                Vector3 localPosition = new Vector3(
                    column * gridSpacing - offsetX,
                    0f,
                    row * gridSpacing - offsetZ
                );

                Vector3 worldPosition =
                    transform.TransformPoint(localPosition);

                GameObject environment = Instantiate(   // 환경 프리팹을 생성하고 위치와 회전을 설정
                    environmentPrefab,
                    worldPosition,
                    transform.rotation,
                    transform
                );

                environment.name =
                    $"Environment_{index:D2}";

                index++;
            }
        }
    }
}