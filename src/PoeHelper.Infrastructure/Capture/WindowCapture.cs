using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using WinRT;

namespace PoeHelper.Infrastructure.Capture;

// Qpc is the frame time in Stopwatch ticks.
public sealed class CapturedFrame(SoftwareBitmap bitmap, long qpc, int width, int height) : IDisposable
{
    public long Qpc { get; } = qpc;
    public int Width { get; } = width;
    public int Height { get; } = height;
    public SoftwareBitmap Bitmap => bitmap;

    public async Task SavePngAsync(string path)
    {
        await using var file = File.Create(path);
        using var stream = file.AsRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
    }

    public void Dispose() => bitmap.Dispose();
}

// Windows.Graphics.Capture session kept alive so a snapshot does not wait for it to start;
// frames are copied only on request, the rest are released at once.
public sealed class WindowCapture : IDisposable
{
    private static readonly Guid IID_IDXGIDevice = new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
    private static readonly Guid IID_IGraphicsCaptureItemInterop = new("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356");
    private static readonly Guid IID_IGraphicsCaptureItem = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");
    private const DirectXPixelFormat PixelFormat = DirectXPixelFormat.B8G8R8A8UIntNormalized;
    private const int BufferCount = 2;

    private readonly IDirect3DDevice _device = CreateDevice();
    private readonly object _lock = new();
    private Direct3D11CaptureFramePool? _pool;
    private GraphicsCaptureSession? _session;
    private SizeInt32 _size;
    private TaskCompletionSource<Direct3D11CaptureFrame>? _pending;

    public IntPtr Target { get; private set; }
    public bool IsActive { get { lock (_lock) return _session != null; } }

    public static bool IsSupported() => GraphicsCaptureSession.IsSupported();

    public void Start(IntPtr hwnd)
    {
        lock (_lock)
        {
            if (hwnd == Target && _session != null)
                return;
            StopLocked();

            var item = CreateItemForWindow(hwnd);
            item.Closed += (_, _) => Stop();
            _size = item.Size;
            _pool = Direct3D11CaptureFramePool.CreateFreeThreaded(_device, PixelFormat, BufferCount, _size);
            _pool.FrameArrived += OnFrameArrived;
            _session = _pool.CreateCaptureSession(item);
            _session.IsCursorCaptureEnabled = false;
            try
            {
                _session.IsBorderRequired = false;
            }
            catch
            {
                // Hiding the yellow border is Windows 11 only; capture works without it.
            }
            Target = hwnd;
            _session.StartCapture();
        }
    }

    public void Stop()
    {
        lock (_lock)
            StopLocked();
    }

    // Null when no frame arrives within the timeout.
    public async Task<CapturedFrame?> GrabAsync(TimeSpan timeout)
    {
        var frame = await NextFrameAsync(timeout);
        if (frame is null)
            return null;

        using (frame)
        {
            var qpc = (long)(frame.SystemRelativeTime.Ticks * (Stopwatch.Frequency / (double)TimeSpan.TicksPerSecond));
            var size = frame.ContentSize;
            var bitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface, BitmapAlphaMode.Ignore);
            return new CapturedFrame(bitmap, qpc, size.Width, size.Height);
        }
    }

    private async Task<Direct3D11CaptureFrame?> NextFrameAsync(TimeSpan timeout)
    {
        TaskCompletionSource<Direct3D11CaptureFrame> tcs;
        lock (_lock)
        {
            if (_session is null)
                return null;
            tcs = _pending ??= new TaskCompletionSource<Direct3D11CaptureFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        var completed = await Task.WhenAny(tcs.Task, Task.Delay(timeout));
        if (completed != tcs.Task)
        {
            lock (_lock)
            {
                if (_pending == tcs)
                    _pending = null;
            }
            tcs.TrySetCanceled();
        }

        return tcs.Task.IsCompletedSuccessfully ? tcs.Task.Result : null;
    }

    private void OnFrameArrived(Direct3D11CaptureFramePool sender, object args)
    {
        var frame = sender.TryGetNextFrame();
        if (frame is null)
            return;

        TaskCompletionSource<Direct3D11CaptureFrame>? pending;
        lock (_lock)
        {
            if (sender != _pool)
            {
                frame.Dispose();
                return;
            }

            var size = frame.ContentSize;
            if (size.Width != _size.Width || size.Height != _size.Height)
            {
                // The game window was resized: recreate the buffers, the request waits for the next frame.
                _size = size;
                frame.Dispose();
                sender.Recreate(_device, PixelFormat, BufferCount, _size);
                return;
            }

            pending = _pending;
            _pending = null;
        }

        if (pending is null || !pending.TrySetResult(frame))
            frame.Dispose();
    }

    private void StopLocked()
    {
        _pending?.TrySetCanceled();
        _pending = null;
        _session?.Dispose();
        _session = null;
        if (_pool != null)
        {
            _pool.FrameArrived -= OnFrameArrived;
            _pool.Dispose();
            _pool = null;
        }
        Target = IntPtr.Zero;
    }

    public void Dispose()
    {
        Stop();
        _device.Dispose();
    }

    private static IDirect3DDevice CreateDevice()
    {
        const int D3D_DRIVER_TYPE_HARDWARE = 1;
        const uint D3D11_CREATE_DEVICE_BGRA_SUPPORT = 0x20;
        const uint D3D11_SDK_VERSION = 7;

        Marshal.ThrowExceptionForHR(Native.D3D11CreateDevice(
            IntPtr.Zero, D3D_DRIVER_TYPE_HARDWARE, IntPtr.Zero, D3D11_CREATE_DEVICE_BGRA_SUPPORT,
            IntPtr.Zero, 0, D3D11_SDK_VERSION, out var d3dDevice, out _, out var context));
        try
        {
            var iid = IID_IDXGIDevice;
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d3dDevice, ref iid, out var dxgiDevice));
            try
            {
                Marshal.ThrowExceptionForHR(Native.CreateDirect3D11DeviceFromDXGIDevice(dxgiDevice, out var inspectable));
                try
                {
                    return MarshalInterface<IDirect3DDevice>.FromAbi(inspectable);
                }
                finally
                {
                    Marshal.Release(inspectable);
                }
            }
            finally
            {
                Marshal.Release(dxgiDevice);
            }
        }
        finally
        {
            Marshal.Release(context);
            Marshal.Release(d3dDevice);
        }
    }

    private static unsafe GraphicsCaptureItem CreateItemForWindow(IntPtr hwnd)
    {
        const string className = "Windows.Graphics.Capture.GraphicsCaptureItem";
        Marshal.ThrowExceptionForHR(Native.WindowsCreateString(className, className.Length, out var hstring));
        IntPtr interop;
        try
        {
            var iid = IID_IGraphicsCaptureItemInterop;
            Marshal.ThrowExceptionForHR(Native.RoGetActivationFactory(hstring, ref iid, out interop));
        }
        finally
        {
            _ = Native.WindowsDeleteString(hstring);
        }

        try
        {
            // IGraphicsCaptureItemInterop::CreateForWindow is the first method after IUnknown (slot 3).
            var vtable = *(void***)interop.ToPointer();
            var createForWindow = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int>)vtable[3];
            var itemIid = IID_IGraphicsCaptureItem;
            IntPtr itemPtr;
            Marshal.ThrowExceptionForHR(createForWindow(interop, hwnd, &itemIid, &itemPtr));
            try
            {
                return GraphicsCaptureItem.FromAbi(itemPtr);
            }
            finally
            {
                Marshal.Release(itemPtr);
            }
        }
        finally
        {
            Marshal.Release(interop);
        }
    }
}
