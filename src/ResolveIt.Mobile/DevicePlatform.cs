using ResolveIt.UI;

namespace ResolveIt.Mobile;

public sealed class DevicePlatform : IPlatform
{
    public string TempFolder => Path.Combine(FileSystem.CacheDirectory, "export");

    public void ClearTemp()
    {
        if (Directory.Exists(TempFolder)) Directory.Delete(TempFolder, true);
    }

    // iPad needs an anchor rectangle for the share sheet.
    static Rect Anchor => new(DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density / 2, 80, 1, 1);

    public Task ShareTextAsync(string title, string text) =>
        Share.Default.RequestAsync(new ShareTextRequest { Title = title, Subject = title, Text = text, PresentationSourceBounds = Anchor });

    public Task ShareFileAsync(string title, string path)
    {
        // Evidence is stored under a random name: share a copy carrying the original one.
        if (!path.StartsWith(TempFolder, StringComparison.Ordinal))
        {
            Directory.CreateDirectory(TempFolder);
            var copy = Path.Combine(TempFolder, Path.GetFileName(title));
            File.Copy(path, copy, true);
            path = copy;
        }
        return Share.Default.RequestAsync(new ShareFileRequest { Title = title, File = new ShareFile(path), PresentationSourceBounds = Anchor });
    }

    public Task OpenLinkAsync(string url) => Browser.Default.OpenAsync(url, BrowserLaunchMode.SystemPreferred);
}
