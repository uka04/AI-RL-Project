import torch
import torch.nn.functional as F
from pathlib import Path


OLD_OBS_SIZE = 92
NEW_OBS_SIZE = 125

SOURCE_PATH = Path(
    "results/LocomotionPrey_07/LocomotionPrey/"
    "LocomotionPrey-2500006.pt"
)

EXPANDED_PATH = Path(
    "results/LocomotionPrey_07_Expanded/"
    "LocomotionPrey/checkpoint.pt"
)

LAYER_PREFIX = (
    "network_body._body_endoder.seq_layers."
)

NORMALIZER_PREFIXES = [
    "network_body.observation_encoder."
    "processors.0.normalizer.",

    "network_body.processors.0.normalizer."
]


def verify_parameters(old, new, name):

    assert old.keys() == new.keys()

    for key, old_value in old.items():

        new_value = new[key]

        # 입력층 검증
        if key == LAYER_PREFIX + "0.weight":

            assert new_value.shape == (256, 125)

            assert torch.equal(
                old_value,
                new_value[:, :OLD_OBS_SIZE]
            )

            assert torch.count_nonzero(
                new_value[:, OLD_OBS_SIZE:]
            ).item() == 0

        # 정규화 평균 검증
        elif key.endswith("running_mean"):

            assert new_value.shape == (125,)

            assert torch.equal(
                old_value,
                new_value[:OLD_OBS_SIZE]
            )

            assert torch.count_nonzero(
                new_value[OLD_OBS_SIZE:]
            ).item() == 0

        # 정규화 분산 검증
        elif key.endswith("running_variance"):

            assert new_value.shape == (125,)

            assert torch.equal(
                old_value,
                new_value[:OLD_OBS_SIZE]
            )

            steps_key = key.replace(
                "running_variance",
                "normalization_steps"
            )

            expected = torch.full_like(
                new_value[OLD_OBS_SIZE:],
                float(old[steps_key].item())
            )

            assert torch.equal(
                new_value[OLD_OBS_SIZE:],
                expected
            )

        # 나머지 모든 데이터 검증
        else:
            assert torch.equal(
                old_value,
                new_value
            ), f"Changed parameter: {key}"

    print(f"[PASS] {name}: Parameters preserved")


def normalize(inputs, state, prefix):

    mean = state[prefix + "running_mean"]

    variance = state[
        prefix + "running_variance"
    ]

    steps = state[
        prefix + "normalization_steps"
    ]

    return torch.clamp(
        (inputs - mean)
        / torch.sqrt(variance / steps),
        -5,
        5
    )


def forward_network(inputs, state, prefix):

    x = normalize(inputs, state, prefix)

    for index in [0, 2, 4]:

        weight = state[
            LAYER_PREFIX + f"{index}.weight"
        ]

        bias = state[
            LAYER_PREFIX + f"{index}.bias"
        ]

        x = F.linear(x, weight, bias)

        # Swish activation
        x = x * torch.sigmoid(x)

    return x


def verify_output(old, new, name):

    # 동일한 기존 관측값 1000개 샘플
    old_inputs = torch.randn(1000, OLD_OBS_SIZE)

    # 새로운 센서 관측값
    added_inputs = torch.rand(1000, 33) * 2 - 1

    # 감지 여부는 0 또는 1
    added_inputs[:, 16:] = torch.randint(
        0, 2, (1000, 17)
    ).float()

    new_inputs = torch.cat(
        [old_inputs, added_inputs],
        dim=1
    )

    if name == "Policy":

        output_prefix = (
            "action_model."
            "_continuous_distribution.mu."
        )

    else:

        output_prefix = (
            "value_heads.value_heads.extrinsic."
        )

    for prefix in NORMALIZER_PREFIXES:

        old_hidden = forward_network(
            old_inputs, old, prefix
        )

        new_hidden = forward_network(
            new_inputs, new, prefix
        )

        old_output = F.linear(
            old_hidden,
            old[output_prefix + "weight"],
            old[output_prefix + "bias"]
        )

        new_output = F.linear(
            new_hidden,
            new[output_prefix + "weight"],
            new[output_prefix + "bias"]
        )

        max_error = (
            old_output - new_output
        ).abs().max().item()

        print(f"[{name}] {prefix}")
        print(f"  Maximum Error: {max_error:.10f}")

        torch.testing.assert_close(
            old_output,
            new_output,
            atol=1e-4,
            rtol=1e-5
        )

    print(f"[PASS] {name}: Output matched")


def main():

    torch.manual_seed(42)

    old = torch.load(
        SOURCE_PATH,
        map_location="cpu",
        weights_only=False
    )

    new = torch.load(
        EXPANDED_PATH,
        map_location="cpu",
        weights_only=False
    )

    with torch.no_grad():

        for key, name in [
            ("Policy", "Policy"),
            ("Optimizer:critic", "Critic")
        ]:

            verify_parameters(
                old[key], new[key], name
            )

            verify_output(
                old[key], new[key], name
            )

    assert "Optimizer:value_optimizer" not in new

    print("[PASS] Optimizer state removed")

    assert new["global_step"][
        "_GlobalSteps__global_step"
    ].item() == 0

    print("[PASS] Global Step reset")

    print("\nAll verification tests passed.")


if __name__ == "__main__":
    main()