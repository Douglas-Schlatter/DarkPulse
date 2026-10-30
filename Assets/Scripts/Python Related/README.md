# AI Director training setup

This folder holds the Python trainer configuration for the Unity `AI Director`.
Unity runs the environment, and `mlagents-learn` connects to the running
`BotTraining` scene.

## Compatibility and GPU support

The Unity project uses `com.unity.ml-agents` 2.0.2. The requirements in this
folder pin the corresponding Release 17 Python packages (`mlagents` and
`mlagents-envs` 0.26.0). Keep these versions paired with the Unity package unless
you deliberately upgrade and validate both sides.

The existing `.venv` uses Python 3.8.10 and PyTorch 1.7.1 for a possible legacy
CPU trainer, but ML-Agents is not installed there yet. `.venv-gpu` uses Python
3.10.11 and is the current experimental GPU trainer environment.

The RX 6600 has no CUDA support. The GPU environment uses Microsoft's
`torch-directml` backend and ML-Agents 1.1.0, with a local launcher that routes
ML-Agents tensors to DirectML. A tensor operation has been verified on the
RX 6600. This newer Python trainer uses Communicator API 1.5.0 and may not
connect to the project's Unity ML-Agents 2.0.2 package; that Unity connection
has not been verified. Use the legacy `.venv` route if maintaining the current
Unity communication pairing is more important than GPU acceleration.

## Install the CPU trainer (Windows / PowerShell)

Run these commands from this folder. They use the existing Python 3.8
installation and keep packages isolated from system Python 3.11:

```powershell
py -3.8 -m venv .venv
.\.venv\Scripts\python.exe -m pip install "torch~=1.7.1" -f https://download.pytorch.org/whl/torch_stable.html
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\mlagents-learn.exe --help
```

If `.venv` already exists, omit the `venv` creation command. PyTorch must be
installed before the trainer requirements for this legacy release.

## Start training

1. Open the Unity project and select the `BotTraining` scene.
2. From this folder, run:

   ```powershell
   .\.venv\Scripts\mlagents-learn.exe .\aidirector.yaml --run-id=aidirector-first-run
   ```

3. When the trainer asks for Unity, press Play in the Editor.
4. Confirm it connects to `AI Director`, with 8 vector observations and three
   discrete action branches of size 3.

Stop with `Ctrl+C` after confirming that the scene is making decisions. Full
training is configured for 500,000 steps. Checkpoints and metrics go to
`results/` in this folder. View metrics with:

```powershell
.\.venv\Scripts\tensorboard.exe --logdir results
```

## Test the AMD GPU setup

Open PowerShell in this folder:

`Assets/Scripts/Python Related`

### 1. Check that DirectML sees the RX 6600

Run this quick tensor test:

```powershell
& ".\.venv-gpu\Scripts\python.exe" -c "import torch, torch_directml; d=torch_directml.device(); x=torch.tensor([1.0,2.0], device=d); print('GPU:', torch_directml.device_name(0)); print('Result:', (x*2).cpu().tolist())"
```

Expected output includes `GPU: AMD Radeon RX 6600` and `Result: [2.0, 4.0]`.
This verifies DirectML can run a tensor operation on the GPU; it does not test
ML-Agents or the Unity connection.

### 2. Start the ML-Agents trainer

If `.venv-gpu` has not been created on this computer yet, install the GPU
packages first:

```powershell
py -3.10 -m venv .venv-gpu
.\.venv-gpu\Scripts\python.exe -m pip install -r requirements-gpu.txt
```

In the Unity Editor, open the `BotTraining` scene. Then start the trainer from
PowerShell:

```powershell
& ".\.venv-gpu\Scripts\python.exe" .\run_mlagents_directml.py .\aidirector-gpu.yaml --run-id=aidirectml-test-01
```

The console should print both:

```text
[DirectML] Training device: AMD Radeon RX 6600
[DirectML] ML-Agents default device: privateuseone:0
```

When the trainer says it is listening, press **Play** in the Unity Editor. A
successful end-to-end check should connect to behavior `AI Director` and begin
reporting training steps. Stop the short check with `Ctrl+C` in PowerShell.

### How to interpret failures

- If the tensor test cannot import `torch_directml` or find the RX 6600, the GPU
  environment or graphics driver needs attention.
- If the trainer prints `privateuseone:0` and then times out waiting for Unity,
  DirectML initialized but the environment did not connect. The experimental
  trainer is ML-Agents 1.1.0 (Communicator API 1.5.0); the Unity project uses
  ML-Agents 2.0.2, so their communication versions may be incompatible.
- DirectML can fall back to CPU for unsupported operators. This setup has
  completed a small neural-network optimizer step, but one Adam operation
  reported a CPU fallback. Full PPO training and Unity communication have not
  yet been verified, so check GPU activity during a successful training run.

## Which Python environment can be removed?

- Keep `.venv-gpu` for the current experimental AMD GPU route.
- `.venv` is the unused Python 3.8.10 legacy environment. It can be deleted if
  you do not need a future CPU/Unity-compatible fallback; it currently lacks
  ML-Agents and is not the environment used by the GPU launcher.
- Keep the installed Python 3.8 runtime if you may recreate `.venv` or another
  Python 3.8 environment. Removing the virtual environment does not uninstall
  that runtime.
- Keep system Python 3.11. It is separate from both project environments and
  was not replaced by this setup.
