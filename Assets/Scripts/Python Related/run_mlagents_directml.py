"""Start ML-Agents with PyTorch's DirectML device on Windows."""

import torch
import torch_directml
import mlagents.torch_utils as mlagents_torch_package

from mlagents.trainers import learn
from mlagents.torch_utils import torch as mlagents_torch


def configure_directml() -> None:
    """Route ML-Agents model tensors and default tensors to DirectML."""
    device = torch_directml.device()

    def set_torch_config(torch_settings) -> None:
        requested_device = torch_settings.device

        if requested_device not in (None, "privateuseone:0", "directml"):
            raise ValueError(
                "This launcher only supports the DirectML device. "
                "Set torch_settings.device to 'privateuseone:0'."
            )

        mlagents_torch._device = device
        torch.set_default_device(device)
        torch.set_default_dtype(torch.float32)
        print(f"[DirectML] ML-Agents default device: {device}")

    mlagents_torch.set_torch_config = set_torch_config
    mlagents_torch_package.set_torch_config = set_torch_config
    device_name = torch_directml.device_name(0).rstrip("\0")
    print(f"[DirectML] Training device: {device_name}")


if __name__ == "__main__":
    configure_directml()
    learn.main()
