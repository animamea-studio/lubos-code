using Cartheur.Animals.Robot;
using Gtk;
using joi_gtk.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace joi_gtk;

internal static class Program
{
    public static void Main(string[] args)
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        ConfigureNativeResolver();
        EnsureRuntimeFolders();

        if (args.Length > 0 &&
            (string.Equals(args[0], "--help", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(args[0], "-h", StringComparison.OrdinalIgnoreCase)))
        {
            PrintHelp();
            return;
        }

        if (args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
        {
            RunSelfTest();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--full-self-check", StringComparison.OrdinalIgnoreCase))
        {
            RunFullSelfCheck();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--probe", StringComparison.OrdinalIgnoreCase))
        {
            RunBusProbe();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--ankle-sweep", StringComparison.OrdinalIgnoreCase))
        {
            RunAnkleSweepTest();
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--sweep", StringComparison.OrdinalIgnoreCase))
        {
            RunSingleMotorSweep(args[1]);
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--sweep-group", StringComparison.OrdinalIgnoreCase))
        {
            RunSweepGroup(args[1]);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--imu-probe", StringComparison.OrdinalIgnoreCase))
        {
            RunImuProbe();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--voice-test", StringComparison.OrdinalIgnoreCase))
        {
            string text = args.Length > 1
                ? string.Join(" ", args.Skip(1))
                : "Arthur voice test complete.";
            RunVoiceTest(text);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--personality-test", StringComparison.OrdinalIgnoreCase))
        {
            string text = args.Length > 1
                ? string.Join(" ", args.Skip(1))
                : "Initialize completed.";
            RunPersonalityTest(text);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--interactive-toys", StringComparison.OrdinalIgnoreCase))
        {
            RunInteractiveToys();
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--interactive-toys-once", StringComparison.OrdinalIgnoreCase))
        {
            string text = string.Join(" ", args.Skip(1));
            RunInteractiveToysOnce(text);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--interactive-toys-voice", StringComparison.OrdinalIgnoreCase))
        {
            RunInteractiveToysVoice();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--speech-recog-status", StringComparison.OrdinalIgnoreCase))
        {
            RunSpeechRecognitionStatus();
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--speech-recog-file", StringComparison.OrdinalIgnoreCase))
        {
            RunSpeechRecognitionFile(args[1]);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--speech-command-test", StringComparison.OrdinalIgnoreCase))
        {
            RunSpeechCommandWindowTest();
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--replay-trained-phrase", StringComparison.OrdinalIgnoreCase))
        {
            RunReplayTrainedPhrase(args[1]);
            return;
        }
        if (args.Length > 2 && string.Equals(args[0], "--import-sim-training", StringComparison.OrdinalIgnoreCase))
        {
            RunImportSimulationTraining(args[1], args[2]);
            return;
        }
        if (args.Length > 2 && string.Equals(args[0], "--export-sim-jvf", StringComparison.OrdinalIgnoreCase))
        {
            RunExportSimulationJointVectorLog(args[1], args[2]);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--joint-vector-test", StringComparison.OrdinalIgnoreCase))
        {
            string preset = args.Length > 1 ? args[1] : "head-nod";
            string host = args.Length > 2 ? args[2] : "127.0.0.1";
            int port = ParseTopCount(args, 3, 9384);
            RunJointVectorTest(preset, host, port);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--joint-vector-sequence", StringComparison.OrdinalIgnoreCase))
        {
            string host = args.Length > 1 ? args[1] : "127.0.0.1";
            int port = ParseTopCount(args, 2, 9384);
            RunJointVectorSequence(host, port);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--body-calibrate", StringComparison.OrdinalIgnoreCase))
        {
            bool strict = !args.Skip(1).Any(a => string.Equals(a, "--non-strict", StringComparison.OrdinalIgnoreCase));
            RunBodyCalibration(strict);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--seated-handshake-test", StringComparison.OrdinalIgnoreCase))
        {
            int shakes = ParseTopCount(args, 1, 3);
            RunSeatedHandshakeTest(shakes);
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--capture-stable-sitting", StringComparison.OrdinalIgnoreCase))
        {
            RunCaptureStableSittingPosition();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--seated-head-test", StringComparison.OrdinalIgnoreCase))
        {
            RunSeatedHeadTest();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--seated-left-arm-test", StringComparison.OrdinalIgnoreCase))
        {
            RunSeatedLeftArmTest();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--enforce-stable-sitting", StringComparison.OrdinalIgnoreCase))
        {
            RunEnforceStableSittingPosition();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--safe-seated-recover", StringComparison.OrdinalIgnoreCase))
        {
            RunSafeSeatedRecover();
            return;
        }
        if (args.Length > 0 && string.Equals(args[0], "--safety-report", StringComparison.OrdinalIgnoreCase))
        {
            int topN = ParseTopCount(args, 1, 5);
            RunSafetyReport(pathOverride: null, topN);
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--safety-report-file", StringComparison.OrdinalIgnoreCase))
        {
            int topN = ParseTopCount(args, 2, 5);
            RunSafetyReport(args[1], topN);
            return;
        }
        if (args.Length > 1 && string.Equals(args[0], "--atari-stella-trial", StringComparison.OrdinalIgnoreCase))
        {
            int decisions = ParseTopCount(args, 2, 8);
            RunAtariStellaTrial(args[1], decisions);
            return;
        }

        if (!CanStartGtkUi(out string uiReason))
        {
            Console.WriteLine($"GTK_STARTUP status=blocked reason={uiReason}");
            Console.WriteLine("Run CLI mode commands (for example --self-test / --speech-command-test),");
            Console.WriteLine("or launch from a graphical desktop session with DISPLAY/WAYLAND enabled.");
            return;
        }

        GtkProcessIdentityService.Apply();
        Application.Init();
        GtkWindowIconService.ApplyDefault();
        MainWindow window = new();
        window.ShowAll();
        Application.Run();
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run --project joi-gtk -- [flag] [arguments]");
        Console.WriteLine();
        Console.WriteLine("Robot diagnostics and motion:");
        Console.WriteLine("  --self-test");
        Console.WriteLine("  --full-self-check");
        Console.WriteLine("  --probe");
        Console.WriteLine("  --ankle-sweep");
        Console.WriteLine("  --sweep <motor>");
        Console.WriteLine("  --sweep-group <group>");
        Console.WriteLine("  --imu-probe");
        Console.WriteLine("  --body-calibrate [--non-strict]");
        Console.WriteLine();
        Console.WriteLine("Seated safety and recovery:");
        Console.WriteLine("  --capture-stable-sitting");
        Console.WriteLine("  --enforce-stable-sitting");
        Console.WriteLine("  --safe-seated-recover");
        Console.WriteLine("    prints omitted joints, clamped baseline joints, and delta-limited joints to the console");
        Console.WriteLine("  --seated-head-test");
        Console.WriteLine("  --seated-handshake-test [shakes]");
        Console.WriteLine("  --seated-left-arm-test");
        Console.WriteLine();
        Console.WriteLine("Joint vector messaging:");
        Console.WriteLine("  --joint-vector-test <preset> [host] [port]");
        Console.WriteLine("  --joint-vector-sequence [host] [port]");
        Console.WriteLine();
        Console.WriteLine("Speech and interaction:");
        Console.WriteLine("  --voice-test [text]");
        Console.WriteLine("  --personality-test [text]");
        Console.WriteLine("  --interactive-toys");
        Console.WriteLine("  --interactive-toys-once <text>");
        Console.WriteLine("  --interactive-toys-voice");
        Console.WriteLine("  --speech-recog-status");
        Console.WriteLine("  --speech-recog-file <path>");
        Console.WriteLine("  --speech-command-test");
        Console.WriteLine("  --replay-trained-phrase <phrase>");
        Console.WriteLine("  --import-sim-training <session.json> <phrase>");
        Console.WriteLine("  --export-sim-jvf <session.json> <output.jvf>");
        Console.WriteLine();
        Console.WriteLine("Safety logs:");
        Console.WriteLine("  --safety-report [topN]");
        Console.WriteLine("  --safety-report-file <path> [topN]");
        Console.WriteLine("  --atari-stella-trial <local-ollama-vision-model> [decisions]");
        Console.WriteLine();
        Console.WriteLine("Notes:");
        Console.WriteLine("  Run without flags to start the GTK app when DISPLAY or WAYLAND is available.");
        Console.WriteLine("  Use --help or -h to print this message.");
    }

    static bool CanStartGtkUi(out string reason)
    {
        if (!OperatingSystem.IsLinux())
        {
            reason = "unsupported-os-for-this-build";
            return false;
        }

        string display = Environment.GetEnvironmentVariable("DISPLAY") ?? string.Empty;
        string wayland = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(display) || !string.IsNullOrWhiteSpace(wayland))
        {
            reason = "ok";
            return true;
        }

        reason = "no-display-environment";
        return false;
    }

    static void ConfigureNativeResolver()
    {
        NativeLibrary.SetDllImportResolver(
            typeof(Dynamixel).Assembly,
            static (libraryName, _, _) =>
            {
                if (!string.Equals(libraryName, "lib/libdxl_x64_c.so", StringComparison.Ordinal))
                    return IntPtr.Zero;

                string preferredLibrary = RuntimeInformation.ProcessArchitecture == Architecture.Arm64
                    ? "libdxl_arm64_c.so"
                    : "libdxl_x64_c.so";

                string fullPath = Path.Combine(AppContext.BaseDirectory, "lib", preferredLibrary);
                return File.Exists(fullPath) ? NativeLibrary.Load(fullPath) : IntPtr.Zero;
            });
    }

    static void EnsureRuntimeFolders()
    {
        Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "logs"));
        Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "db"));
    }

    static void RunAtariStellaTrial(string model, int decisions)
    {
        try { AtariStellaPolicyTrial.Run(model, decisions); }
        catch (Exception ex) { Console.WriteLine($"ATARI_STELLA_TRIAL status=failed relay=disabled reason={ex.Message}"); }
    }

    static void RunSelfTest()
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        var snapshot = service.ReadMotorMonitoringSnapshot(MotorFunctions.PresentLoadAlarm);
        int overloads = 0;
        int thermalViolations = 0;
        int voltageViolations = 0;
        int commErrors = 0;
        for (int i = 0; i < snapshot.Count; i++)
        {
            var row = snapshot[i];
            if (row.Overload) overloads++;
            if (row.ThermalViolation) thermalViolations++;
            if (row.VoltageViolation) voltageViolations++;
            if (!row.CommunicationOk) commErrors++;
            Console.WriteLine(
                $"{row.MotorName}({row.ID}) zone={row.Location} torque={(row.TorqueOn ? "ON" : "OFF")} " +
                $"load={row.Load}/{row.OverloadThreshold} temp={row.Temperature}/{row.MaxTemperature} " +
                $"volt={row.Voltage}/{row.MinVoltage} overload={row.Overload} thermal={row.ThermalViolation} " +
                $"voltage={row.VoltageViolation} comm={(row.CommunicationOk ? "OK" : "ERR")}");
        }
        Console.WriteLine(
            $"SUMMARY total={snapshot.Count} overloads={overloads} thermal={thermalViolations} " +
            $"voltage={voltageViolations} comm_errors={commErrors}");
        if (snapshot.Count(r => r.Location == "upper" && !r.CommunicationOk) > 0)
            ScanUpperBusBaud();
    }

    static void RunFullSelfCheck()
    {
        FullSelfCheckService service = new();
        Console.WriteLine(service.Run());
    }

    static void ScanUpperBusBaud()
    {
        Console.WriteLine("UPPER BAUD SCAN:");
        int[] baudCandidates = { 1000000, 57600, 115200, 200000, 250000, 500000 };
        byte[] probeIds = { 31, 41, 51 };
        foreach (int baud in baudCandidates)
        {
            Dynamixel.setBaudRate(MotorFunctions.PortNumberUpper, baud);
            int responders = 0;
            foreach (byte id in probeIds)
            {
                Dynamixel.ping(MotorFunctions.PortNumberUpper, MotorFunctions.ProtocolVersion, id);
                int txRxResult = Dynamixel.getLastTxRxResult(MotorFunctions.PortNumberUpper, MotorFunctions.ProtocolVersion);
                byte packetError = Dynamixel.getLastRxPacketError(MotorFunctions.PortNumberUpper, MotorFunctions.ProtocolVersion);
                if (txRxResult == MotorFunctions.ComSuccess && packetError == 0)
                    responders++;
            }

            Console.WriteLine($"  baud={baud} responders={responders}/{probeIds.Length}");
        }
    }

    static void RunBusProbe()
    {
        string upperPort = Environment.GetEnvironmentVariable("ARTHUR_UPPER_PORT") ?? "/dev/ttyUSB0";
        string lowerPort = Environment.GetEnvironmentVariable("ARTHUR_LOWER_PORT") ?? "/dev/ttyUSB1";
        int upper = Dynamixel.portHandler(upperPort);
        int lower = Dynamixel.portHandler(lowerPort);
        Dynamixel.packetHandler();

        bool upperOpened = Dynamixel.openPort(upper);
        bool lowerOpened = Dynamixel.openPort(lower);
        Console.WriteLine($"PORTS upper={upperPort} open={upperOpened} lower={lowerPort} open={lowerOpened}");

        int[] baudCandidates = { 1000000, 57600, 115200, 200000, 250000, 500000 };
        byte[] lowerIds = { 11, 21, 25 };
        byte[] upperIds = { 31, 41, 51 };

        foreach (int baud in baudCandidates)
        {
            int lowerHits = 0;
            int upperHits = 0;

            if (lowerOpened)
            {
                Dynamixel.setBaudRate(lower, baud);
                foreach (byte id in lowerIds)
                {
                    Dynamixel.ping(lower, MotorFunctions.ProtocolVersion, id);
                    int txRxResult = Dynamixel.getLastTxRxResult(lower, MotorFunctions.ProtocolVersion);
                    byte packetError = Dynamixel.getLastRxPacketError(lower, MotorFunctions.ProtocolVersion);
                    if (txRxResult == MotorFunctions.ComSuccess && packetError == 0)
                        lowerHits++;
                }
            }

            if (upperOpened)
            {
                Dynamixel.setBaudRate(upper, baud);
                foreach (byte id in upperIds)
                {
                    Dynamixel.ping(upper, MotorFunctions.ProtocolVersion, id);
                    int txRxResult = Dynamixel.getLastTxRxResult(upper, MotorFunctions.ProtocolVersion);
                    byte packetError = Dynamixel.getLastRxPacketError(upper, MotorFunctions.ProtocolVersion);
                    if (txRxResult == MotorFunctions.ComSuccess && packetError == 0)
                        upperHits++;
                }
            }

            Console.WriteLine($"baud={baud} lower_hits={lowerHits}/{lowerIds.Length} upper_hits={upperHits}/{upperIds.Length}");
        }

        if (upperOpened) Dynamixel.closePort(upper);
        if (lowerOpened) Dynamixel.closePort(lower);
    }

    static void RunAnkleSweepTest()
    {
        RunSingleMotorSweep("r_ankle_y", "ANKLE");
    }

    static void RunSingleMotorSweep(string motor, string label = "SWEEP")
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());

        byte id = Motor.ReturnID(motor);
        if (id == 0)
            throw new InvalidOperationException($"Unknown motor '{motor}'.");
        string location = Motor.ReturnLocation(motor);
        int port = location == "upper" ? MotorFunctions.PortNumberUpper : MotorFunctions.PortNumberLower;
        MotorFunctions.SetBaudRate(location);

        ushort cwLimit = Dynamixel.read2ByteTxRx(port, MotorFunctions.ProtocolVersion, id, 6);
        ushort ccwLimit = Dynamixel.read2ByteTxRx(port, MotorFunctions.ProtocolVersion, id, 8);
        int current = service.ReadPositions(new[] { motor })[motor];
        byte torqueBefore = Dynamixel.read1ByteTxRx(port, MotorFunctions.ProtocolVersion, id, (ushort)MotorFunctions.MxAddress);

        Console.WriteLine($"{label}_SETUP motor={motor} id={id} zone={location} cw={cwLimit} ccw={ccwLimit} current={current} torque_before={(torqueBefore == 1 ? "ON" : "OFF")}");

        service.SetTorqueOn(new[] { motor });
        Thread.Sleep(100);

        // Keep sweep local around the currently observed joint position to avoid hard-stop loading.
        int margin = 50;
        int safeSpanFromCurrent = 120;
        int low = Math.Max(Math.Max(cwLimit + margin, 0), current - safeSpanFromCurrent);
        int high = Math.Min(Math.Min(ccwLimit - margin, 4095), current + safeSpanFromCurrent);
        if (high - low < 40)
        {
            low = Math.Max(Math.Max(cwLimit + 10, 0), current - 20);
            high = Math.Min(Math.Min(ccwLimit - 10, 4095), current + 20);
        }
        if (high <= low)
            throw new InvalidOperationException($"Invalid ankle sweep range: low={low}, high={high}, cw={cwLimit}, ccw={ccwLimit}, current={current}");

        int mid = low + (high - low) / 2;
        int[] targets = new[] { low, mid, high, mid, low };
        Console.WriteLine($"{label}_TARGETS {string.Join(", ", targets)}");

        for (int i = 0; i < targets.Length; i++)
        {
            int target = targets[i];
            service.MoveToPositions(new Dictionary<string, int> { [motor] = target }, 1800, 10);

            List<int> samples = new();
            for (int s = 0; s < 8; s++)
            {
                Thread.Sleep(200);
                samples.Add(service.ReadPositions(new[] { motor })[motor]);
            }

            Console.WriteLine($"{label}_STEP {i + 1} motor={motor} target={target} metrical={string.Join(" ", samples)}");
        }

        // Safety reset: always return to the original observed position.
        service.MoveToPositions(new Dictionary<string, int> { [motor] = current }, 1800, 10);
        List<int> returnSamples = new();
        for (int s = 0; s < 8; s++)
        {
            Thread.Sleep(200);
            returnSamples.Add(service.ReadPositions(new[] { motor })[motor]);
        }
        Console.WriteLine($"{label}_RETURN motor={motor} target={current} metrical={string.Join(" ", returnSamples)}");

        if (torqueBefore != MotorFunctions.TorqueEnable)
            service.SetTorqueOff(new[] { motor });

        Console.WriteLine($"{label}_COMPLETE motor={motor}");
    }

    static void RunSweepGroup(string groupName)
    {
        Dictionary<string, string[]> groups = new(StringComparer.OrdinalIgnoreCase)
        {
            ["left-arm"] = Limbic.LeftArm,
            ["right-arm"] = Limbic.RightArm,
            ["head"] = Limbic.Head,
            ["abdomen"] = Limbic.Abdomen,
            ["left-leg"] = Limbic.LeftLeg,
            ["right-leg"] = Limbic.RightLeg
        };

        if (!groups.TryGetValue(groupName, out string[] motors))
            throw new InvalidOperationException($"Unknown group '{groupName}'. Valid groups: {string.Join(", ", groups.Keys)}");

        foreach (string motor in motors)
        {
            try
            {
                RunSingleMotorSweep(motor, "GROUP_SWEEP");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GROUP_SWEEP_ERROR motor={motor} error={ex.Message}");
            }
        }
    }

    static void RunImuProbe()
    {
        RobotControlService service = new();
        for (int i = 0; i < 8; i++)
        {
            Console.WriteLine(service.ReadImuTelemetry());
            Thread.Sleep(250);
        }
    }

    static void RunSeatedHandshakeTest(int shakes)
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.ExecuteSeatedHandshakeSafetyTest(shakes: shakes, stepDurationMs: 450, interpolationSteps: 8));
    }

    static void RunCaptureStableSittingPosition()
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.CaptureStableSittingPosition());
        Console.WriteLine($"STABLE_SITTING_FLAG={service.StableSittingPositionCaptured}");
    }

    static void RunSeatedHeadTest()
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.ExecuteSeatedHeadSafetyTest(stepDurationMs: 700, interpolationSteps: 10));
    }

    static void RunSeatedLeftArmTest()
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.ExecuteSeatedLeftArmSafetyTest(stepDurationMs: 750, interpolationSteps: 10));
    }

    static void RunEnforceStableSittingPosition()
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.EnforceStableSittingPosition(
            durationMilliseconds: 1000,
            interpolationSteps: 10,
            positionTolerance: 25,
            maxCorrectionPasses: 7));
    }

    static void RunSafeSeatedRecover()
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.ExecuteSafeSeatedRecover(
            durationMilliseconds: 1400,
            interpolationSteps: 12,
            positionTolerance: 18));
    }

    static void RunBodyCalibration(bool strict)
    {
        RobotControlService service = new();
        Console.WriteLine(service.Initialize());
        Console.WriteLine(service.RunStartupBodyAwarenessCalibration(strict));
    }

    static void RunVoiceTest(string text)
    {
        using RobotNarrationService voice = new();
        IPersonalityRuntime personality = PersonalityRuntimeFactory.Create();
        string spoken = personality.AdaptSpeech(text, text);
        Console.WriteLine($"VOICE status={voice.Status}");
        Console.WriteLine($"PERSONALITY status={personality.Status}");
        Console.WriteLine($"VOICE input={text}");
        Console.WriteLine($"VOICE adapted={spoken}");
        if (!voice.IsAvailable)
            return;

        voice.Announce(spoken);
        Console.WriteLine("VOICE spoke test phrase.");
    }

    static void RunPersonalityTest(string text)
    {
        IPersonalityRuntime personality = PersonalityRuntimeFactory.Create();
        Console.WriteLine($"PERSONALITY name={personality.Name}");
        Console.WriteLine($"PERSONALITY enabled={personality.IsEnabled}");
        Console.WriteLine($"PERSONALITY status={personality.Status}");
        Console.WriteLine($"PERSONALITY input={text}");
        Console.WriteLine($"PERSONALITY output={personality.AdaptSpeech(text, text)}");
    }

    static void RunInteractiveToys()
    {
        using InteractiveToysRuntime runtime = new();
        runtime.RunTextLoop();
    }

    static void RunInteractiveToysOnce(string text)
    {
        using InteractiveToysRuntime runtime = new();
        Console.WriteLine($"INTERACTIVE_TOYS status={runtime.Status}");
        Console.WriteLine($"INTERACTIVE_TOYS input={text}");
        Console.WriteLine($"INTERACTIVE_TOYS output={runtime.RunSingleTurn(text)}");
    }

    static void RunInteractiveToysVoice()
    {
        using InteractiveToysRuntime runtime = new();
        using CancellationTokenSource cts = new();
        ConsoleCancelEventHandler handler = (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        Console.CancelKeyPress += handler;
        try
        {
            runtime.RunVoiceLoop(cts.Token);
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }
    }

    static void RunSpeechRecognitionStatus()
    {
        RobotSpeechRecognitionService speech = new();
        Console.WriteLine($"SPEECH_RECOG status={speech.Status}");
        Console.WriteLine($"SPEECH_RECOG available={speech.IsAvailable}");
        Console.WriteLine($"SPEECH_RECOG rid={speech.RuntimeIdentifier}");
        Console.WriteLine($"SPEECH_RECOG executable={speech.ExecutablePath}");
        Console.WriteLine($"SPEECH_RECOG models={speech.ModelsDirectory}");
    }

    static void RunSpeechRecognitionFile(string audioPath)
    {
        RobotSpeechRecognitionService speech = new();
        Console.WriteLine($"SPEECH_RECOG status={speech.Status}");
        if (!speech.IsAvailable)
            return;

        SpeechRecognitionRunResult result = speech.RecognizeFileAsync(audioPath).GetAwaiter().GetResult();
        Console.WriteLine($"SPEECH_RECOG file={Path.GetFullPath(audioPath)}");
        Console.WriteLine($"SPEECH_RECOG success={result.Success} exit_code={result.ExitCode} confidence={result.Confidence:F4}");
        Console.WriteLine($"SPEECH_RECOG hypothesis={result.Hypothesis}");
        if (!string.IsNullOrWhiteSpace(result.StandardError))
            Console.WriteLine($"SPEECH_RECOG stderr={result.StandardError.Trim()}");
    }

    static void RunReplayTrainedPhrase(string replayPhrase)
    {
        RobotControlService service = new();
        AnimationTrainingService training = new(service);
        Console.WriteLine(service.Initialize());
        int frameCount = training.ReplayLatest(replayPhrase, stepDurationMs: 700);
        Console.WriteLine($"TRAINING_REPLAY phrase={replayPhrase} frames={frameCount} status=ok");
    }

    static void RunImportSimulationTraining(string jsonPath, string replayPhrase)
    {
        SimulationPoseImportService importer = new(ResolveWorkspaceRoot(), AppContext.BaseDirectory);
        SimulationImportResult result = importer.ImportTrainingSequence(jsonPath, replayPhrase);
        Console.WriteLine($"SIM_IMPORT status=ok source={result.SourcePath}");
        Console.WriteLine($"SIM_IMPORT session={result.SessionName} frames={result.FrameCount} joints={result.UniqueJointCount}");
        Console.WriteLine($"SIM_IMPORT training_type={result.TrainingType}");
        if (result.UnknownJoints.Count > 0)
            Console.WriteLine($"SIM_IMPORT unknown_joints={string.Join(", ", result.UnknownJoints)}");
    }

    static void RunExportSimulationJointVectorLog(string jsonPath, string outputPath)
    {
        SimulationPoseImportService importer = new(ResolveWorkspaceRoot(), AppContext.BaseDirectory);
        SimulationImportResult result = importer.ExportJointVectorLog(jsonPath, outputPath);
        Console.WriteLine($"SIM_EXPORT status=ok source={result.SourcePath}");
        Console.WriteLine($"SIM_EXPORT session={result.SessionName} frames={result.FrameCount} joints={result.UniqueJointCount}");
        Console.WriteLine($"SIM_EXPORT output={result.OutputPath}");
        if (result.UnknownJoints.Count > 0)
            Console.WriteLine($"SIM_EXPORT unknown_joints={string.Join(", ", result.UnknownJoints)}");
    }

    static void RunJointVectorTest(string preset, string host, int port)
    {
        if (string.IsNullOrWhiteSpace(preset))
            preset = "head-nod";
        if (string.IsNullOrWhiteSpace(host))
            host = "127.0.0.1";

        JointVectorFrame frame = BuildJointVectorPreset(preset);
        Console.WriteLine($"JOINT_VECTOR_TEST preset={preset} host={host} port={port}");
        Console.WriteLine(
            $"JOINT_VECTOR_TEST seq={frame.SequenceNumber} duration_ms={frame.DurationMilliseconds} " +
            $"steps={frame.InterpolationSteps} joints={string.Join(", ", frame.JointTargets.Select(kv => $"{kv.Key}={kv.Value}"))}");

        using JointVectorTcpClient client = new(host, port);
        client.Send(frame);
        Console.WriteLine("JOINT_VECTOR_TEST status=sent");
    }

    static void RunJointVectorSequence(string host, int port)
    {
        if (string.IsNullOrWhiteSpace(host))
            host = "127.0.0.1";

        List<JointVectorFrame> frames = new()
        {
            BuildJointVectorPreset("head-left"),
            BuildJointVectorPreset("head-center"),
            BuildJointVectorPreset("head-right"),
            BuildJointVectorPreset("head-center"),
            BuildJointVectorPreset("head-nod"),
            BuildJointVectorPreset("head-center")
        };

        using JointVectorTcpClient client = new(host, port);
        Console.WriteLine($"JOINT_VECTOR_SEQUENCE host={host} port={port} count={frames.Count}");
        foreach (JointVectorFrame frame in frames)
        {
            client.Send(frame);
            Console.WriteLine(
                $"JOINT_VECTOR_SEQUENCE sent seq={frame.SequenceNumber} duration_ms={frame.DurationMilliseconds} " +
                $"joints={string.Join(", ", frame.JointTargets.Select(kv => $"{kv.Key}={kv.Value}"))}");
            Thread.Sleep(frame.DurationMilliseconds + 150);
        }

        Console.WriteLine("JOINT_VECTOR_SEQUENCE status=complete");
    }

    static JointVectorFrame BuildJointVectorPreset(string preset)
    {
        string normalized = (preset ?? string.Empty).Trim().ToLowerInvariant();
        return normalized switch
        {
            "head-nod" => new JointVectorFrame(
                new Dictionary<string, int>
                {
                    ["head_y"] = 568
                },
                durationMilliseconds: 900,
                interpolationSteps: 10,
                sequenceNumber: 1),
            "head-left" => new JointVectorFrame(
                new Dictionary<string, int>
                {
                    ["head_z"] = 592
                },
                durationMilliseconds: 850,
                interpolationSteps: 10,
                sequenceNumber: 2),
            "head-right" => new JointVectorFrame(
                new Dictionary<string, int>
                {
                    ["head_z"] = 432
                },
                durationMilliseconds: 850,
                interpolationSteps: 10,
                sequenceNumber: 3),
            "head-center" => new JointVectorFrame(
                new Dictionary<string, int>
                {
                    ["head_z"] = 512,
                    ["head_y"] = 512
                },
                durationMilliseconds: 950,
                interpolationSteps: 10,
                sequenceNumber: 4),
            _ => throw new InvalidOperationException(
                "Unknown joint vector preset. Use: head-nod, head-left, head-right, head-center.")
        };
    }

    static void RunSpeechCommandWindowTest()
    {
        RobotSpeechRecognitionService speech = new();
        Console.WriteLine($"SPEECH_CMD_TEST status={speech.Status}");
        if (!speech.IsAvailable)
            return;

        string wavPath = Path.Combine(Path.GetTempPath(), $"arthur-speech-command-test-{Guid.NewGuid():N}.wav");
        try
        {
            PlayListenWindowTone();
            RecordFiveSecondWindow(wavPath);
            PlayListenWindowTone();

            SpeechRecognitionRunResult result = speech.RecognizeFileAsync(wavPath).GetAwaiter().GetResult();
            string hypothesis = (result.Hypothesis ?? string.Empty).Trim();
            string normalized = hypothesis.ToLowerInvariant();
            string command = ContainsCommandToken(normalized, "start")
                ? "START"
                : ContainsCommandToken(normalized, "stop")
                    ? "STOP"
                    : "NONE";

            Console.WriteLine($"SPEECH_CMD_TEST hypothesis={hypothesis}");
            Console.WriteLine($"SPEECH_CMD_TEST confidence={result.Confidence:F4}");
            Console.WriteLine($"SPEECH_CMD_TEST command={command}");
            Console.WriteLine($"SPEECH_CMD_TEST success={result.Success}");
        }
        finally
        {
            try
            {
                if (File.Exists(wavPath))
                    File.Delete(wavPath);
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }

    static void RecordFiveSecondWindow(string wavPath)
    {
        using Process process = new();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = "arecord",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        process.StartInfo.ArgumentList.Add("-q");
        process.StartInfo.ArgumentList.Add("-d");
        process.StartInfo.ArgumentList.Add("5");
        process.StartInfo.ArgumentList.Add("-f");
        process.StartInfo.ArgumentList.Add("S16_LE");
        process.StartInfo.ArgumentList.Add("-r");
        process.StartInfo.ArgumentList.Add("16000");
        process.StartInfo.ArgumentList.Add("-c");
        process.StartInfo.ArgumentList.Add("1");
        process.StartInfo.ArgumentList.Add(wavPath);
        process.Start();
        process.WaitForExit();
    }

    static bool ContainsCommandToken(string phrase, string token)
    {
        string[] parts = phrase.Split(new[] { ' ', '\t', '\r', '\n', '.', ',', ';', '!', '?', ':' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Any(p => string.Equals(p, token, StringComparison.OrdinalIgnoreCase));
    }

    static string ResolveWorkspaceRoot()
    {
        DirectoryInfo current = new(AppContext.BaseDirectory);
        while (current != null)
        {
            string readme = Path.Combine(current.FullName, "README.md");
            string project = Path.Combine(current.FullName, "joi-gtk", "joi-gtk.csproj");
            if (File.Exists(readme) && File.Exists(project))
                return current.FullName;
            current = current.Parent;
        }

        return AppContext.BaseDirectory;
    }

    static void PlayListenWindowTone()
    {
        AudioCueService.PlayTone(1120, 130, repeats: 1);
    }

    static int ParseTopCount(string[] args, int index, int fallback)
    {
        if (args.Length <= index)
            return fallback;
        if (!int.TryParse(args[index], out int parsed) || parsed <= 0)
            return fallback;
        return parsed;
    }

    static void RunSafetyReport(string pathOverride, int topN)
    {
        string[] candidates = ResolveSafetyReportCandidates(pathOverride);
        string logPath = candidates.FirstOrDefault(File.Exists) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(logPath))
        {
            Console.WriteLine("SAFETY_REPORT status=no-log-file");
            Console.WriteLine("Checked paths:");
            foreach (string candidate in candidates)
                Console.WriteLine($"  - {candidate}");
            return;
        }

        Dictionary<string, int> eventCounts = new(StringComparer.Ordinal);
        Dictionary<string, int> actionCounts = new(StringComparer.Ordinal);
        Dictionary<string, int> phaseCounts = new(StringComparer.Ordinal);
        Dictionary<string, int> motorCounts = new(StringComparer.Ordinal);
        Dictionary<string, int> guardrailCounts = new(StringComparer.Ordinal);
        Queue<string> recentTrips = new();

        int totalLines = 0;
        int malformed = 0;
        int safetyTrips = 0;

        foreach (string rawLine in File.ReadLines(logPath))
        {
            string line = rawLine?.Trim() ?? string.Empty;
            if (line.Length == 0)
                continue;

            totalLines++;
            if (!TryParseSafetyLogLine(line, out string timestamp, out Dictionary<string, string> fields))
            {
                malformed++;
                continue;
            }

            string eventType = GetField(fields, "event");
            if (eventType.Length > 0)
                Increment(eventCounts, eventType);

            if (!string.Equals(eventType, "SAFETY_GATE_TRIP", StringComparison.Ordinal))
                continue;

            safetyTrips++;
            string action = GetField(fields, "action");
            string phase = GetField(fields, "phase");
            string scope = GetField(fields, "scope");
            string detail = GetField(fields, "detail");

            if (action.Length > 0)
                Increment(actionCounts, action);
            if (phase.Length > 0)
                Increment(phaseCounts, phase);

            foreach (string motor in ExtractMotors(scope, detail))
                Increment(motorCounts, motor);
            foreach ((string guardrail, bool active) in ExtractGuardrails(detail))
            {
                if (active)
                    Increment(guardrailCounts, guardrail);
            }

            string summary = $"[{timestamp}] action={action} phase={phase} scope={scope}";
            if (recentTrips.Count == 5)
                recentTrips.Dequeue();
            recentTrips.Enqueue(summary);
        }

        Console.WriteLine($"SAFETY_REPORT file={logPath}");
        Console.WriteLine($"LINES total={totalLines} safety_trips={safetyTrips} malformed={malformed}");
        PrintTop("EVENTS", eventCounts, topN);
        PrintTop("ACTIONS", actionCounts, topN);
        PrintTop("PHASES", phaseCounts, topN);
        PrintTop("MOTORS", motorCounts, topN);
        PrintTop("GUARDRAILS", guardrailCounts, topN);

        Console.WriteLine("RECENT_TRIPS");
        if (recentTrips.Count == 0)
        {
            Console.WriteLine("  none");
        }
        else
        {
            foreach (string summary in recentTrips)
                Console.WriteLine($"  {summary}");
        }
    }

    static string[] ResolveSafetyReportCandidates(string pathOverride)
    {
        if (!string.IsNullOrWhiteSpace(pathOverride))
            return new[] { Path.GetFullPath(pathOverride) };

        string runtimePath = Path.Combine(AppContext.BaseDirectory, "logs", "safety-events.log");
        string workspacePath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "logs", "safety-events.log"));

        return new[] { runtimePath, workspacePath };
    }

    static bool TryParseSafetyLogLine(string line, out string timestamp, out Dictionary<string, string> fields)
    {
        timestamp = string.Empty;
        fields = new Dictionary<string, string>(StringComparer.Ordinal);
        string[] parts = line.Split('\t');
        if (parts.Length < 2)
            return false;

        timestamp = parts[0].Trim();
        for (int i = 1; i < parts.Length; i++)
        {
            string part = parts[i];
            int equalsIndex = part.IndexOf('=');
            if (equalsIndex <= 0 || equalsIndex == part.Length - 1)
                continue;

            string key = part.Substring(0, equalsIndex).Trim();
            string value = part.Substring(equalsIndex + 1).Trim();
            if (key.Length > 0)
                fields[key] = value;
        }

        return fields.Count > 0;
    }

    static string GetField(IReadOnlyDictionary<string, string> fields, string key)
    {
        if (fields.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value))
            return value;
        return string.Empty;
    }

    static IEnumerable<string> ExtractMotors(string scope, string detail)
    {
        HashSet<string> results = new(StringComparer.Ordinal);

        if (!string.IsNullOrWhiteSpace(scope) &&
            !string.Equals(scope, "all", StringComparison.OrdinalIgnoreCase))
        {
            foreach (string motor in scope.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                results.Add(motor);
        }

        if (!string.IsNullOrWhiteSpace(detail))
        {
            foreach ((string _, string value) in ParseDetailSections(detail))
            {
                foreach (string token in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    string normalizedToken = NormalizeToken(token);
                    if (string.Equals(normalizedToken, "none", StringComparison.OrdinalIgnoreCase))
                        continue;
                    int colonIndex = normalizedToken.IndexOf(':');
                    string motor = colonIndex > 0
                        ? NormalizeToken(normalizedToken.Substring(0, colonIndex))
                        : normalizedToken;
                    if (motor.Length > 0 && !string.Equals(motor, "none", StringComparison.OrdinalIgnoreCase))
                        results.Add(motor);
                }
            }
        }

        return results;
    }

    static IEnumerable<(string Guardrail, bool Active)> ExtractGuardrails(string detail)
    {
        Dictionary<string, string> sections = ParseDetailSections(detail);
        return new (string Guardrail, bool Active)[]
        {
            ("Comm", IsActiveSection(sections, "Comm")),
            ("Overload", IsActiveSection(sections, "Overload")),
            ("Thermal", IsActiveSection(sections, "Thermal")),
            ("Voltage", IsActiveSection(sections, "Voltage")),
            ("TorqueOff", IsActiveSection(sections, "TorqueOff"))
        };
    }

    static bool IsActiveSection(IReadOnlyDictionary<string, string> sections, string key)
    {
        if (!sections.TryGetValue(key, out string value) || string.IsNullOrWhiteSpace(value))
            return false;
        return !string.Equals(NormalizeToken(value), "none", StringComparison.OrdinalIgnoreCase);
    }

    static Dictionary<string, string> ParseDetailSections(string detail)
    {
        Dictionary<string, string> sections = new(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(detail))
            return sections;

        foreach (string segment in detail.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int equalsIndex = segment.IndexOf('=');
            if (equalsIndex <= 0 || equalsIndex == segment.Length - 1)
                continue;

            string key = segment.Substring(0, equalsIndex).Trim();
            string value = segment.Substring(equalsIndex + 1).Trim();
            if (key.Length > 0)
                sections[key] = value;
        }

        return sections;
    }

    static string NormalizeToken(string value)
    {
        return value.Trim().TrimEnd('.');
    }

    static void PrintTop(string title, IReadOnlyDictionary<string, int> counts, int topN)
    {
        Console.WriteLine(title);
        if (counts.Count == 0)
        {
            Console.WriteLine("  none");
            return;
        }

        foreach ((string key, int value) in counts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Take(topN))
        {
            Console.WriteLine($"  {key}: {value}");
        }
    }

    static void Increment(IDictionary<string, int> counts, string key)
    {
        if (counts.TryGetValue(key, out int existing))
            counts[key] = existing + 1;
        else
            counts[key] = 1;
    }
}
