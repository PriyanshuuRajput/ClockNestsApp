using ClockNestsApp.Controls;
using ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels;
using CommunityToolkit.Maui.Core;

namespace ClockNestsApp.MVVM.Views.Home.FaceRegister;

public partial class FaceRegisterPage : ContentPage
{
    private readonly FaceRegisterViewModel _viewModel;
    private readonly Func<Task> _onRegistered;
    private readonly Func<Task> _onCancelled;

    private bool _cameraRunning;
    private bool _isCapturing;
    private bool _isSubmitting;
    private bool _isCompleted;

    // photo the user captured and is reviewing before submitting
    private byte[]? _capturedBytes;

    public FaceRegisterPage()
    {
        InitializeComponent();

        _viewModel = IPlatformApplication.Current!.Services.GetRequiredService<FaceRegisterViewModel>();
        _onRegistered = async () => await Shell.Current.GoToAsync("..");
        _onCancelled = async () => await Shell.Current.GoToAsync("..");
        BindingContext = _viewModel;
    }

    public FaceRegisterPage(FaceRegisterViewModel viewModel, Func<Task> onRegistered, Func<Task> onCancelled)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _onRegistered = onRegistered;
        _onCancelled = onCancelled;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await StartFrontCameraAsync();
    }

    protected override void OnDisappearing()
    {
        StopCamera();
        base.OnDisappearing();
    }

    // ---------- Camera ----------

    private async Task StartFrontCameraAsync()
    {
        try
        {
            // reset the review state so a retake always starts clean
            _capturedBytes = null;
            _isCapturing = false;
            _viewModel.IsLoading = false;

            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();

            if (status != PermissionStatus.Granted)
            {
                SetState("Camera permission needed",
                         "Allow camera access in Settings to register your face.");
                _ = ToastView.ShowWarningAsync("Camera permission is required.");
                return;
            }

            var provider = IPlatformApplication.Current!.Services.GetRequiredService<ICameraProvider>();

            await provider.RefreshAvailableCameras(CancellationToken.None);

            var front = provider.AvailableCameras?.FirstOrDefault(c => c.Position == CameraPosition.Front);

            if (front == null)
            {
                _ = ToastView.ShowErrorAsync("No front camera found on this device.");
                return;
            }

            // make sure an old preview is fully stopped before starting a new one
            StopCamera();

            Camera.SelectedCamera = front;

            RegisterPhotoImage.IsVisible = false;
            PlaceholderLabel.IsVisible = false;
            Camera.IsVisible = true;

            // let the camera view get its size before starting the preview
            await Task.Delay(250);

            await Camera.StartCameraPreview(CancellationToken.None);
            _cameraRunning = true;

            ShowCaptureButtons();

            SetState("Position your face", "Look straight at the camera in good lighting.");
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync($"Could not start camera: {ex.Message}");
        }
    }

    private void StopCamera()
    {
        if (!_cameraRunning)
            return;

        try
        {
            Camera.StopCameraPreview();
        }
        catch
        {
        }

        _cameraRunning = false;
    }

    private void SetState(string title, string hint)
    {
        StatusLabel.Text = title;
        HintLabel.Text = hint;
    }

    // Live camera: only "Take photo" (+ Cancel)
    private void ShowCaptureButtons()
    {
        RegisterCameraButton.IsVisible = true;
        SubmitButton.IsVisible = false;
        RetakeButton.IsVisible = false;
    }

    // Reviewing the captured photo: "Submit photo" + "Retake"
    private void ShowReviewButtons()
    {
        RegisterCameraButton.IsVisible = false;
        SubmitButton.IsVisible = true;
        RetakeButton.IsVisible = true;
    }

    // ---------- Step 1: take the photo ----------

    private async void RegisterCameraButton_Clicked(object sender, EventArgs e)
    {
        if (!_cameraRunning || _isCapturing || _isSubmitting || _isCompleted)
            return;

        try
        {
            _isCapturing = true;
            await Camera.CaptureImage(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _isCapturing = false;
            _ = ToastView.ShowErrorAsync($"Could not capture photo: {ex.Message}");
        }
    }

    private async void Camera_MediaCaptured(object? sender, MediaCapturedEventArgs e)
    {
        try
        {
            byte[] imageBytes;

            using (var ms = new MemoryStream())
            {
                await e.Media.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (_isCompleted)
                    return;

                // Only show the photo for review. Nothing is submitted yet.
                _capturedBytes = imageBytes;

                StopCamera();
                Camera.IsVisible = false;
                RegisterPhotoImage.IsVisible = true;

                _viewModel.SetPhoto(imageBytes);

                ShowReviewButtons();
                SetState("Check your photo",
                         "Is your face clear and fully visible? Submit it, or retake.");
            });
        }
        catch (Exception ex)
        {
            _ = ToastView.ShowErrorAsync($"An error occurred: {ex.Message}");
            await MainThread.InvokeOnMainThreadAsync(async () => await StartFrontCameraAsync());
        }
        finally
        {
            _isCapturing = false;
        }
    }

    private void Camera_MediaCaptureFailed(object? sender, MediaCaptureFailedEventArgs e)
    {
        _isCapturing = false;
        _ = ToastView.ShowErrorAsync($"Capture failed: {e.FailureReason}");
    }

    // ---------- Step 2: user confirms, then submit ----------

    private async void SubmitButton_Clicked(object sender, EventArgs e)
    {
        if (_capturedBytes == null || _isSubmitting || _isCompleted)
            return;

        try
        {
            _isSubmitting = true;

            SetState("Verifying photo", "Please wait a moment...");

            var result = await _viewModel.RegisterAsync(_capturedBytes);

            if (!result.Success)
            {
                _viewModel.IsLoading = false;

                // keep the photo on screen, user can resubmit or retake
                ShowReviewButtons();
                SetState("Registration failed", "Please retake your photo and try again.");

                // not awaited: the toast stays for seconds and must not block the flow
                _ = ToastView.ShowErrorAsync("Face registration failed. Please try again.");
                return;
            }

            _isCompleted = true;

            await Task.Delay(TimeSpan.FromSeconds(2));

            _viewModel.IsLoadingSuccessful = false;

            await _onRegistered();
        }
        catch (Exception ex)
        {
            _viewModel.IsLoading = false;
            ShowReviewButtons();

            _ = ToastView.ShowErrorAsync($"An error occurred: {ex.Message}");
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    // ---------- Retake ----------

    private async void RetakeButton_Clicked(object sender, EventArgs e)
    {
        if (_isCompleted || _isSubmitting)
            return;

        await StartFrontCameraAsync();
    }

    // ---------- Cancel / back ----------

    private async void CancelButton_Clicked(object sender, EventArgs e)
    {
        await CompleteCancelledAsync();
    }

    private async Task CompleteCancelledAsync()
    {
        if (_isCompleted || _isCapturing || _isSubmitting)
            return;

        _isCompleted = true;
        StopCamera();

        await _onCancelled();
    }

    protected override bool OnBackButtonPressed()
    {
        MainThread.BeginInvokeOnMainThread(async () => await CompleteCancelledAsync());
        return true;
    }
}