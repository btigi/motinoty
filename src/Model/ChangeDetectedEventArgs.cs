using OpenCvSharp;

namespace Motinoty.Model;

public class ChangeDetectedEventArgs : EventArgs
{
    public int FrameNumber { get; set; }
    public DateTime Timestamp { get; set; }
    public Mat? Frame { get; set; }
}