using ClockNestsApp.MVVM.ViewModels;
using ClockNestsApp.Services.Announcements;

namespace ClockNestsApp.MVVM.Views.Announcements;

public partial class AnnouncementPage : ContentPage
{
    private readonly AnnouncementViewModel viewModel;

    public AnnouncementPage(AnnouncementService service)
    {
        InitializeComponent();
        BindingContext = viewModel = new AnnouncementViewModel(this, service);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (!viewModel.IsPopupOpen) return base.OnBackButtonPressed();
        viewModel.ClosePopupCommand.Execute(null);
        return true;
    }

}