import torch

checkpoint_path = input("Checkpoint Path: ").strip('"')

# 체크포인트 데이터를 CPU 메모리로 불러온다.
checkpoint = torch.load(
    checkpoint_path,
    map_location="cpu",
    weights_only=False
)

# 내부 데이터를 재귀적으로 탐색하여 이름, 자료형, Tensor 크기를 출력한다.
def inspect(data, prefix=""):
    if isinstance(data, dict):
        for key, value in data.items():
            inspect(value, f"{prefix}/{key}")

    elif isinstance(data, torch.Tensor):
        print(
            f"{prefix} | "
            f"Shape: {tuple(data.shape)} | "
            f"Dtype: {data.dtype}"
        )

    else:
        print(
            f"{prefix} | "
            f"Type: {type(data).__name__}"
        )


inspect(checkpoint)