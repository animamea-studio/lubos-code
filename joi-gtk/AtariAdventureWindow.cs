using Gtk;
using joi_gtk.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace joi_gtk;

/// <summary>Owns the camera, calibrated observations, policy history, and relay session for a live Atari run.</summary>
public sealed class AtariAdventureWindow : Window
{
    const int Up = 1, Down = 2, Left = 4, Right = 8, Fire = 16;
    readonly AtariAdventureSession _session = new();
    readonly ComboBoxText _cameraDevice = new(), _serialDevice = new();
    readonly Entry _holdMilliseconds = new() { Text = "100", WidthChars = 4 };
    readonly Label _status = new("Camera idle. Start the calibrated Atari camera, then connect the Nano bridge.");
    readonly Image _previewImage = new();
    readonly Button _startCameraButton, _stopCameraButton;
    readonly List<string> _cameraPaths = new();
    readonly AtariCameraCalibration _calibration;
    Process _cameraProcess;
    CancellationTokenSource _cameraCts;

    public AtariAdventureWindow() : base("Real Atari 2600 Adventure")
    {
        GtkProcessIdentityService.ApplyWindowClass(this); GtkWindowIconService.Apply(this);
        SetDefaultSize(900, 700); BorderWidth = 12;
        _calibration = AtariCameraCalibration.Load(out string calibrationPath);
        DeleteEvent += (_, e) => { StopCamera(); _session.Dispose(); e.RetVal = false; };
        Box root = new(Orientation.Vertical, 8); Add(root);
        root.PackStart(new Label("Adventure on original Atari 2600 — calibrated camera observation and Nano relay control") { Xalign = 0 }, false, false, 0);
        root.PackStart(new Label($"Calibration: {_calibration.Version} ({calibrationPath}). Preview and policy history use the same rectified crop.") { Xalign = 0, LineWrap = true }, false, false, 0);
        root.PackStart(new Label("All relay contacts remain dry and fail neutral. Keep the original joystick available; do not connect it in parallel with the relay bridge.") { Xalign = 0, LineWrap = true }, false, false, 0);
        Box camera = new(Orientation.Horizontal, 8);
        camera.PackStart(new Label("Camera") { Xalign = 0 }, false, false, 0); camera.PackStart(_cameraDevice, false, false, 0);
        camera.PackStart(Button("Refresh cameras", (_, _) => FindCameraDevices()), false, false, 0);
        _startCameraButton = Button("Start camera", (_, _) => StartCamera()); _stopCameraButton = Button("Stop camera", (_, _) => StopCamera()); _stopCameraButton.Sensitive = false;
        camera.PackStart(_startCameraButton, false, false, 0); camera.PackStart(_stopCameraButton, false, false, 0); root.PackStart(camera, false, false, 0);
        Box connection = new(Orientation.Horizontal, 8);
        connection.PackStart(new Label("Nano serial device") { Xalign = 0 }, false, false, 0); connection.PackStart(_serialDevice, false, false, 0);
        connection.PackStart(Button("Refresh", (_, _) => FindSerialDevices()), false, false, 0); connection.PackStart(Button("Connect & record", (_, _) => Connect()), false, false, 0);
        connection.PackStart(Button("STOP / neutral", (_, _) => Stop()), false, false, 0); connection.PackStart(new Label("Hold ms") { Xalign = 0 }, false, false, 0); connection.PackStart(_holdMilliseconds, false, false, 0); root.PackStart(connection, false, false, 0);
        Grid pad = new() { RowSpacing = 4, ColumnSpacing = 4 };
        pad.Attach(Button("Up", (_, _) => Send(Up)), 1, 0, 1, 1); pad.Attach(Button("Left", (_, _) => Send(Left)), 0, 1, 1, 1); pad.Attach(Button("Fire", (_, _) => Send(Fire)), 1, 1, 1, 1); pad.Attach(Button("Right", (_, _) => Send(Right)), 2, 1, 1, 1); pad.Attach(Button("Down", (_, _) => Send(Down)), 1, 2, 1, 1);
        root.PackStart(pad, false, false, 0); root.PackStart(_status, false, false, 0);
        ScrolledWindow previewScroll = new() { HscrollbarPolicy = PolicyType.Automatic, VscrollbarPolicy = PolicyType.Automatic }; previewScroll.Add(_previewImage); root.PackStart(previewScroll, true, true, 0);
        FindCameraDevices(); FindSerialDevices();
    }

    static Button Button(string text, EventHandler handler) { Button b = new(text); b.Clicked += handler; return b; }
    void FindCameraDevices() { _cameraDevice.RemoveAll(); _cameraPaths.Clear(); if (Directory.Exists("/dev")) _cameraPaths.AddRange(Directory.EnumerateFiles("/dev", "video*").Where(p => Regex.IsMatch(System.IO.Path.GetFileName(p), "^video\\d+$")).OrderBy(p => p)); foreach (string path in _cameraPaths) _cameraDevice.AppendText(path); if (_cameraPaths.Count > 0) _cameraDevice.Active = 0; }
    void FindSerialDevices() { _serialDevice.RemoveAll(); IEnumerable<string> ports = Directory.Exists("/dev") ? Directory.EnumerateFiles("/dev", "tty*").Where(p => p.Contains("ttyACM") || p.Contains("ttyUSB")).OrderBy(p => p) : Array.Empty<string>(); foreach (string port in ports) _serialDevice.AppendText(port); if (_serialDevice.Active < 0) _serialDevice.Active = 0; }
    void StartCamera()
    {
        StopCamera(); int selected = _cameraDevice.Active; if (selected < 0 || selected >= _cameraPaths.Count) { _status.Text = "Select an Atari camera device first."; return; }
        string device = _cameraPaths[selected];
        try
        {
            if (!TryResolveCaptureArgs(device, out string captureArgs)) throw new InvalidOperationException("no compatible V4L2 capture format found.");
            _cameraCts = new CancellationTokenSource();
            _cameraProcess = new Process { StartInfo = new ProcessStartInfo { FileName = "ffmpeg", Arguments = $"-hide_banner -loglevel error {captureArgs} -vf \"{_calibration.ToFfmpegVideoFilter()}\" -f mjpeg pipe:1", RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } };
            if (!_cameraProcess.Start()) throw new InvalidOperationException("Unable to start ffmpeg camera process.");
            _ = Task.Run(() => PumpFrames(_cameraProcess.StandardOutput.BaseStream, _cameraCts.Token)); _ = Task.Run(() => CaptureErrors(_cameraProcess.StandardError, _cameraCts.Token));
            _startCameraButton.Sensitive = false; _stopCameraButton.Sensitive = true; _status.Text = $"Camera streaming from {device}; calibration {_calibration.Version} applied.";
        }
        catch (Exception ex) { _status.Text = $"Camera start error: {ex.Message}"; StopCamera(); }
    }
    void StopCamera() { _cameraCts?.Cancel(); _cameraCts?.Dispose(); _cameraCts = null; try { if (_cameraProcess?.HasExited == false) _cameraProcess.Kill(); } catch { } _cameraProcess?.Dispose(); _cameraProcess = null; _startCameraButton.Sensitive = true; _stopCameraButton.Sensitive = false; }
    void PumpFrames(Stream stdout, CancellationToken token)
    {
        byte[] chunk = new byte[8192]; List<byte> buffer = new(512 * 1024);
        while (!token.IsCancellationRequested && stdout.Read(chunk, 0, chunk.Length) is int read && read > 0)
        {
            for (int i = 0; i < read; i++) buffer.Add(chunk[i]);
            while (TryExtractJpegFrame(buffer, out byte[] frame)) Application.Invoke(delegate { if (token.IsCancellationRequested) return; try { _session.ObserveFrame(frame, DateTime.UtcNow, Environment.TickCount64); using MemoryStream s = new(frame); Gdk.Pixbuf next = new(s); Gdk.Pixbuf old = _previewImage.Pixbuf; _previewImage.Pixbuf = next; old?.Dispose(); } catch (Exception ex) { _status.Text = $"Camera frame error: {ex.Message}"; } });
        }
    }
    async Task CaptureErrors(StreamReader stderr, CancellationToken token) { while (!token.IsCancellationRequested && await stderr.ReadLineAsync() is string line && !string.IsNullOrWhiteSpace(line)) Application.Invoke(delegate { _status.Text = $"Camera: {line}"; }); }
    static bool TryResolveCaptureArgs(string device, out string captureArgs) { string[] candidates = { $"-f video4linux2 -framerate 15 -i \"{device}\"", $"-f video4linux2 -framerate 30 -video_size 640x480 -i \"{device}\"", $"-f video4linux2 -input_format mjpeg -framerate 30 -video_size 640x480 -i \"{device}\"", $"-f video4linux2 -input_format yuyv422 -framerate 15 -video_size 320x240 -i \"{device}\"" }; foreach (string args in candidates) if (ProbeCaptureArgs(args)) { captureArgs = args; return true; } captureArgs = null; return false; }
    static bool ProbeCaptureArgs(string args) { try { using Process p = new() { StartInfo = new ProcessStartInfo { FileName = "ffmpeg", Arguments = $"-hide_banner -loglevel error {args} -frames:v 1 -f null -", RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } }; return p.Start() && p.WaitForExit(1200) && p.ExitCode == 0; } catch { return false; } }
    static bool TryExtractJpegFrame(List<byte> buffer, out byte[] frame) { frame = null; int start = -1, end = -1; for (int i = 0; i < buffer.Count - 1; i++) if (buffer[i] == 255 && buffer[i + 1] == 216) { start = i; break; } if (start < 0) { if (buffer.Count > 1) buffer.RemoveRange(0, buffer.Count - 1); return false; } for (int i = start + 2; i < buffer.Count - 1; i++) if (buffer[i] == 255 && buffer[i + 1] == 217) { end = i + 1; break; } if (end < 0) { if (start > 0) buffer.RemoveRange(0, start); if (buffer.Count > 8 * 1024 * 1024) buffer.Clear(); return false; } frame = buffer.GetRange(start, end - start + 1).ToArray(); buffer.RemoveRange(0, end + 1); return true; }
    void Connect() { try { _session.Start(_serialDevice.ActiveText, _calibration.Version); _status.Text = $"Bridge connected. Recording calibrated frames/actions in {_session.SessionDirectory}"; } catch (Exception ex) { _status.Text = $"Connect failed: {ex.Message}"; } }
    void Stop() { _session.StopInputs(); _status.Text = "STOP confirmed by Nano (or bridge unavailable); relay requested neutral."; }
    void Send(int mask) { try { if (!int.TryParse(_holdMilliseconds.Text, out int hold)) throw new ArgumentException("Hold must be an integer between 1 and 250."); _session.SendMask(mask, hold); _status.Text = $"Nano confirmed mask {mask} for {hold} ms."; } catch (Exception ex) { _status.Text = $"Input not sent: {ex.Message}"; } }
}
