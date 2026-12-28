using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.AnnouncementModels;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.Services.Announcements;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ClockNestsApp.MVVM.ViewModels;

public class AnnouncementViewModel : INotifyPropertyChanged
{
    private readonly Page page;
    private readonly AnnouncementService service;
    private EmployeeAnnouncement selected;
    private bool isBusy;

    public event PropertyChangedEventHandler PropertyChanged;

    public AnnouncementViewModel(Page page, AnnouncementService service)
    {
        this.page = page;
        this.service = service;

        RefreshCommand = new Command(async () => await LoadAsync());
        OpenMessageCommand = new Command<EmployeeAnnouncement>(OpenMessage);
        AnnouncementAttachmentClickCommand = new Command<EmployeeAnnouncement>(OpenAttachment);
        ClosePopupCommand = new Command(ClosePopup);
        RemoveCommand = new Command(async () => await RunAsync(RemoveAsync));
        ViewCommand = new Command(async () => await RunAsync(ViewAsync));
        DownloadCommand = new Command(async () => await RunAsync(DownloadAsync));
        EmailCommand = new Command(async () => await RunAsync(EmailAsync));
    }

    public ICommand RefreshCommand { get; }
    public ICommand OpenMessageCommand { get; }
    public ICommand AnnouncementAttachmentClickCommand { get; }
    public ICommand ClosePopupCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ViewCommand { get; }
    public ICommand DownloadCommand { get; }
    public ICommand EmailCommand { get; }

    private IEnumerable<EmployeeAnnouncement> announcements;
    public IEnumerable<EmployeeAnnouncement> Announcements { get => announcements; set => Set(ref announcements, value); }

    private bool isLoading;
    public bool IsLoading { get => isLoading; set => Set(ref isLoading, value); }

    private bool isRefreshing;
    public bool IsRefreshing { get => isRefreshing; set => Set(ref isRefreshing, value); }

    private bool isMessageOpen;
    public bool IsMessageOpen
    {
        get => isMessageOpen;
        set { Set(ref isMessageOpen, value); OnPropertyChanged(nameof(IsPopupOpen)); }
    }

    private bool isAttachmentOpen;
    public bool IsAttachmentOpen
    {
        get => isAttachmentOpen;
        set { Set(ref isAttachmentOpen, value); OnPropertyChanged(nameof(IsPopupOpen)); }
    }

    public bool IsPopupOpen => IsMessageOpen || IsAttachmentOpen;

    private string popupMessage;
    public string PopupMessage { get => popupMessage; set => Set(ref popupMessage, value); }

    private string attachmentFileName;
    public string AttachmentFileName { get => attachmentFileName; set => Set(ref attachmentFileName, value); }

    private bool mustReadFirst;
    public bool MustReadFirst
    {
        get => mustReadFirst;
        set { Set(ref mustReadFirst, value); OnPropertyChanged(nameof(CanRemove)); }
    }

    public bool CanRemove => !MustReadFirst;

    public async Task LoadAsync()
    {
        await RunAsync(async () => await ApplyAsync(await service.GetAnnouncementsAsync()));
        IsRefreshing = false;
    }

    // Loading state, double-tap protection and errors in one place
    private async Task RunAsync(Func<Task> action)
    {
        if (isBusy) return;
        isBusy = IsLoading = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await ToastView.ShowErrorAsync("Something went wrong", "Please try again.");
        }
        finally
        {
            isBusy = IsLoading = false;
        }
    }

    private void OpenMessage(EmployeeAnnouncement item)
    {
        if (item == null) return;
        selected = item;
        PopupMessage = item.Message;
        MustReadFirst = item.IsDocument && !item.IsDocumentRead;
        IsAttachmentOpen = false;
        IsMessageOpen = true;
    }

    private void OpenAttachment(EmployeeAnnouncement item)
    {
        if (item?.Announcement == null) return;
        selected = item;
        AttachmentFileName = item.Announcement.Filename;
        IsMessageOpen = false;
        IsAttachmentOpen = true;
    }

    private void ClosePopup() => IsMessageOpen = IsAttachmentOpen = false;

    private async Task RemoveAsync()
    {
        var data = await service.SetActionedAsync(selected.Id);
        ClosePopup();
        await ApplyAsync(data);
    }

    private async Task MarkReadAsync()
    {
        await ApplyAsync(await service.SetReadAsync(selected.Id));
    }

    private async Task ApplyAsync(MobileAppActionResponse data)
    {
        if (await AccessChangedAsync(data)) return;
        Announcements = data.EmployeeAnnouncements;
    }

    private async Task<bool> AccessChangedAsync(MobileAppActionResponse data)
    {
        if (!data.HasAccessChanged) return false;

        await ToastView.ShowInfoAsync("Update , There must be acces chnaged ");
        // TODO: send the user to your login page here
        return true;
    }

    private bool HasDocument => selected?.Announcement?.Document is { Length: > 0 };

    private async Task ViewAsync()
    {
        if (!HasDocument) return;
        ClosePopup();

        var file = selected.Announcement;
        var type = file.ContentType?.ToLowerInvariant() ?? "";
        var isPdf = type.Contains("pdf");

        if (!isPdf && !type.Contains("png") && !type.Contains("jpg") && !type.Contains("jpeg"))
        {
            await ToastView.ShowWarningAsync("Can't view this file", "Only PDF, JPG and PNG open here. Download or email it instead.");
            return;
        }

        //await page.Navigation.PushAsync(new DocumentViewerPage(file.Document,
        //    isPdf ? DocumentType.Pdf : DocumentType.Image));
        await MarkReadAsync();
    }

    private async Task DownloadAsync()
    {
        if (!HasDocument) return;
        ClosePopup();

        var file = selected.Announcement;
        var path = Path.Combine(FileSystem.CacheDirectory, Path.GetFileName(file.Filename));
        await File.WriteAllBytesAsync(path, file.Document);

        if (await Launcher.Default.OpenAsync(new OpenFileRequest(file.Filename, new ReadOnlyFile(path))))
            await MarkReadAsync();
    }

    private async Task EmailAsync()
    {
        if (!HasDocument) return;
        ClosePopup();

        var result = await service.EmailDocumentAsync(selected.Announcement.Id);
        if (await AccessChangedAsync(result)) return;

        await ToastView.ShowSuccessAsync("Email sent", "OK");
        await MarkReadAsync();
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }

    private void OnPropertyChanged([CallerMemberName] string name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}