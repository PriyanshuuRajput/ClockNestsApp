using ClockNestsApp.MVVM.ViewModels.IncidentUploadViewModels;

namespace ClockNestsApp.MVVM.Views.Home.IncidentUploads;

public partial class IncidentUploads : ContentPage
{
    private readonly IncidentUploadViewModel _viewModel;

    public IncidentUploads(IncidentUploadViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.RefreshTime();
    }

    private async void OnAddPhotoTapped(object sender, EventArgs e)
    {
        var error = await _viewModel.AddPhotoAsync();
        if(!string.IsNullOrEmpty(error))
        {
            await DisplayAlertAsync("Error", error, "OK");
        }

    }

    private void OnRemovePhotoTapped(object sender, TappedEventArgs e)
    {
        if (sender is BindableObject button && button.BindingContext is IncidentPhoto photo)
        {
            _viewModel.RemovePhoto(photo);
        }
    }
    private bool _isUsingLocation;
    private bool _isFetchingLocation;

    private void SetLocationButton(bool active)
    {
        _isUsingLocation = active;
        LocationEntry.IsActionActive = active;
    }

    private async void OnUseLocationToggled(object sender, EventArgs e)
    {
        if (_isFetchingLocation)
            return;

        _isFetchingLocation = true;
        try
        {
            var error = await _viewModel.UseMyLocationAsync();

            if (!string.IsNullOrEmpty(error))
            {
                await DisplayAlertAsync("Error", error, "OK");
                return;
            }

            SetLocationButton(true);
        }
        finally
        {
            _isFetchingLocation = false;
        }
    }
    private void OnBackToReportClicked(object sender, EventArgs e)
    {
        _viewModel.BackToForm();
    }

    private void OnReportAnotherClicked(object sender, EventArgs e)
    {
        _viewModel.ResetForm();
        SetLocationButton(false);
    }

    private async void OnDoneClicked(object? sender, EventArgs e)
    {
        _viewModel.ResetForm();
        SetLocationButton(false);
        await Shell.Current.GoToAsync("//dashboard");
    }

}