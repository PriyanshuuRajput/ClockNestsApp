using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.Models.Documents;
using ClockNestsApp.MVVM.ViewModels.WorkflowViewModels;
using ClockNestsApp.MVVM.Views.Home.DocumentView;

namespace ClockNestsApp.MVVM.Views.Home.WorkFlow;

public partial class WorkFlowPage : ContentPage
{
    private readonly WorkflowViewModel _vm;

    public WorkFlowPage(WorkflowViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _vm = viewModel;
    }

    private async Task RunAsync(Func<Task> action)
    {
        try { await _vm.RunAsync(action); }
        catch (Exception ex) { _ = ToastView.ShowErrorAsync(ex.Message); }
    }

    private async void OnProcessChanged(object? sender, EventArgs e) => await RunAsync(_vm.LoadAsync);

    private void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not EmployeeStageAssignment item) return;
        _vm.Select(item);
        if (!_vm.HasDocument && !_vm.HasLink) _vm.Select(null);
    }

    private async void OnSignClicked(object? sender, EventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not EmployeeStageAssignment item) return;
        if (!await DisplayAlertAsync("Sign", $"Sign “{item.AssignmentName}”?", "Sign", "Cancel")) return;

        await RunAsync(async () =>
        {
            if (await _vm.SignAsync(item)) await _vm.LoadAsync();
            else _ = ToastView.ShowErrorAsync("Couldn’t sign. Please try again.");
        });
    }

    private async void OnViewClicked(object? sender, EventArgs e) => await RunAsync(async () =>
    {
        var file = await _vm.GetDocumentAsync();
        _vm.Select(null);

        var ext = Path.GetExtension(file?.Filename ?? "").ToLowerInvariant();
        if (file?.Document is not { Length: > 0 } bytes)
            _ = ToastView.ShowErrorAsync("Document not available.");
        else if (ext is ".pdf" or ".png" or ".jpg" or ".jpeg")
            await Navigation.PushAsync(new DocumentViewPage(bytes));
        else
            await DisplayAlertAsync("File error", "Only PDF, JPG and PNG can be viewed. Use Download or Email.", "OK");
    });

    private async void OnDownloadClicked(object? sender, EventArgs e) => await RunAsync(async () =>
    {
        var file = await _vm.GetDocumentAsync();
        _vm.Select(null);
        if (file?.Document is not { Length: > 0 } bytes || string.IsNullOrEmpty(file.Filename))
        {
            _ = ToastView.ShowErrorAsync("Document not available.");
            return;
        }

        var path = Path.Combine(FileSystem.CacheDirectory, Path.GetFileName(file.Filename));
        await File.WriteAllBytesAsync(path, bytes);
        await Launcher.Default.OpenAsync(new OpenFileRequest("Document", new ReadOnlyFile(path)));
    });

    private async void OnEmailClicked(object? sender, EventArgs e) => await RunAsync(async () =>
    {
        await _vm.EmailAsync();
        _vm.Select(null);
        _ = ToastView.ShowAsync("Email sent", true);
    });

    private async void OnLinkClicked(object? sender, EventArgs e)
    {
        var url = _vm.Selected?.LinkPath;
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            await Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
        else
            await DisplayAlertAsync("Link", "This link can’t be opened.", "OK");
    }

    private void OnCloseClicked(object? sender, EventArgs e) => _vm.Select(null);
    private async void OnBackClicked(object? sender, EventArgs e) => await Navigation.PopAsync();
}