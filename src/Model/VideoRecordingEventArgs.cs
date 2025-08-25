namespace Motinoty.Model;

public class VideoRecordingEventArgs : EventArgs
{
    public string Filename { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration { get; set; }
    public int FrameCount { get; set; }
    public string Reason { get; set; } = string.Empty;
}