using Motinoty.Model;
using OpenCvSharp;

namespace Motinoty;

public class ChangeDetector
{
    private Mat? _previousFrame;
    private readonly BackgroundSubtractorMOG2 _backgroundSubtractor;
    private readonly object _lock = new();
    private readonly VideoRecorder? _videoRecorder;
    private double _threshold = 150.0;
    private int _frameCount = 0;
    private DateTime _lastChangeTime = DateTime.MinValue;

    public event EventHandler<ChangeDetectedEventArgs>? ChangeDetected;

    public ChangeDetector(VideoRecorder? videoRecorder = null)
    {
        _backgroundSubtractor = BackgroundSubtractorMOG2.Create(detectShadows: true);
        _videoRecorder = videoRecorder;

        if (_videoRecorder != null)
        {
            Console.WriteLine("📹 Video recording enabled for motion detection");
        }
    }

    public bool ProcessFrame(Mat currentFrame)
    {
        lock (_lock)
        {
            _frameCount++;
            bool changeDetected = false;

            try
            {
                // Always add frame to video recorder first (for buffering)
                _videoRecorder?.AddFrame(currentFrame);

                // Convert to grayscale for processing
                using var grayFrame = new Mat();
                Cv2.CvtColor(currentFrame, grayFrame, ColorConversionCodes.BGR2GRAY);
                
                // Apply Gaussian blur to reduce noise
                using var blurred = new Mat();
                Cv2.GaussianBlur(grayFrame, blurred, new OpenCvSharp.Size(21, 21), 0);

                // Method 1: Background Subtraction (MOG2)
                changeDetected |= DetectChangeUsingBackgroundSubtraction(currentFrame);

                // Method 2: Frame Differencing (for comparison)
                if (_previousFrame != null)
                {
                    changeDetected |= DetectChangeUsingFrameDifferencing(blurred);
                }

                // Update previous frame
                _previousFrame?.Dispose();
                _previousFrame = blurred.Clone();

                if (changeDetected)
                {
                    _lastChangeTime = DateTime.Now;

                    // Start video recording if not already recording
                    if (_videoRecorder != null && !_videoRecorder.IsRecording)
                    {
                        _videoRecorder.StartRecording($"Motion detected in frame {_frameCount}");
                    }

                    OnChangeDetected(new ChangeDetectedEventArgs
                    {
                        FrameNumber = _frameCount,
                        Timestamp = DateTime.Now,
                        Frame = currentFrame.Clone()
                    });
                }

                // Log status every 100 frames
                if (_frameCount % 100 == 0)
                {
                    var timeSinceLastChange = DateTime.Now - _lastChangeTime;
                    var recordingStatus = _videoRecorder?.IsRecording == true ? " [RECORDING]" : "";
                    Console.WriteLine($"Frame {_frameCount}, Last change: {timeSinceLastChange.TotalSeconds:F1}s ago, Threshold: {_threshold}{recordingStatus}");
                }

                return changeDetected;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing frame: {ex.Message}");
                return false;
            }
        }
    }

    private bool DetectChangeUsingBackgroundSubtraction(Mat frame)
    {
        using var foregroundMask = new Mat();
        _backgroundSubtractor.Apply(frame, foregroundMask);

        // Remove noise with morphological operations
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(5, 5));
        using var cleaned = new Mat();
        Cv2.MorphologyEx(foregroundMask, cleaned, MorphTypes.Close, kernel);
        Cv2.MorphologyEx(cleaned, cleaned, MorphTypes.Open, kernel);

        // Count non-zero pixels (detected motion)
        var nonZeroPixels = Cv2.CountNonZero(cleaned);
        var totalPixels = frame.Width * frame.Height;
        var changePercentage = (double)nonZeroPixels / totalPixels * 100;

        return changePercentage > (_threshold / 10); // Background subtraction threshold
    }

    private bool DetectChangeUsingFrameDifferencing(Mat currentFrame)
    {
        if (_previousFrame == null) 
            return false;

        using var diff = new Mat();
        using var thresh = new Mat();

        // Calculate absolute difference
        Cv2.Absdiff(_previousFrame, currentFrame, diff);
        
        // Apply threshold
        Cv2.Threshold(diff, thresh, _threshold, 255, ThresholdTypes.Binary);

        // Count changed pixels
        var changedPixels = Cv2.CountNonZero(thresh);
        var totalPixels = currentFrame.Width * currentFrame.Height;
        var changePercentage = (double)changedPixels / totalPixels * 100;

        return changePercentage > GetFrameDiffThreshold(); // Adjustable frame difference threshold
    }

    public void ToggleSensitivity()
    {
        _threshold = _threshold switch
        {
            150.0 => 80.0,   // Medium sensitivity
            80.0 => 40.0,    // High sensitivity
            40.0 => 20.0,    // Very High sensitivity
            _ => 150.0       // Low sensitivity (default)
        };

        string sensitivity = _threshold switch
        {
            20.0 => "Very High",
            40.0 => "High", 
            80.0 => "Medium",
            150.0 => "Low",
            _ => "Custom"
        };

        Console.WriteLine($"Change detection sensitivity: {sensitivity} (threshold: {_threshold})");
        Console.WriteLine($"  Background subtraction trigger: {_threshold / 10:F1}% of pixels");
        Console.WriteLine($"  Frame difference trigger: {GetFrameDiffThreshold():F1}% of pixels");
    }

    public void ShowCurrentSensitivity()
    {
        string sensitivity = _threshold switch
        {
            20.0 => "Very High",
            40.0 => "High",
            80.0 => "Medium", 
            150.0 => "Low",
            _ => "Custom"
        };

        Console.WriteLine($"Current sensitivity: {sensitivity} (threshold: {_threshold})");
        Console.WriteLine($"  Background subtraction: {_threshold / 10:F1}% of pixels must change");
        Console.WriteLine($"  Frame differencing: {GetFrameDiffThreshold():F1}% of pixels must change");
        Console.WriteLine($"  Press 'S' to cycle: Low → Medium → High → Very High → Low");
    }

    private double GetFrameDiffThreshold()
    {
        // Scale frame difference threshold with main threshold
        return _threshold switch
        {
            20.0 => 0.8,   // Very High: 0.8% pixels
            40.0 => 1.5,   // High: 1.5% pixels  
            80.0 => 3.0,   // Medium: 3.0% pixels
            150.0 => 6.0,  // Low: 6.0% pixels
            _ => 3.0       // Default
        };
    }

    protected virtual void OnChangeDetected(ChangeDetectedEventArgs e)
    {
        ChangeDetected?.Invoke(this, e);
        Console.WriteLine($"[{e.Timestamp:HH:mm:ss}] Motion detected in frame {e.FrameNumber}");
    }

    public void Dispose()
    {
        _previousFrame?.Dispose();
        _backgroundSubtractor?.Dispose();
        _videoRecorder?.Dispose();
    }
}