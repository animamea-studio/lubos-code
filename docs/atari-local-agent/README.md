# Offline Stella Agent — Experiment 1

This guide sets up the first Atari experiment: a local vision model watches a
running Stella emulator and proposes conservative joystick actions as text.

For the short version, see [Getting Started](GETTING_STARTED.md).

It does **not** connect to the Nano, open a serial device, send relay commands,
or control a real Atari. Every trial record is marked `relay=disabled`.

## What you need

- Linux graphical desktop with Wayland or X11 access.
- [Stella](https://stella-emu.github.io/stella/), already installed on this machine.
- [Ollama](https://ollama.com/) installed locally.
- At least 10 GB free disk space for a first vision model and working space.
- An *Adventure* ROM that you are entitled to use. Do not add ROMs to this
  repository.

## 1. Choose model storage

Do not store models in this repository. A standard Linux Ollama service stores
them under `/usr/share/ollama/.ollama/models`.

If that volume is too small, use a dedicated data location such as
`/mnt/models/ollama`. Configure the Ollama system service with a systemd
override:

```ini
# sudo systemctl edit ollama
[Service]
Environment="OLLAMA_MODELS=/mnt/models/ollama"
```

Create the directory, grant the Ollama service user access, then reload and
restart the service:

```bash
sudo install -d -o ollama -g ollama /mnt/models/ollama
sudo systemctl daemon-reload
sudo systemctl restart ollama
```

If you run `ollama serve` manually rather than as a service, start it from a
shell where `OLLAMA_MODELS` is set to the desired directory.

## 2. Download a local vision model

Start with the 4B Qwen vision-language model:

```bash
ollama pull qwen3-vl:4b
```

It is roughly 3.3 GB. On a constrained machine use `qwen3-vl:2b` instead;
expect lower visual reasoning quality. Confirm the download with:

```bash
ollama list
```

## 3. Start the local server

If Ollama is not already running as a service, run this in a separate terminal:

```bash
ollama serve
```

The trial uses only `http://127.0.0.1:11434`; it does not send screenshots to
the internet. The initial model download is the only step that requires network
access.

## 4. Run Stella

Launch Stella with your legal *Adventure* ROM. Keep the game window visible and
unobscured on the desktop. The trial captures the full desktop, so
close or hide unrelated private windows first.

## 5. Run a relay-free trial

From the repository root, while Stella is visible:

```bash
dotnet run --project joi-gtk/joi-gtk.csproj -- --atari-stella-trial qwen3-vl:4b 8
```

The final number is the number of decisions (1–60). For each desktop screenshot
the local model must return one JSON action:

```json
{"action":"NONE|UP|DOWN|LEFT|RIGHT|FIRE","duration_ms":0,"reason":"short observation"}
```

Invalid, uncertain, or malformed answers become `NONE`; values outside the
0–250 ms range are rejected. The program prints proposed actions but never
presses emulator keys or opens a relay port.

## Logs and review

Each run is stored under:

```text
joi-gtk/bin/Debug/net11.0/logs/atari-stella-trial/<UTC timestamp>/
```

The directory contains captured `screen-*.jpg` frames and `trial.jsonl`. Review
the screenshots, model responses, and proposed actions before changing the
experiment scope.

## Troubleshooting

- `could not connect to ollama server`: start `ollama serve` or start the
  installed `ollama` service.
- `model not found`: run `ollama pull qwen3-vl:4b` and use that exact name.
- Screenshot capture failure: run the command in the graphical desktop session,
  not over a detached SSH/sandbox session. The trial uses KDE Spectacle on
  Wayland and ImageMagick (`import -window root`) on X11.
- Slow decisions: reduce the decision count, use `qwen3-vl:2b`, or add suitable
  local GPU support. Do not raise action duration or connect hardware to mask
  model latency.

## Experiment boundary

1. **Experiment 1:** Stella + local model + logs only.
2. **Experiment 2:** local model + Nano relay + visible decision LEDs.
3. **Experiment 3:** OpenAI vision-model comparison after experiments 1 and 2
   have an established, reviewable baseline.
