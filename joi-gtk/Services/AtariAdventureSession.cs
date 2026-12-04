using System;
using System.IO;
using System.IO.Ports;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace joi_gtk.Services;

/// <summary>
/// Host-side client for the fail-neutral Nano relay bridge in the atari-2600
/// sibling project. The only commands written to the bridge are its documented
/// SET/STOP protocol; it validates legal masks and bounded hold times again.
/// </summary>
public sealed class AtariAdventureSession : IDisposable
{
    const int MaxHoldMilliseconds = 250;
    readonly object _sync = new();
    SerialPort _serial;
    StreamWriter _log;
    string _frameDirectory;
    int _frameNumber;
    int _lastMask;
    AtariAction _lastRequestedAction;
    AtariAction _lastConfirmedAction;
    readonly Queue<AtariPolicyFrame> _frameHistory = new();

    public bool IsConnected => _serial?.IsOpen == true;
    public string SessionDirectory { get; private set; }
    /// <summary>The latest calibrated observations, oldest to newest, for an Atari policy.</summary>
    public IReadOnlyList<AtariPolicyFrame> FrameHistory { get { lock (_sync) return _frameHistory.ToArray(); } }

    public void Start(string serialDevice, string calibrationVersion = null)
    {
        if (string.IsNullOrWhiteSpace(serialDevice))
            throw new ArgumentException("Choose the Nano serial device.", nameof(serialDevice));
        Stop();

        string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        SessionDirectory = Path.Combine(AppContext.BaseDirectory, "logs", "atari-adventure", stamp);
        _frameDirectory = Path.Combine(SessionDirectory, "frames");
        Directory.CreateDirectory(_frameDirectory);
        _log = new StreamWriter(Path.Combine(SessionDirectory, "episode.jsonl"), append: false, Encoding.UTF8) { AutoFlush = true };
        _serial = new SerialPort(serialDevice, 115200, Parity.None, 8, StopBits.One)
        {
            Handshake = Handshake.None,
            WriteTimeout = 1000,
            ReadTimeout = 1000,
            DtrEnable = false,
            RtsEnable = false
        };
        try
        {
            _serial.Open();
            WriteEvent("session-start", new { serialDevice, protocol = "SET <mask> <duration_ms>; STOP", source = "atari-adventure-window", calibrationVersion });
            SendMask(0, 1); // Ask the bridge to prove a neutral command path before play.
        }
        catch
        {
            Stop();
            throw;
        }
    }

    public void SendMask(int mask, int durationMilliseconds)
    {
        if (!IsConnected) throw new InvalidOperationException("Connect the Atari Nano bridge first.");
        Validate(mask, durationMilliseconds);
        lock (_sync)
        {
            string command = $"SET {mask} {durationMilliseconds}\\n";
            _serial.Write(command);
            _lastMask = mask;
            _lastRequestedAction = AtariAction.Request(mask, durationMilliseconds, command.TrimEnd());
            WriteEvent("requested-action", _lastRequestedAction);
            ConfirmAction(mask, durationMilliseconds, command.TrimEnd());
        }
    }

    public void StopInputs()
    {
        lock (_sync)
        {
            if (_serial?.IsOpen == true)
            {
                try
                {
                    _serial.Write("STOP\\n");
                    _lastRequestedAction = AtariAction.Request(0, 0, "STOP");
                    WriteEvent("requested-action", _lastRequestedAction);
                    ConfirmAction(0, 0, "STOP");
                }
                catch { /* bridge watchdog still fails neutral */ }
            }
            _lastMask = 0;
            WriteEvent("stop", new { command = "STOP" });
        }
    }

    public void ObserveFrame(byte[] jpeg, DateTime? processedTimestampUtc = null, long? processedMonotonicMilliseconds = null)
    {
        if (jpeg == null || jpeg.Length == 0) return;
        lock (_sync)
        {
            int number = ++_frameNumber;
            DateTime timestampUtc = processedTimestampUtc ?? DateTime.UtcNow;
            long monotonicMilliseconds = processedMonotonicMilliseconds ?? Environment.TickCount64;
            _frameHistory.Enqueue(new AtariPolicyFrame(number, jpeg.ToArray(), timestampUtc, monotonicMilliseconds));
            while (_frameHistory.Count > 4) _frameHistory.Dequeue();
            // Five fps is enough to replay action timing while bounding disk use.
            string frameFile = null;
            if (IsConnected && number % 3 == 0)
            {
                frameFile = $"frames/{number:D7}.jpg";
                File.WriteAllBytes(Path.Combine(SessionDirectory, frameFile), jpeg);
            }
            WriteEvent("processed-frame", new { frame = number, bytes = jpeg.Length, file = frameFile, processedTimestampUtc = timestampUtc, processedMonotonicMilliseconds = monotonicMilliseconds, requestedAction = _lastRequestedAction, nanoConfirmedAction = _lastConfirmedAction });
        }
    }

    void ConfirmAction(int expectedMask, int expectedDurationMilliseconds, string command)
    {
        string reply = _serial.ReadLine()?.Trim();
        string[] tokens = reply?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
        if (tokens.Length < 2 || !string.Equals(tokens[0], "OK", StringComparison.Ordinal) || !int.TryParse(tokens[1], out int appliedMask) || appliedMask != expectedMask)
        {
            WriteEvent("nano-action-unconfirmed", new { command, reply });
            throw new IOException($"Nano did not confirm {command}: {reply ?? "no reply"}");
        }
        _lastConfirmedAction = AtariAction.Confirmed(appliedMask, expectedDurationMilliseconds, command, reply);
        WriteEvent("nano-confirmed-action", _lastConfirmedAction);
    }

    static void Validate(int mask, int durationMilliseconds)
    {
        if (mask < 0 || mask > 31 || (mask & 3) == 3 || (mask & 12) == 12)
            throw new ArgumentException("Joystick mask must be legal: no opposing directions and only bits 0-4.", nameof(mask));
        if (durationMilliseconds < 1 || durationMilliseconds > MaxHoldMilliseconds)
            throw new ArgumentOutOfRangeException(nameof(durationMilliseconds), "The Nano bridge allows holds from 1 to 250 ms.");
    }

    void WriteEvent(string type, object payload)
    {
        if (_log == null) return;
        _log.WriteLine(JsonSerializer.Serialize(new { timestampUtc = DateTime.UtcNow, monotonicMilliseconds = Environment.TickCount64, type, payload }));
    }

    public void Stop()
    {
        StopInputs();
        _serial?.Dispose(); _serial = null;
        _log?.Dispose(); _log = null;
    }

    public void Dispose() => Stop();
}

public sealed record AtariPolicyFrame(int Number, byte[] Jpeg, DateTime ProcessedTimestampUtc, long ProcessedMonotonicMilliseconds);
public sealed record AtariAction(int Mask, int DurationMilliseconds, string Command, DateTime TimestampUtc, long MonotonicMilliseconds, string NanoReply)
{
    public static AtariAction Request(int mask, int durationMilliseconds, string command) => new(mask, durationMilliseconds, command, DateTime.UtcNow, Environment.TickCount64, null);
    public static AtariAction Confirmed(int mask, int durationMilliseconds, string command, string nanoReply) => new(mask, durationMilliseconds, command, DateTime.UtcNow, Environment.TickCount64, nanoReply);
}
