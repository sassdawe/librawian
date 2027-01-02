using System.Windows;
using System.Windows.Threading;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using ZXing;
using ZXing.Common;

namespace Librawian;

public partial class MainWindow : System.Windows.Window
{
    private readonly ScanSession _session = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly BarcodeReaderGeneric _reader = new()
    {
        AutoRotate = true,
        Options = new DecodingOptions
        {
            PossibleFormats = [BarcodeFormat.EAN_13],
            TryHarder = true,
        },
    };
    private VideoCapture? _camera;
    private ExcelTarget? _target;

    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Tick();
    }

    private bool ExcelMode => ModePicker.SelectedIndex == 0;

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        _target = null;
        Destination.Text = "Not connected. Select an empty ISBN cell in Excel and connect.";
        try
        {
            _target = ExcelInterop.Connect();
            Destination.Text = _target.Description;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot connect to Excel", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Repeat_Click(object sender, RoutedEventArgs e)
    {
        _session.LastIsbn = null;
        Status.Text = "Repeat enabled. The next visible ISBN will be sent again.";
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_camera is not null)
            return;
        if (ExcelMode && _target is null)
        {
            MessageBox.Show(this, "Select an empty ISBN cell in Excel and connect first.", "Choose a destination",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        VideoCapture? camera = null;
        try
        {
            if (!int.TryParse(CameraIndex.Text, out var index) || index < 0)
                throw new ArgumentException("Camera index must be zero or greater.");
            camera = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
            if (!camera.IsOpened())
                throw new InvalidOperationException(
                    "Cannot open the webcam. Check camera permissions or try another index.");
        }
        catch (Exception ex)
        {
            camera?.Dispose();
            MessageBox.Show(this, ex.Message, "Cannot start camera", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        _camera = camera;
        SetControlsEnabled(false);
        Status.Text = "Scanning. Show one book barcode at a time; Stop before changing Excel rows.";
        _timer.Start();
    }

    private void Stop_Click(object sender, RoutedEventArgs e) => Stop();

    private void Send(string number)
    {
        if (ExcelMode)
        {
            _target!.Write(number);
            Destination.Text = _target.Description;
        }
        else
        {
            Clipboard.SetText(number);
        }
    }

    private void Tick()
    {
        if (_camera is null)
            return;
        try
        {
            using var frame = new Mat();
            if (!_camera.Read(frame) || frame.Empty())
                throw new InvalidOperationException(
                    "The webcam stopped providing frames. Reconnect it and press Start.");

            using var gray = new Mat();
            Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
            gray.GetArray(out byte[] pixels);
            var source = new RGBLuminanceSource(pixels, gray.Width, gray.Height,
                RGBLuminanceSource.BitmapFormat.Gray8);
            var results = _reader.DecodeMultiple(source) ?? [];
            var number = _session.Accept(results.Select(r => r.Text), Send);
            if (number is not null)
            {
                Latest.Text = number;
                var action = ExcelMode ? "Written to Excel" : "Copied to clipboard";
                Status.Text = $"{action}: {number}. Show the next book (or enable repeat for another copy).";
                System.Media.SystemSounds.Beep.Play();
            }
            Preview.Source = frame.ToBitmapSource();
        }
        catch (Exception ex)
        {
            Stop();
            Status.Text = $"Stopped: {ex.Message}";
            MessageBox.Show(this, ex.Message, "Scanning stopped", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Stop()
    {
        _timer.Stop();
        _camera?.Dispose();
        _camera = null;
        SetControlsEnabled(true);
        Status.Text = "Stopped. Select and reconnect to a different cell if needed.";
    }

    private void SetControlsEnabled(bool enabled)
    {
        ModePicker.IsEnabled = ConnectButton.IsEnabled = CameraIndex.IsEnabled = StartButton.IsEnabled = enabled;
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e) => Stop();
}
