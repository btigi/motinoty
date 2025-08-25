# Motinoty

This C# application consumes an RTSP stream from a webcam and performs real-time change detection on the video frames.

## Download

Compiled downloads are not available.

## Compiling

To clone and run this application, you'll need [Git](https://git-scm.com) and [.NET](https://dotnet.microsoft.com/) installed on your computer. From your command line:

```
# Clone this repository
$ git clone https://github.com/btigi/motinoty

# Go into the repository
$ cd src

# Build  the app
$ dotnet build
```

## Usage

```bash
dotnet run rtsp://your-camera-ip:554/stream
```

### Example RTSP URLs
- Generic IP Camera: `rtsp://192.168.1.100:554/stream`
- Username/password: `rtsp://admin:password@192.168.1.100:554/cam/realmonitor?channel=1&subtype=0`

## License

Motinoty is licenced under the MIT License. Full licence details are available in licence.md