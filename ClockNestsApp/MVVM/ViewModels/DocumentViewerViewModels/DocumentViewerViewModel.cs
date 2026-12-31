using System.ComponentModel;

namespace ClockNestsApp.MVVM.ViewModels.DocumentViewerViewModels;

public class DocumentViewerViewModel(byte[] bytes) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsPdf { get; } = bytes.AsSpan().StartsWith("%PDF"u8);
    private bool IsImage => bytes.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 })   // png
                         || bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8 });              // jpg

    private int _index, _count = 1;
    public bool IsBusy { get; private set; }
    public ImageSource? PageImage { get; private set; }
    public string? PdfUrl { get; private set; }          // iOS only

    // iOS shows the whole PDF in a WebView, other files are shown as an image
    public bool ShowWeb => PdfUrl != null;
    public bool ShowImage => !ShowWeb;
    public bool ShowPaging => ShowImage && _count > 1;
    public bool CanPrevious => !IsBusy && _index > 0;
    public bool CanNext => !IsBusy && _index < _count - 1;
    public string PageText => $"{_index + 1} / {_count}";
    public int PageCount => _count;
    public int PageIndex => _index;

    private string TempPath => Path.Combine(FileSystem.CacheDirectory, "document_view.pdf");

    public async Task LoadAsync()
    {
        if (IsImage)
        {
            PageImage = ImageSource.FromStream(() => new MemoryStream(bytes));
            Refresh();
        }
        else if (!IsPdf) throw new InvalidOperationException("This file type can't be shown.");
        else if (DeviceInfo.Platform == DevicePlatform.Android) await ShowPageAsync(_index);
        else
        {
            await File.WriteAllBytesAsync(TempPath, bytes);
            PdfUrl = new Uri(TempPath).AbsoluteUri;
            Refresh();
        }
    }

    public async Task ShowPageAsync(int index)
    {
        if (IsBusy) return;
        IsBusy = true;
        Refresh();
        try
        {
            if (!File.Exists(TempPath)) await File.WriteAllBytesAsync(TempPath, bytes);
            var png = await Task.Run(() => RenderPage(index));
            PageImage = ImageSource.FromStream(() => new MemoryStream(png));
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    private byte[] RenderPage(int index)
    {
#if ANDROID
        using var file = Android.OS.ParcelFileDescriptor.Open(
            new Java.IO.File(TempPath), Android.OS.ParcelFileMode.ReadOnly)!;
        using var renderer = new Android.Graphics.Pdf.PdfRenderer(file);
        _count = renderer.PageCount;
        _index = Math.Clamp(index, 0, _count - 1);

        using var page = renderer.OpenPage(_index)!;
        const int width = 1600;
        using var bitmap = Android.Graphics.Bitmap.CreateBitmap(
            width, width * page.Height / page.Width, Android.Graphics.Bitmap.Config.Argb8888!)!;
        bitmap.EraseColor(Android.Graphics.Color.White);
        page.Render(bitmap, null, null, Android.Graphics.Pdf.PdfRenderMode.ForDisplay);

        using var output = new MemoryStream();
        bitmap.Compress(Android.Graphics.Bitmap.CompressFormat.Png!, 100, output);
        page.Close();
        renderer.Close();
        return output.ToArray();
#else
        throw new PlatformNotSupportedException();
#endif
    }

    // Documents can be private, so don't leave a copy behind
    public void DeleteTempFile()
    {
        if (File.Exists(TempPath)) File.Delete(TempPath);
    }

    private void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}