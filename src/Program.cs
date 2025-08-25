using Motinoty;

Console.WriteLine("Motinoty");
Console.WriteLine("=============================");

var rtspUrl = "rtsp://your-camera-ip:554/stream";

if (args.Length > 0)
{
    rtspUrl = args[0];
}
else
{
    Console.WriteLine("Please provide an RTSP URL as a command line argument.");
    Console.WriteLine("Example: dotnet run rtsp://192.168.1.2:554/stream");
    Console.WriteLine();
    Console.Write("Enter RTSP URL: ");
    var input = Console.ReadLine();
    if (!string.IsNullOrWhiteSpace(input))
    {
        rtspUrl = input.Trim();
    }
    else
    {
        Console.WriteLine("No URL provided. Exiting...");
        return;
    }
}

Console.WriteLine($"Connecting to RTSP stream: {rtspUrl}");
Console.WriteLine();

// Initialize video recorder for motion clips
var videoRecorder = new VideoRecorder(
    bufferSeconds: 2,      // Capture 2 seconds before motion
    clipLengthSeconds: 5,  // Total clip length: 5 seconds
    fps: 10,               // Recording frame rate
    outputDirectory: null  // Use default "recordings" folder
);

// Setup video recording events
videoRecorder.RecordingStarted += (sender, e) =>
{
    Console.WriteLine($"Started recording: {e.Filename}");
};

videoRecorder.RecordingCompleted += (sender, e) =>
{
    Console.WriteLine($"Recording saved: {e.Filename} ({e.Duration.TotalSeconds:F1}s)");
};

var detector = new ChangeDetector(videoRecorder);

Console.WriteLine("Motion detection starts at LOW sensitivity (15% pixel change threshold)");
Console.WriteLine("Press 'S' during operation to increase sensitivity if needed.");
Console.WriteLine();

var streamProcessor = new RTSPProcessor(rtspUrl, detector);

try
{
    await streamProcessor.StartAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

Console.WriteLine("Press any key to exit...");
Console.ReadKey();