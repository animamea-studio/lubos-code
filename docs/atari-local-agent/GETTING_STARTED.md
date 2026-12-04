# Getting Started: Offline Stella Trial

This is Experiment 1: Stella plus a local vision model. It only logs proposed
actions; it cannot access the Nano relay or real Atari hardware.

1. Download the local vision model once:

   ```bash
   ollama pull qwen3-vl:4b
   ```

2. Start the local model server in a separate terminal if it is not already
   running:

   ```bash
   ollama serve
   ```

3. Start Stella with a legally obtained *Adventure* ROM. Leave the game visible
   and unobscured on the desktop.

4. From this repository, run an eight-decision trial:

   ```bash
   dotnet run --project joi-gtk/joi-gtk.csproj -- --atari-stella-trial qwen3-vl:4b 8
   ```

5. Review the screenshots and proposed text actions in:

   ```text
   joi-gtk/bin/Debug/net11.0/logs/atari-stella-trial/<timestamp>/
   ```

If screenshot capture fails, run the command from the graphical desktop session,
not an SSH or sandbox terminal. Wayland uses Spectacle; X11 uses ImageMagick.

For model storage, setup details, and troubleshooting, see [README.md](README.md).
