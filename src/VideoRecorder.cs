using Motinoty.Model;
using OpenCvSharp;
using System.Collections.Concurrent;

namespace Motinoty;

public class VideoRecorder : IDisposable
{
    private readonly ConcurrentQueue<(Mat Frame, DateTime Timestamp)> _frameBuffer;
    private readonly int _bufferSeconds;
    private readonly int _clipLengthSeconds;
    private readonly double _fps;
    private readonly string _outputDirectory;
    private bool _isRecording;
    private VideoWriter? _currentWriter;
    private DateTime _recordingStartTime;
    private int _framesRecorded;
    private int _targetFrames;

    public event EventHandler<VideoRecordingEventArgs>? RecordingStarted;
    public event EventHandler<VideoRecordingEventArgs>? RecordingCompleted;

    public VideoRecorder(int bufferSeconds = 2, int clipLengthSeconds = 5, double fps = 10, string? outputDirectory = null)
    {
        _bufferSeconds = bufferSeconds;
        _clipLengthSeconds = clipLengthSeconds;
        _fps = fps;
        _outputDirectory = outputDirectory ?? Path.Combine(Environment.CurrentDirectory, "recordings");
        _frameBuffer = new ConcurrentQueue<(Mat, DateTime)>();
        
        Directory.CreateDirectory(_outputDirectory);
        
        Console.WriteLine($"Video recorder initialized:");
        Console.WriteLine($"  Buffer: {bufferSeconds}s before motion");
        Console.WriteLine($"  Clip length: {clipLengthSeconds}s");
        Console.WriteLine($"  Output directory: {_outputDirectory}");
    }

    public void AddFrame(Mat frame)
    {
        if (frame == null || frame.Empty())
            return;

        // Add frame to buffer
        var timestamp = DateTime.Now;
        _frameBuffer.Enqueue((frame.Clone(), timestamp));

        // Keep only the frames we need for the buffer
        var maxBufferFrames = (int)(_bufferSeconds * _fps);
        while (_frameBuffer.Count > maxBufferFrames)
        {
            if (_frameBuffer.TryDequeue(out var oldFrame))
            {
                oldFrame.Frame.Dispose();
            }
        }

        // If currently recording, add frame to video
        if (_isRecording && _currentWriter != null)
        {
            _currentWriter.Write(frame);
            _framesRecorded++;

            // Check if we've recorded enough frames
            if (_framesRecorded >= _targetFrames)
            {
                StopRecording();
            }
        }
    }

    public void StartRecording(string reason = "Motion detected")
    {
        if (_isRecording)
        {
            Console.WriteLine("Already recording, ignoring new trigger");
            return;
        }

        _recordingStartTime = DateTime.Now;
        var filename = $"motion_{_recordingStartTime:yyyyMMdd_HHmmss}.mp4";
        var filepath = Path.Combine(_outputDirectory, filename);

        Console.WriteLine($"Starting recording: {filename} ({reason})");

        // Get the first frame to determine video properties
        if (!_frameBuffer.TryPeek(out var firstFrame))
        {
            Console.WriteLine("No frames available for recording");
            return;
        }

        var frameSize = new Size(firstFrame.Frame.Width, firstFrame.Frame.Height);
        _targetFrames = (int)(_clipLengthSeconds * _fps);

        try
        {
            // Initialize video writer with MP4 codec
            _currentWriter = new VideoWriter(filepath, FourCC.MP4V, _fps, frameSize);
            
            if (!_currentWriter.IsOpened())
            {
                Console.WriteLine("Failed to open video writer");
                _currentWriter?.Dispose();
                _currentWriter = null;
                return;
            }

            _isRecording = true;
            _framesRecorded = 0;

            // Write buffered frames first (pre-motion frames)
            var bufferedFrames = _frameBuffer.ToArray();
            foreach (var (frame, timestamp) in bufferedFrames)
            {
                _currentWriter.Write(frame);
                _framesRecorded++;
            }

            OnRecordingStarted(new VideoRecordingEventArgs
            {
                Filename = filename,
                FilePath = filepath,
                StartTime = _recordingStartTime,
                Reason = reason
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error starting recording: {ex.Message}");
            _currentWriter?.Dispose();
            _currentWriter = null;
            _isRecording = false;
        }
    }

    private void StopRecording()
    {
        if (!_isRecording || _currentWriter == null)
            return;

        try
        {
            _currentWriter.Release();
            _currentWriter.Dispose();
            _currentWriter = null;
            _isRecording = false;

            var endTime = DateTime.Now;
            var duration = endTime - _recordingStartTime;

            Console.WriteLine($"Recording completed: {duration.TotalSeconds:F1}s, {_framesRecorded} frames");

            OnRecordingCompleted(new VideoRecordingEventArgs
            {
                StartTime = _recordingStartTime,
                EndTime = endTime,
                Duration = duration,
                FrameCount = _framesRecorded
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error stopping recording: {ex.Message}");
        }
    }

    public void ForceStopRecording()
    {
        if (_isRecording)
        {
            Console.WriteLine("Force stopping current recording...");
            StopRecording();
        }
    }

    public bool IsRecording => _isRecording;

    public string GetRecordingsDirectory() => _outputDirectory;

    public List<string> GetRecordingFiles()
    {
        try
        {
            return Directory.GetFiles(_outputDirectory, "motion_*.mp4")
                           .OrderByDescending(f => File.GetCreationTime(f))
                           .ToList();
        }
        catch
        {
            return [];
        }
    }

    protected virtual void OnRecordingStarted(VideoRecordingEventArgs e)
    {
        RecordingStarted?.Invoke(this, e);
    }

    protected virtual void OnRecordingCompleted(VideoRecordingEventArgs e)
    {
        RecordingCompleted?.Invoke(this, e);
    }

    public void Dispose()
    {
        ForceStopRecording();

        // Clean up frame buffer
        while (_frameBuffer.TryDequeue(out var frame))
        {
            frame.Frame.Dispose();
        }

        _currentWriter?.Dispose();
    }
}