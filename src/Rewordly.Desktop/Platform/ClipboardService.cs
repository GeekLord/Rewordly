using Avalonia.Input;
using Avalonia.Input.Platform;

namespace Rewordly.Desktop.Platform;

/// <summary>Clipboard access through Avalonia (Win32, NSPasteboard, X11 selections) with retries and snapshot/restore.</summary>
internal sealed class ClipboardService
{
    private readonly Func<IClipboard?> _get;

    // Formats worth restoring besides plain text. Platform-internal formats are skipped.
    private static readonly string[] Keep =
    {
        "text/html", "HTML Format", "public.html", "Rich Text Format", "public.rtf", "text/rtf",
        "image/png", "PNG", "public.png", "public.tiff", "Files", "FileNames", "text/uri-list", "public.file-url",
    };

    private readonly Func<uint> _version;

    public ClipboardService(Func<IClipboard?> get, Func<uint>? version = null)
    {
        _get = get;
        _version = version ?? (() => OperatingSystem.IsWindows() ? GetClipboardSequenceNumber() : 0);
    }

    private IClipboard C => _get() ?? throw new InvalidOperationException("Clipboard is not available.");

    // A user can copy another item while the target app is processing a paste.
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    public uint Version => _version();

    private static async Task<T> Retry<T>(Func<Task<T>> f, int attempts = 6)
    {
        for (int i = 0; ; i++)
        {
            try { return await f(); }
            catch (Exception ex) when (i < attempts) { if (i == 0) Log.Info("clipboard retry: " + ex.Message); await Task.Delay(50); }
        }
    }

    public async Task<string> GetTextAsync() => await Retry(() => C.TryGetTextAsync()) ?? "";

    public Task SetTextAsync(string text) => WriteAsync(() => C.SetTextAsync(text));

    public Task ClearAsync() => WriteAsync(() => C.ClearAsync());

    private async Task WriteAsync(Func<Task> write, uint? expectedVersion = null)
    {
        var version = expectedVersion ?? Version;
        bool written = await Retry(async () =>
        {
            if (version != Version) return false;
            await write();
            return true;
        });
        if (!written) throw new InvalidOperationException("The clipboard changed. Try again.");
    }

    // Materialize each value before clearing the clipboard. Avalonia takes ownership
    // of a restored transfer. Dispose it here only if it was never handed over.
    public sealed class Snapshot(ClipboardService owner, DataTransfer data) : IDisposable
    {
        private bool _restored;

        public async Task RestoreAsync(uint expectedVersion)
        {
            if (_restored || expectedVersion != owner.Version) return;
            await owner.WriteAsync(() => data.Items.Count == 0 ? owner.C.ClearAsync() : owner.C.SetDataAsync(data), expectedVersion);
            _restored = true;
        }

        public void Dispose()
        {
            if (!_restored) ((IDisposable)data).Dispose();
        }
    }

    public async Task<Snapshot> SnapshotAsync()
    {
        var version = Version;
        var formats = await Retry(() => C.GetDataFormatsAsync());
        var data = new DataTransfer();
        var item = new DataTransferItem();
        try
        {
            if (formats.Contains(DataFormat.Text))
                item.SetText(await Retry(() => C.TryGetTextAsync()) ?? throw ReadFailure());
            if (formats.Contains(DataFormat.Bitmap))
                item.SetBitmap(await Retry(() => C.TryGetBitmapAsync()) ?? throw ReadFailure());

            foreach (var f in formats.Where(f => f.Kind == DataFormatKind.Platform && Keep.Contains(f.Identifier, StringComparer.OrdinalIgnoreCase)))
            {
                var format = DataFormat.CreateBytesPlatformFormat(f.Identifier);
                var bytes = await Retry(() => C.TryGetValueAsync(format));
                item.Set(format, bytes ?? throw ReadFailure());
            }
            if (item.Formats.Count > 0) data.Add(item);
            if (formats.Contains(DataFormat.File))
            {
                var files = await Retry(() => C.TryGetFilesAsync());
                if (files == null || files.Length == 0) throw ReadFailure();
                foreach (var file in files) data.Add(DataTransferItem.CreateFile(file));
            }
            if (version != Version || (formats.Count > 0 && data.Items.Count == 0)) throw ReadFailure();
            return new Snapshot(this, data);
        }
        catch
        {
            ((IDisposable)data).Dispose();
            throw;
        }

        static Exception ReadFailure() => new InvalidOperationException("Could not save the current clipboard. It was left unchanged.");
    }

    /// <summary>
    /// Linux/X11 only: the current selection from the PRIMARY buffer (no copy, clipboard untouched).
    /// Needs xclip or xsel. Returns null if neither is available.
    /// </summary>
    public static string? ReadPrimarySelection()
    {
        if (!Os.IsLinux) return null;
        Os.ProcResult? r = null;
        if (Os.HasCommand("xclip")) r = Os.Run("xclip", new[] { "-o", "-selection", "primary" }, timeoutMs: 1500);
        else if (Os.HasCommand("xsel")) r = Os.Run("xsel", new[] { "--primary", "--output" }, timeoutMs: 1500);
        return r is { ExitCode: 0 } ? r.StdOut : r == null ? null : "";
    }

    /// <summary>Polls until the clipboard holds non-empty text or the timeout passes.</summary>
    public async Task<string> WaitForTextAsync(int timeoutMs)
    {
        var until = Environment.TickCount64 + timeoutMs;
        while (Environment.TickCount64 < until)
        {
            var t = await GetTextAsync();
            if (!string.IsNullOrWhiteSpace(t)) return t;
            await Task.Delay(40);
        }
        return await GetTextAsync();
    }
}
