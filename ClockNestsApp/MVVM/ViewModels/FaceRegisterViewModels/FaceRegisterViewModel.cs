using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.FaceRecognition;
using ClockNestsApp.Services.Shared;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClockNestsApp.MVVM.ViewModels.FaceRegisterViewModels
{
    public class FaceRegisterViewModel : INotifyPropertyChanged
    {
        private readonly DashboardService _dashboardService;
        private readonly UserContextService _userContextService;
        private readonly MobileAppLoginDetails _details;
        private readonly FaceService _faceService;

        private bool _isLoading;
        private bool _isLoadingSuccessful;
        private ImageSource? _photoSource = "avatar.png";

        public event PropertyChangedEventHandler? PropertyChanged;

        public FaceRegisterViewModel(DashboardService dashboardService,UserContextService userContextService,MobileAppLoginDetails details,FaceService faceService)
        {
            _dashboardService = dashboardService;
            _userContextService = userContextService;
            _details = details;
            _faceService = faceService;
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotBusy)); }
        }

        public bool IsLoadingSuccessful
        {
            get => _isLoadingSuccessful;
            set { _isLoadingSuccessful = value; OnPropertyChanged(); }
        }

        public bool IsNotBusy => !IsLoading;

        public ImageSource? PhotoSource
        {
            get => _photoSource;
            private set { _photoSource = value; OnPropertyChanged(); }
        }

        public void SetPhoto(byte[] bytes) => PhotoSource = ImageSource.FromStream(() => new MemoryStream(bytes));

        public async Task<(bool Success, string? Error)> RegisterAsync(byte[] photoBytes)
        {
            try
            {
                IsLoading = true;

                var embedding = await _faceService.GetEmbeddingAsync(photoBytes);
                if (embedding == null)
                    return (false, "No face detected. Make sure your face is clearly visible.");

                await _faceService.SaveTemplateAsync(_userContextService.EmployeeId!.Value, embedding);

                // Tell the server we're registered and store the photo for spot checks.
                // No Azure person is created any more; a placeholder id keeps the old field populated.
                var response = await _dashboardService.RegisterUserForFaceRecognitionAsync(
                    CreateRequest(), Guid.NewGuid().ToString(), photoBytes);

                if (response == null) return (false, "No response received from server.");
                if (response.HasAccessChanged) return (false, "Your app access has changed. Please log in again.");
                if (response.RegisteredForFacialRecognition != true)
                    return (false, "The server could not save your registration.");

                _details.IsRegisteredForFaceRecognition = true;
                IsLoadingSuccessful = true;
                return (true, null);
            }
            catch (Exception ex) { return (false, ex.Message); }
            finally { IsLoading = false; }
        }

        private MobileAppAction CreateRequest() => new()
        {
            UserId = _userContextService.UserId,
            EmployeeId = _userContextService.EmployeeId,
            CompanyId = _userContextService.CompanyId,
            MobileAppAccess = _userContextService.MobileAppAccess
        };

        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
