using System.Text.Json;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Rewordly.Desktop.Platform;
using Rewordly.Desktop.Views;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Rewordly.Desktop.Tests.DesktopTests))]

namespace Rewordly.Desktop.Tests;

public class DesktopTests
{
    [Fact]
    public void DesktopRuntimeDoesNotDisableComRequiredForWindowsSpeech()
    {
        // The test host has its own runtime settings. Inspect the actual app configuration.
        var path = Path.Combine(AppContext.BaseDirectory, "Rewordly.runtimeconfig.json");
        using var config = JsonDocument.Parse(File.ReadAllText(path));
        var runtime = config.RootElement.GetProperty("runtimeOptions");
        if (runtime.TryGetProperty("configProperties", out var properties) &&
            properties.TryGetProperty("System.Runtime.InteropServices.BuiltInComInterop.IsSupported", out var enabled))
            Assert.True(enabled.GetBoolean(), "Windows speech requires built-in COM interop.");
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    // The headless platform isolates clipboard data from the host desktop.
    [AvaloniaFact]
    public async Task RestoresTextAndFormattingTogether()
    {
        var clipboard = new Window().Clipboard!;
        var service = new ClipboardService(() => clipboard, () => 1);
        var html = DataFormat.CreateBytesPlatformFormat("HTML Format");
        var item = DataTransferItem.CreateText("Hello");
        byte[] markup = "<b>Hello</b>"u8.ToArray();
        item.Set(html, markup);
        var data = new DataTransfer();
        data.Add(item);
        await clipboard.SetDataAsync(data);
        using var snapshot = await service.SnapshotAsync();
        await service.SetTextAsync("temporary");
        await snapshot.RestoreAsync(service.Version);
        Assert.Equal("Hello", await service.GetTextAsync());
        Assert.Equal(markup, await clipboard.TryGetValueAsync(html));
    }

    [AvaloniaFact]
    public async Task RestoresBitmap()
    {
        var clipboard = new Window().Clipboard!;
        var service = new ClipboardService(() => clipboard, () => 1);
        var size = new PixelSize(12, 7);
        var data = new DataTransfer();
        var item = new DataTransferItem();
        item.SetBitmap(new RenderTargetBitmap(size));
        data.Add(item);
        await clipboard.SetDataAsync(data);
        using var snapshot = await service.SnapshotAsync();
        await service.SetTextAsync("temporary");
        await snapshot.RestoreAsync(service.Version);
        Assert.Equal(size, (await clipboard.TryGetBitmapAsync())?.PixelSize);
    }

    [AvaloniaFact]
    public async Task RestoresAnEmptyClipboard()
    {
        var clipboard = new Window().Clipboard!;
        var service = new ClipboardService(() => clipboard, () => 1);
        await clipboard.ClearAsync();
        using var snapshot = await service.SnapshotAsync();
        await service.SetTextAsync("temporary");
        await snapshot.RestoreAsync(service.Version);
        Assert.Empty(await clipboard.GetDataFormatsAsync());
    }

    [AvaloniaTheory]
    [InlineData("new item")]
    [InlineData("temporary")]
    public async Task PreservesNewCopyEvenIfTextMatches(string newText)
    {
        var clipboard = new Window().Clipboard!;
        uint version = 1;
        var service = new ClipboardService(() => clipboard, () => version);
        await service.SetTextAsync("before");
        using var snapshot = await service.SnapshotAsync();
        await service.SetTextAsync("temporary");
        var expected = ++version;
        await clipboard.SetTextAsync(newText);
        version++;
        await snapshot.RestoreAsync(expected);
        Assert.Equal(newText, await service.GetTextAsync());
    }

    [AvaloniaFact]
    public async Task UnsupportedContentFailsBeforeWriting()
    {
        var clipboard = new Window().Clipboard!;
        var service = new ClipboardService(() => clipboard, () => 1);
        var format = DataFormat.CreateBytesPlatformFormat("private-format");
        var item = new DataTransferItem();
        item.Set(format, new byte[] { 1, 2 });
        var data = new DataTransfer();
        data.Add(item);
        await clipboard.SetDataAsync(data);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SnapshotAsync());
        Assert.Equal(new byte[] { 1, 2 }, await clipboard.TryGetValueAsync(format));
    }

    [AvaloniaFact]
    public void ProgressStaysWithItsOwnerAndCancelsOnce()
    {
        var owner = new Window { Topmost = true };
        owner.Show();
        int cancellations = 0;
        var busy = new BusyWindow("Chat", "local", () => cancellations++);
        busy.ShowFor(owner);
        try
        {
            Assert.Same(owner, busy.Owner);
            busy.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
            Assert.Equal(1, cancellations);
            busy.Close();
            Assert.Equal(1, cancellations);
        }
        finally { owner.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(Key.Escape, 1)]
    [InlineData(Key.Enter, 0)]
    public void ProgressPreventsOwnerShortcutsUntilFinished(Key key, int expected)
    {
        var owner = new Window();
        owner.Show();
        int cancellations = 0;
        var busy = new BusyWindow("Chat", "local", () => cancellations++);
        busy.ShowFor(owner);
        try
        {
            var e = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key };
            Assert.True(BusyWindow.HandleOwnerKey(owner, e));
            Assert.Equal(expected, cancellations);
            busy.Finish();
            Assert.True(owner.IsVisible);
            Assert.False(BusyWindow.HandleOwnerKey(owner, e));
        }
        finally { owner.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyUserDismissalCancelsPendingWork(bool completed)
    {
        int cancellations = 0;
        var busy = new BusyWindow("Improve", "local", () => cancellations++);
        busy.ShowFor(null);
        if (completed) busy.Finish();
        else busy.Close();
        busy.Finish();
        Assert.False(busy.IsVisible);
        Assert.Equal(completed ? 0 : 1, cancellations);
    }

    [AvaloniaFact]
    public void IconButtonExposesCurrentLabel()
    {
        var button = Ui.Btn("Copy", () => { }, icon: "Copy");
        var peer = ControlAutomationPeer.CreatePeerForElement(button);
        Assert.Equal("Copy", peer!.GetName());
        Ui.SetLabel(button, "Copy reply");
        Assert.Equal("Copy reply", peer.GetName());
    }
}
