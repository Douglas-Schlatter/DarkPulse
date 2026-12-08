"""Start ML-Agents with PyTorch's DirectML device on Windows."""

import torch
import torch_directml
import mlagents.torch_utils as mlagents_torch_package

from mlagents.trainers import learn
from mlagents.torch_utils import torch as mlagents_torch
from mlagents.trainers.torch_entities.distributions import GaussianDistribution
from mlagents.trainers.torch_entities.layers import Initialization, linear_layer
from mlagents.trainers.policy.torch_policy import TorchPolicy


_original_torch_policy_init = TorchPolicy.__init__


def _initialize_gaussian_distribution_on_directml(
    self,
    hidden_size: int,
    num_outputs: int,
    conditional_sigma: bool = False,
    tanh_squash: bool = False,
) -> None:
    """Create the Gaussian distribution's parameters directly on DirectML."""
    device = torch_directml.device()
    torch.nn.Module.__init__(self)
    self.conditional_sigma = conditional_sigma
    self.mu = linear_layer(
        hidden_size,
        num_outputs,
        kernel_init=Initialization.KaimingHeNormal,
        kernel_gain=0.2,
        bias_init=Initialization.Zero,
    )
    self.tanh_squash = tanh_squash

    if conditional_sigma:
        self.log_sigma = linear_layer(
            hidden_size,
            num_outputs,
            kernel_init=Initialization.KaimingHeNormal,
            kernel_gain=0.2,
            bias_init=Initialization.Zero,
        )
    else:
        self.log_sigma = torch.nn.Parameter(
            torch.zeros(1, num_outputs, dtype=torch.float32, device=device)
        )
        if self.log_sigma.device != device:
            raise RuntimeError(
                "Gaussian log_sigma was not created on the DirectML device: "
                f"expected {device}, got {self.log_sigma.device}"
            )
        print(f"[DirectML] Gaussian log_sigma device: {self.log_sigma.device}")


def _initialize_torch_policy_on_directml(self, *args, **kwargs) -> None:
    """Place and verify the complete actor before the optimizer is constructed."""
    _original_torch_policy_init(self, *args, **kwargs)
    device = torch_directml.device()
    self.actor.to(device)

    misplaced = [
        f"{name}={parameter.device}"
        for name, parameter in self.actor.named_parameters()
        if parameter.device != device
    ]
    print(f"[DirectML] Actor input target device: {device}")
    for name, parameter in self.actor.named_parameters():
        print(f"[DirectML] Actor parameter {name}: {parameter.device}")
    if misplaced:
        raise RuntimeError(
            "Actor parameters are not all on the DirectML device: "
            + ", ".join(misplaced)
        )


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
    GaussianDistribution.__init__ = _initialize_gaussian_distribution_on_directml
    TorchPolicy.__init__ = _initialize_torch_policy_on_directml
    device_name = torch_directml.device_name(0).rstrip("\0")
    print(f"[DirectML] Training device: {device_name}")


if __name__ == "__main__":
    configure_directml()
    learn.main()
