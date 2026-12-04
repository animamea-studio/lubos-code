# Live Robot Prototype Testing Advice

## Decision

Do not use the current software for unrestricted, standing, walking, or
unattended live-robot testing. The application builds successfully, and it has
useful monitoring and baseline safeguards, but its current safety controls do
not yet establish a sufficient independent protection layer for a physical
prototype.

Until the blockers below are closed, limit work to offline simulation or
restrained, seated, single-joint bench tests with a qualified operator and a
physical emergency stop.

## Blocking issues

1. **Serial buses can be guessed automatically.** When `ARTHUR_UPPER_PORT` or
   `ARTHUR_LOWER_PORT` is absent, the application selects a `/dev/ttyUSB*` or
   `/dev/ttyACM*` device. Linux enumeration can change after reconnecting a
   USB device, which can result in the wrong bus being opened.

   Required fix: require both variables at startup, prefer stable
   `/dev/serial/by-id/...` paths, display the resolved mapping for operator
   confirmation, and refuse initialization when either mapping is absent or
   identical.

2. **The software emergency stop is not a whole-robot emergency stop.** The
   exposed emergency-stop path disables lower-body torque only, and it depends
   on a responding lower bus. Software cannot substitute for a hardware safety
   circuit.

   Required fix: install and validate a physical, normally-closed E-stop that
   removes actuator power or torque independently of the application. Add a
   software all-bus torque-off path that does not require a preliminary probe,
   then verify each torque-off response.

3. **Generic motion commands do not enforce per-motor target limits.** Motion
   targets are passed through to the Dynamixel transport after a presence
   check. The body-model limits are used by calibration, not as a mandatory
   command gate.

   Required fix: validate every target against a hardware-verified per-motor
   min/max range, maximum delta from present position, maximum velocity, and
   permitted motor model before torque is enabled or a command is sent.

4. **Safety monitoring is not continuous during interpolation.** The safety
   gate checks before and after a multi-step motion. A fault developing during
   a move may be recognized only after the complete command sequence.

   Required fix: re-check communication, load, temperature, voltage, and
   position error between interpolation frames; stop immediately on a fault.
   Keep an independent hardware watchdog for the actuator-power path.

5. **Actuator model and position-range assumptions are inconsistent.** The
   transport uses Dynamixel protocol 1, the body model permits up to 4095, and
   the seated-safe profile uses 0–1023. These assumptions must be reconciled
   per installed actuator; an incorrect range can yield unsafe goals.

   Required fix: create a versioned hardware manifest containing each motor’s
   ID, bus, model, protocol, firmware, direction, home offset, hard limits,
   soft limits, torque limit, and safe speed. Reject a configuration that does
   not match a live scan.

6. **Torque-off success is not proven after a failure.** The fail-safe path is
   best effort and can hide a failed torque-off command.

   Required fix: report and latch a fault when any torque-off command cannot
   be acknowledged. Operators must have a physical means to remove actuator
   power immediately.

## Required readiness gate

All items below must pass before allowing any powered motion.

- [ ] A physical E-stop is installed, reachable by the operator, tested at
  every session, and removes actuator power/torque independently of software.
- [ ] The robot is restrained or otherwise supported for the planned test; the
  work area is clear and an operator has an explicit stop role.
- [ ] `ARTHUR_UPPER_PORT` and `ARTHUR_LOWER_PORT` point to verified stable
  `/dev/serial/by-id/...` paths. The upper/lower mapping and motor IDs are
  confirmed with torque disabled.
- [ ] A live scan matches the versioned hardware manifest exactly. Any missing,
  duplicate, or unexpected motor blocks the session.
- [ ] Per-motor mechanical limits, position units, direction, and torque/speed
  limits have been measured and reviewed for the installed robot.
- [ ] Motion commands enforce the verified target, delta, velocity, and torque
  limits before every write and monitor telemetry during every move.
- [ ] Whole-robot torque-off is acknowledged and tested for communication loss,
  over-temperature, over-load, undervoltage, and application failure.
- [ ] A same-day seated baseline is captured only after the preceding checks
  pass; body calibration passes in strict mode.
- [ ] The exact routine has passed offline simulation and a torque-limited,
  single-joint test before a multi-joint replay.
- [ ] An operator records the test configuration, hardware manifest revision,
  safety-log location, result, and anomalies.

## Staged validation sequence

1. **Offline:** validate the session JSON and all targets against the hardware
   manifest; run simulation only.
2. **Unpowered:** confirm wiring, joint labels, motor IDs, bus assignments,
   mechanical stops, and E-stop operation.
3. **Powered, torque disabled:** scan buses and read telemetry; confirm no
   unexpected devices or unsafe temperature/voltage readings.
4. **Single motor:** with the robot restrained, enable one verified joint at a
   conservative torque and speed limit; test a small move and prove stop/fault
   behavior.
5. **Seated upper body:** progress from one joint to a trained, slow, seated
   routine with continuous monitoring and recovery validation.
6. **Multi-joint / lower body:** proceed only after a documented safety review
   of results from every earlier stage. Standing and gait work require separate
   support, fall-protection, and stop-distance planning.

## Current code evidence

- `RobotControlService.Initialize` scans the lower bus and records monitoring
  data, but it invokes automatic Linux bus mapping first.
- `ExecuteMotionWithSafety` performs pre- and post-motion safety checks and
  attempts scoped torque-off on a fault.
- `MoveToPositions` forwards a supplied target dictionary to smooth motor
  interpolation without applying body-model bounds.
- `EmergencyStopLower` disables only lower-body torque.

These safeguards are a useful basis for the required work; they are not a
replacement for an independent safety system or a hardware-specific validation
record.
