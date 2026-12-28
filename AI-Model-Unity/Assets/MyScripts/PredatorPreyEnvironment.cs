using UnityEngine;
using Unity.MLAgents;

public class PredatorPreyEnvironment : MonoBehaviour
{
    public PredatorAgent predator;
    public EscapePreyAgent prey;
    private bool isResetting;

    [Header("Episode Settings")]
    public int maxEnvironmentSteps = 5000; // 하나의 에피소드에서 허용하는 최대 물리 프레임 수

    private int environmentStep;           // 현재 에피소드에서의 경과 물리 프레임 수

    public void EndEnvironmentEpisode()
    {
        if (isResetting)
            return;

        isResetting = true;

        predator.EndEpisode();
        prey.EndEpisode();

        environmentStep = 0;

        isResetting = false;
    }
    private bool captureRequested;

    public void RequestCapture()
    {
        captureRequested = true;
    }

    void FixedUpdate()
    {
        environmentStep++;

        if (captureRequested ||
            preyFallRequested ||
            predatorFallRequested ||
            environmentStep >= maxEnvironmentSteps)
        {
            // 패널티 지급
            if (captureRequested || preyFallRequested)
            {
                prey.AddReward(-1f);
            }
            // 모든 종료조건 초기화
            captureRequested = false;
            preyFallRequested = false;
            predatorFallRequested = false;

            // 에피소드 종료
            EndEnvironmentEpisode();
        }
    }

    private bool predatorFallRequested;
    private bool preyFallRequested;
    // 어떤 에이전트가 땅에 닿았는지 확인
    public void RequestGroundContact(Agent agent)
    {
        if (agent == predator)
        {
            predatorFallRequested = true;
        }
        else if (agent == prey)
        {
            preyFallRequested = true;
        }
    }
}