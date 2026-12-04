# Lubos Code

Development and operator tooling for Arthur, the Cartheur/Animamea Studio
embodied robot platform. The repository combines a Linux GTK control app with
a cross-platform C# library for Robotis Dynamixel motors, safe motion, sensor
input, and persistence.

The project is built for supervised, safety-gated experimentation. It supports
pose capture and replay, animation training, body-aware calibration, speech and
voice features, simulation-assisted authoring, and hardware diagnostics. It is
not a general autonomous walking controller; full-body dynamic gait generation
is outside the current scope.

## Projects

| Path | Purpose |
| --- | --- |
| `joi-gtk/` | Linux GTK application and CLI entry point; owns UI, operator workflows, and hardware-service integration. |
| `cartheur-animals-robot/` | Cross-platform Dynamixel, motion, safety, persistence, and sensor library. |
| `docs/` | Operating process, epics, task records, simulation guidance, and session notes. |
| `scene/`, `sim/` | CoppeliaSim authoring assets and simulation outputs. |
| `images/` | Robot references and training visuals. |

The solution is [`Cartheur.Animation.Joi.sln`](Cartheur.Animation.Joi.sln).

## Safety and training policy

Animation Training is the approved workflow for teaching new poses and
routines. Each training day begins with a live `Stable Sitting Position`
capture; training and replay are blocked unless that baseline is valid for the
current day. Motion is guarded by the safety gate and attempts seated recovery
on failure.

Before operating connected hardware:

1. Inspect the robot and work area, and keep an emergency stop / torque-off
   procedure available.
2. Initialize and run the required diagnostics.
3. Capture the day’s seated baseline.
4. Start with seated, upper-body motion and use the GTK Animation Training flow
   to record or replay a routine.

The formal policy, milestones, and acceptance criteria are in
[the Animation Training epic](docs/epics/animation-training-epic.md).

## Prerequisites

- .NET SDK 11.0 (the repository pins SDK `11.0.100` in `global.json`)
- Linux graphical desktop session for the GTK application (`DISPLAY` or
  `WAYLAND_DISPLAY`); CLI commands can run without a desktop session.
- GTK runtime dependencies appropriate to the target Linux distribution.
- Connected Dynamixel hardware only when intentionally running a hardware
  command. The app includes native Dynamixel libraries for x64 and arm64.

Optional capabilities have additional runtime needs:

- AeonVoice for spoken feedback (bundled package data is detected from app
  output).
- PocketSphinx support is packaged for `linux-arm64`.
- CoppeliaSim for offline pose authoring.
- A local Ollama vision model and Stella only for the isolated Atari policy
  trial.

## Build and start

```bash
dotnet build Cartheur.Animation.Joi.sln
dotnet run --project joi-gtk/joi-gtk.csproj
```

Run the application without flags from a graphical Linux session. To see every
CLI command and its arguments:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --help
```

Useful non-motion checks include:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --self-test
dotnet run --project joi-gtk/joi-gtk.csproj -- --full-self-check
dotnet run --project joi-gtk/joi-gtk.csproj -- --speech-recog-status
```

Commands that connect to motors or otherwise move hardware must be used only
under the safety policy above. This includes sweeps, seated tests, baseline
enforcement/recovery, and trained-routine replay.

## Core operator workflow

Capture the same-day seated baseline before a training or replay session:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --capture-stable-sitting
```

Then use the GTK Animation Training window for normal authoring. A saved phrase
can be replayed through the policy-enforced path:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --replay-trained-phrase seated_handshake
```

Useful safety and calibration commands:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --body-calibrate
dotnet run --project joi-gtk/joi-gtk.csproj -- --safety-report
dotnet run --project joi-gtk/joi-gtk.csproj -- --safe-seated-recover
```

`--body-calibrate` is strict by default; pass `--non-strict` only when a
report-only calibration is appropriate. Safety events are written to
`logs/safety-events.log`, and the latest body-awareness report is written to
`logs/body-awareness-last.json`.

## Configuration and persistence

| File or location | Role |
| --- | --- |
| `joi-gtk/config/body-model.json` | Joint graph, locations, axes, and safe bounds for body calibration. |
| `joi-gtk/config/motor-overload-thresholds.json` | Default and per-motor overload, temperature, and voltage guardrails. |
| `joi-gtk/config/seated-human-safe-profile.json` | Seated safety profile. |
| `joi-gtk/config/atari-camera-calibration.json` | Versioned calibration for the Atari camera workflow. |
| `db/positions.db` | Stable seated pose snapshots (`pose_snapshot` and `pose_snapshot_value`). |
| `db/trainings.db` | Captured animation-training sequences (`TrainingSequence`). |

The databases and logs are created beneath the application runtime directory.
Treat configuration changes as safety-sensitive: tune one joint group at a time
and verify monitor alerts before operating hardware.

## Simulation-assisted authoring

CoppeliaSim is an offline pose-sketching tool, not an approval bypass. Create a
session using
[`docs/templates/coppeliasim-session.template.json`](docs/templates/coppeliasim-session.template.json),
with joint names that match `body-model.json`, then import it into training
storage or export a joint-vector log:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --import-sim-training path/to/session.json seated_handshake
dotnet run --project joi-gtk/joi-gtk.csproj -- --export-sim-jvf path/to/session.json sim/seated-handshake.jvf
```

Start with seated upper-body poses, capture the same-day baseline before any
hardware replay, and correct unknown joint names before use. See
[CoppeliaSim integration](docs/process/coppeliasim-integration.md) for the
scene, JSON contract, and full workflow.

## Other supported experiments

- **Voice and speech recognition:** AeonVoice feedback and repo-scoped
  PocketSphinx recognition, including `START`/`STOP` training command windows.
- **IMU-assisted balance work:** serial MPU6050 telemetry can inform
  conservative ankle/hip compensation.
- **Joint-vector bridge:** CoppeliaSim or other producers can send compatible
  `.jvf` frames through the Open-R joint-vector bridge.
- **Atari local-model observation trial:** `--atari-stella-trial` is an
  emulator-only, relay-disabled evaluation of a local vision model. It cannot
  open a serial port or control live Atari hardware. See
  [the experiment guide](docs/atari-local-agent/README.md).

## Further documentation

- [Animation Training epic](docs/epics/animation-training-epic.md)
- [Daily agent prompts and operating process](docs/process/daily-agent-prompts.md)
- [CoppeliaSim integration](docs/process/coppeliasim-integration.md)
- [Animation-training task index](docs/tasks/README.md)
- [Robot library notes](cartheur-animals-robot/README.md)
