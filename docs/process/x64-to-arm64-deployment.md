# x64 Development and arm64 Deployment

## Purpose

This repository supports development on a Linux x64 workstation and deployment
to the future Linux arm64 robot computer. This document is the required
architecture handoff for agents and operators.

An x64 build or test is not evidence that the robot is ready on arm64. Native
libraries, serial timing, device permissions, camera access, GPIO/I2C support,
and attached hardware must be validated again on the final arm64 computer.

## Supported architecture flow

| Phase | Target | What it validates | What it does not validate |
| --- | --- | --- | --- |
| Development | `linux-x64` | .NET 11 build, GTK behavior, persistence, simulation, configuration, and non-motion integration. | arm64-native dependencies or final-computer hardware behavior. |
| Release build | `linux-arm64` | The arm64 dependency graph and deployable artifact. | The physical robot until the artifact runs on its computer. |
| Prototype acceptance | arm64 robot computer | Native libraries, serial buses, sensors, safety paths, and restrained live hardware behavior. | Unrestrained, standing, or autonomous operation. |

## Repository support

`joi-gtk` targets `net11.0` and includes both Dynamixel native libraries:

- `cartheur-animals-robot/lib/libdxl_x64_c.so`
- `cartheur-animals-robot/lib/libdxl_arm64_c.so`

At startup, `Program.ConfigureNativeResolver` selects the x64 library for an
x64 process and the arm64 library for an arm64 process. AeonVoice assets are
also copied for `linux-x64` and `linux-arm64` by the project build target.

Do not copy a `bin/` directory between architectures. Build output contains
architecture-specific executables and native dependencies. Generate a separate
publish output for every runtime identifier.

## Build and publish

Restore and build on the development workstation:

```bash
dotnet restore Cartheur.Animation.Joi.sln
dotnet build Cartheur.Animation.Joi.sln --no-restore -c Release
```

Create a framework-dependent x64 test artifact:

```bash
dotnet publish joi-gtk/joi-gtk.csproj -c Release \
  -r linux-x64 --self-contained false \
  -o artifacts/publish/linux-x64
```

Create a separate framework-dependent arm64 deployment artifact:

```bash
dotnet publish joi-gtk/joi-gtk.csproj -c Release \
  -r linux-arm64 --self-contained false \
  -o artifacts/publish/linux-arm64
```

Framework-dependent deployment requires a compatible .NET 11 runtime on the
target computer. If the fab computer cannot be provisioned with that runtime,
publish an arm64 self-contained artifact instead:

```bash
dotnet publish joi-gtk/joi-gtk.csproj -c Release \
  -r linux-arm64 --self-contained true \
  -o artifacts/publish/linux-arm64-self-contained
```

`artifacts/` is intentionally ignored by Git. Release artifacts must be
versioned and transferred through the approved release channel, not committed
as build output.

## x64 test boundary

An x64 workstation is appropriate for:

- solution restore/build and package compatibility;
- GTK application startup and operator-flow checks;
- SQLite, training-session, configuration, logging, speech, and simulation
  tests;
- protocol and telemetry checks using safe fixtures or an explicitly connected
  robot;
- restrained, seated single-joint tests only when the physical safety controls
  in `LIVE_ROBOT_TESTING_ADVICE.md` are satisfied.

An x64 pass does not approve an arm64 deployment or unrestricted robot motion.

## Required arm64 acceptance run

Before enabling any robot motion on the fab-built computer:

1. Confirm the operating system is 64-bit Linux and `dotnet --info` reports a
   .NET 11 arm64 runtime, unless using the self-contained artifact.
2. Deploy the freshly published `linux-arm64` artifact; do not reuse
   `linux-x64` or a development `bin/` folder.
3. Confirm the arm64 Dynamixel library loads and that package-native speech,
   SQLite, and serial assets load without fallback errors.
4. Bind `ARTHUR_UPPER_PORT` and `ARTHUR_LOWER_PORT` to verified stable
   `/dev/serial/by-id/...` paths. Do not rely on automatic `/dev/ttyUSB*` or
   `/dev/ttyACM*` selection.
5. Verify Linux device permissions/udev rules for serial, GPIO/I2C, camera, and
   audio devices.
6. With actuator torque disabled, scan and compare all motor IDs and buses
   against the versioned hardware manifest.
7. Test the independent physical emergency stop and whole-robot torque-off
   behavior before enabling a single actuator.
8. Run body calibration in strict mode, capture the same-day stable seated
   baseline, and perform restrained, torque-limited, single-joint tests.
9. Record the artifact version, Git commit, computer image, hardware manifest,
   configuration revision, operator, safety-log location, and result.

Do not proceed to multi-joint, lower-body, standing, walking, or unattended
operation without satisfying the live-prototype readiness gate in
[`LIVE_ROBOT_TESTING_ADVICE.md`](../../LIVE_ROBOT_TESTING_ADVICE.md).

## Instructions for future agents

- Keep `net11.0` as the common target framework unless an approved migration
  changes it.
- Preserve both Dynamixel architecture-specific libraries and test each through
  a fresh publish artifact.
- Do not commit `bin/`, `obj/`, logs, databases, or `artifacts/` output.
- Treat a cross-published arm64 build as a packaging check, not a hardware
  safety approval.
- Do not change port mapping, motion limits, or safety behavior based only on
  x64 results; require a documented arm64 hardware-in-the-loop validation.
