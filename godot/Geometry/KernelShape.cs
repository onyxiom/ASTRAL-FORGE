namespace AstralForge.Geometry;

/// <summary>
/// Temporary opaque reference to a solid owned by a geometry-kernel adapter.
/// It is not serializable and must not be stored in a project document.
/// </summary>
public sealed class KernelShape : IDisposable
{
    private readonly Action<nint> _release;
    private bool _disposed;

    internal KernelShape(string kernelId, nint nativeHandle, Action<nint> release)
    {
        if (string.IsNullOrWhiteSpace(kernelId)) throw new ArgumentException("A kernel ID is required.", nameof(kernelId));
        if (nativeHandle == 0) throw new ArgumentException("A native shape handle is required.", nameof(nativeHandle));
        KernelId = kernelId;
        NativeHandle = nativeHandle;
        _release = release ?? throw new ArgumentNullException(nameof(release));
    }

    public string KernelId { get; }
    internal nint NativeHandle { get; }

    public void Dispose()
    {
        if (_disposed) return;
        _release(NativeHandle);
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    internal void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(KernelShape));
    }
}
