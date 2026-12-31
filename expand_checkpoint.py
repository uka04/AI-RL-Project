import torch
from pathlib import Path


# Observation Settings
OLD_OBS_SIZE = 92
NEW_OBS_SIZE = 125
ADDED_OBS_SIZE = NEW_OBS_SIZE - OLD_OBS_SIZE


# Checkpoint Paths
SOURCE_PATH = Path(
    "results/LocomotionPrey_07/LocomotionPrey/"
    "LocomotionPrey-2500006.pt"
)

OUTPUT_PATH = Path(
    "results/LocomotionPrey_07_Expanded/"
    "LocomotionPrey/checkpoint.pt"
)


def expand_network(state_dict, network_name):

    # 입력층 가중치 확장
    weight_key = (
        "network_body._body_endoder."
        "seq_layers.0.weight"
    )

    old_weight = state_dict[weight_key]

    assert old_weight.shape == (256, OLD_OBS_SIZE)

    added_weight = old_weight.new_zeros(
        (old_weight.shape[0], ADDED_OBS_SIZE)
    )

    state_dict[weight_key] = torch.cat(
        [old_weight, added_weight],
        dim=1
    )

    print(
        f"[{network_name}] Input Weight: "
        f"{tuple(old_weight.shape)} -> "
        f"{tuple(state_dict[weight_key].shape)}"
    )

    # 정규화 데이터 확장
    normalizer_paths = [
        "network_body.observation_encoder."
        "processors.0.normalizer.",

        "network_body.processors.0.normalizer."
    ]

    for prefix in normalizer_paths:

        mean_key = prefix + "running_mean"
        variance_key = prefix + "running_variance"
        steps_key = prefix + "normalization_steps"

        old_mean = state_dict[mean_key]
        old_variance = state_dict[variance_key]
        steps = state_dict[steps_key].item()

        assert old_mean.shape == (OLD_OBS_SIZE,)
        assert old_variance.shape == (OLD_OBS_SIZE,)
        assert steps > 0

        added_mean = old_mean.new_zeros(
            ADDED_OBS_SIZE
        )

        added_variance = old_variance.new_full(
            (ADDED_OBS_SIZE,),
            float(steps)
        )

        state_dict[mean_key] = torch.cat(
            [old_mean, added_mean]
        )

        state_dict[variance_key] = torch.cat(
            [old_variance, added_variance]
        )

        print(f"[{network_name}] Normalizer: {prefix}")
        print(f"  Normalization Steps: {steps}")
        print(f"  Mean: {OLD_OBS_SIZE} -> {NEW_OBS_SIZE}")
        print(f"  Variance: {OLD_OBS_SIZE} -> {NEW_OBS_SIZE}")


def main():

    if OUTPUT_PATH.exists():
        raise FileExistsError(OUTPUT_PATH)

    checkpoint = torch.load(
        SOURCE_PATH,
        map_location="cpu",
        weights_only=False
    )

    # Policy 확장
    expand_network(
        checkpoint["Policy"],
        "Policy"
    )

    # Critic 확장
    expand_network(
        checkpoint["Optimizer:critic"],
        "Critic"
    )

    # 기존 Optimizer 상태 제거
    del checkpoint["Optimizer:value_optimizer"]

    print("[Optimizer] Previous state removed")

    # Global Step 초기화
    checkpoint["global_step"][
        "_GlobalSteps__global_step"
    ].zero_()

    print("[Global Step] Reset to 0")

    # 새로운 체크포인트 저장
    OUTPUT_PATH.parent.mkdir(
        parents=True,
        exist_ok=True
    )

    torch.save(checkpoint, OUTPUT_PATH)

    print("\nCheckpoint expansion completed.")
    print(f"Saved to: {OUTPUT_PATH}")


if __name__ == "__main__":
    main()