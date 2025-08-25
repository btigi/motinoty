using OpenCvSharp;

namespace Motinoty;

public class RTSPProcessor
{
    private readonly string _rtspUrl;
    private readonly ChangeDetector _changeDetector;
    private VideoCapture? _capture;
    private bool _isRunning;
    private Thread? _processingThread;

    public RTSPProcessor(string rtspUrl, ChangeDetector changeDetector)
    {
        _rtspUrl = rtspUrl;
        _changeDetector = changeDetector;
    }

    public async Task StartAsync()
    {
        Console.WriteLine("Starting RTSP stream processing with OpenCV...");
        Console.WriteLine();

        try
        {
            // Initialize video capture
            _capture = new VideoCapture(_rtspUrl);
            
            if (!_capture.IsOpened())
            {
                throw new Exception("Failed to open RTSP stream. Check URL and network connectivity.");
            }

            // Get stream properties
            var fps = _capture.Fps;
            var width = (int)_capture.FrameWidth;
            var height = (int)_capture.FrameHeight;
            
            Console.WriteLine($"Stream opened successfully:");
            Console.WriteLine($"  Resolution: {width}x{height}");
            Console.WriteLine($"  FPS: {fps:F1}");
            Console.WriteLine();

            _isRunning = true;

            // Start processing in a separate thread
            _processingThread = new Thread(ProcessFrames) { IsBackground = true };
            _processingThread.Start();

            // Handle keyboard input in main thread
            await HandleKeyboardInputAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            throw;
        }
        finally
        {
            Stop();
        }
    }

    private void ProcessFrames()
    {
        using var frame = new Mat();
        var frameCount = 0;
        var lastFpsTime = DateTime.Now;
        var fpsFrameCount = 0;

        while (_isRunning && _capture != null)
        {
            try
            {
                // Read frame from stream
                if (!_capture.Read(frame) || frame.Empty())
                {
                    Console.WriteLine("End of stream or read error");
                    break;
                }

                frameCount++;
                fpsFrameCount++;

                // Process frame for change detection
                _changeDetector.ProcessFrame(frame);

                // Calculate and display FPS every 30 frames
                if (fpsFrameCount >= 30)
                {
                    var elapsed = DateTime.Now - lastFpsTime;
                    var currentFps = fpsFrameCount / elapsed.TotalSeconds;
                    Console.WriteLine($"Processing FPS: {currentFps:F1}, Total frames: {frameCount}");
                    
                    fpsFrameCount = 0;
                    lastFpsTime = DateTime.Now;
                }

                // Small delay to prevent excessive CPU usage
                Thread.Sleep(50); // ~20 FPS max
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing frame: {ex.Message}");
                Thread.Sleep(1000);
            }
        }

        Console.WriteLine("Frame processing stopped");
    }

    private async Task HandleKeyboardInputAsync()
    {
        Console.WriteLine("Controls:");
        Console.WriteLine("  S - Toggle sensitivity (starts at Low)");
        Console.WriteLine("  R - Show recordings info");
        Console.WriteLine("  H - Show help");
        Console.WriteLine("  Q - Quit");
        Console.WriteLine();
        
        _changeDetector.ShowCurrentSensitivity();

        await Task.Run(() =>
        {
            ConsoleKeyInfo keyInfo;
            do
            {
                keyInfo = Console.ReadKey(true);
                
                switch (keyInfo.Key)
                {
                    case ConsoleKey.S:
                        _changeDetector.ToggleSensitivity();
                        break;
                    case ConsoleKey.R:
                        ShowRecordingsInfo();
                        break;
                    case ConsoleKey.H:
                        ShowHelp();
                        break;
                    case ConsoleKey.Q:
                        Console.WriteLine("Stopping...");
                        _isRunning = false;
                        break;
                }
            } while (_isRunning && keyInfo.Key != ConsoleKey.Q);
        });
    }

    private void ShowHelp()
    {
        Console.WriteLine();
        Console.WriteLine("=== Help ===");
        Console.WriteLine("Available commands:");
        Console.WriteLine("  S - Toggle change detection sensitivity (High/Medium/Low)");
        Console.WriteLine("  R - Show recordings information and recent clips");
        Console.WriteLine("  H - Show this help");
        Console.WriteLine("  Q - Quit application");
        Console.WriteLine();
        Console.WriteLine("Change Detection & Recording Info:");
        Console.WriteLine("- Uses background subtraction and frame differencing");
        Console.WriteLine("- Adjusts automatically to lighting changes");
        Console.WriteLine("- Motion events are logged with timestamps");
        Console.WriteLine("- Automatically records 5-second clips when motion is detected");
        Console.WriteLine("- Includes 2 seconds of footage before motion for context");
        Console.WriteLine();
    }

    private void ShowRecordingsInfo()
    {
        var recordingsDir = Path.Combine(Environment.CurrentDirectory, "recordings");
        Console.WriteLine();
        Console.WriteLine("=== Recording Information ===");
        Console.WriteLine($"Recordings directory: {recordingsDir}");
        
        try
        {
            if (Directory.Exists(recordingsDir))
            {
                var files = Directory.GetFiles(recordingsDir, "motion_*.mp4")
                                   .OrderByDescending(f => File.GetCreationTime(f))
                                   .Take(5)
                                   .ToList();

                if (files.Count != 0)
                {
                    Console.WriteLine("Recent recordings:");
                    foreach (var file in files)
                    {
                        var info = new FileInfo(file);
                        var size = info.Length / 1024.0 / 1024.0; // MB
                        Console.WriteLine($"  {Path.GetFileName(file)} ({size:F1} MB, {info.CreationTime:yyyy-MM-dd HH:mm:ss})");
                    }
                }
                else
                {
                    Console.WriteLine("No recordings found yet.");
                }
            }
            else
            {
                Console.WriteLine("Recordings directory doesn't exist yet.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error accessing recordings: {ex.Message}");
        }
        Console.WriteLine();
    }

    public void Stop()
    {
        _isRunning = false;
        
        if (_processingThread != null && _processingThread.IsAlive)
        {
            _processingThread.Join(2000); // Wait up to 2 seconds
        }

        _capture?.Release();
        _capture?.Dispose();
        _capture = null;
    }
}