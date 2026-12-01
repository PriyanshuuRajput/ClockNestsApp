using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.IncidentUploadModels;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.Services.IncidentsUpload;
using ClockNestsApp.Services.Shared;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ClockNestsApp.MVVM.ViewModels.IncidentUploadViewModels
{
    public enum IncidentScreen
    {
        Form, Sent, Failed
    }
    public class IncidentPhoto
    {
        public IncidentPhoto(IncidentUploads uploads)
        {
            Uploads = uploads;
            PreviewImage = ImageSource.FromStream(() => new MemoryStream(uploads.FileBytes));
        }
        public IncidentUploads Uploads { get; }
        public byte[] Bytes => Uploads.FileBytes;
        public ImageSource PreviewImage { get; }
    }
    public class IncidentUploadViewModel : INotifyPropertyChanged
    {
        private const int MaxPhotos = 5;

        private const bool PhotosRequired = true;
        private readonly IncidentsUploadService _incidentsUploadService;
        private readonly UserContextService _userContextService;

        private string _location = string.Empty;
        private string _notes = string.Empty;
        private bool isSending = false;
        private bool _canRetry = true;

        private IncidentScreen _screen = IncidentScreen.Form;
        private string _errorTitle = string.Empty;
        private string _errorMessage = string.Empty;
        private string _nowText = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ICommand SendCommand { get; }

        public IncidentUploadViewModel(IncidentsUploadService incidentsUploadService, UserContextService userContextService)
        {

            _incidentsUploadService = incidentsUploadService;
            _userContextService = userContextService;

            SendCommand = new Command(async () => await SendAsync(), CanSend);

            Photos.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(PhotoCountText));
                OnPropertyChanged(nameof(PhotoHint));
                OnPropertyChanged(nameof(CanAddPhoto));
                RefreshSend();
            };

            RefreshTime();
        }

        public ObservableCollection<IncidentPhoto> Photos { get; } = new();

        public string Location
        {
            get => _location;
            set
            {
                if (_location != value)
                {
                    _location = value;
                    OnPropertyChanged(nameof(Location));
                    RefreshSend();
                }
            }
        }
        public string Notes
        {
            get => _notes;
            set
            {
                if (_notes != value)
                {
                    _notes = value;
                    OnPropertyChanged(nameof(Notes));
                    RefreshSend();
                }
            }
        }
        public string NowText
        {
            get => _nowText;
            private set
            {
                if (_nowText != value)
                {
                    _nowText = value;
                    OnPropertyChanged(nameof(NowText));
                }
            }
        }
        public bool CanAddPhoto => Photos.Count < MaxPhotos;
        public string PhotoCountText => $"{Photos.Count}/{MaxPhotos} photos";

        public string PhotoHint => PhotosRequired ? "Add at least one photo" : "Photos are optional but help for review";

        public IncidentScreen Screen
        {
            get => _screen;
            private set
            {
                if (_screen != value)
                {
                    _screen = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsForm));
                    OnPropertyChanged(nameof(IsSent));
                    OnPropertyChanged(nameof(IsFailed));
                }
            }
        }

        public bool IsForm=> Screen == IncidentScreen.Form;
        public bool IsSent => Screen == IncidentScreen.Sent;
        public bool IsFailed => Screen == IncidentScreen.Failed;

        public bool IsSending
        {
            get => isSending;
            private set
            {
                if (isSending != value)
                {
                    isSending = value;
                    OnPropertyChanged();
                    RefreshSend();
                }
            }
        }
        public string ErrorTitle
        {
            get => _errorTitle;
            private set
            {
                if (_errorTitle != value)
                {
                    _errorTitle = value;
                    OnPropertyChanged();
                }
            }
        }
        public string ErrorMessage
        {
            get => _errorMessage;
            private set
            {
                if (_errorMessage != value)
                {
                    _errorMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool CanRetry
        {
            get => _canRetry;
            private set
            {
                if (_canRetry != value)
                {
                    _canRetry = value;
                    OnPropertyChanged();
                }
            }
        }

        public string SentLocation { get; private set; } = string.Empty;
        public string SentAtText { get; private set; } = string.Empty;
        public string SentPhotosText { get; private set; } = string.Empty;

        public void RefreshTime()
        {
            NowText = DateTime.Now.ToString("dd MMMM yyyy, h:mm tt", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            RefreshSend();
        }

        public async Task<string?> AddPhotoAsync()
        {
            if (!CanAddPhoto)
            {
                return null;
            }
            try
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await Application.Current.MainPage.DisplayAlertAsync
                        ("Error", "Photo capture is not supported on this device.", "OK");
                    return null;
                }
                var file = await MediaPicker.Default.CapturePhotoAsync();
                if (file == null)
                {
                    return null;
                }
                using var stream = await file.OpenReadAsync();
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);

                Photos.Add(new IncidentPhoto(new IncidentUploads
                {
                    EmployeeId = _userContextService.EmployeeId ?? 0 ,
                    CompanyId = _userContextService.CompanyId,
                    FilePath = file.FullPath,
                    FileBytes = memoryStream.ToArray()
                }));
                return null;
            }
            catch (FeatureNotSupportedException)
            {
                return "Photo capture is not supported on this device.";
            }
            catch (PermissionException)
            {
                return "Permission to access the camera was denied.";
            }
            catch (Exception ex)
            {
                return $"Error capturing photo: {ex.Message}";
            }
        }

        public void RemovePhoto(IncidentPhoto photo)
        {
            Photos.Remove(photo);
        }
        public async Task<string?> UseMyLocationAsync()
        {
            var previous = Location;
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                    return "Permission to access location was denied.";

                Location = "Locating…";

                var location = await Geolocation.Default.GetLastKnownLocationAsync();

                bool isFresh = location != null
                    && DateTimeOffset.Now - location.Timestamp < TimeSpan.FromMinutes(2);

                if (!isFresh)
                {
                    location = await Geolocation.Default.GetLocationAsync(new GeolocationRequest
                    {
                        DesiredAccuracy = GeolocationAccuracy.Medium,
                        Timeout = TimeSpan.FromSeconds(8)
                    }) ?? location;
                }

                if (location == null)
                {
                    Location = previous;
                    return "Unable to retrieve location.";
                }

                Location = await GetAddressAsync(location.Latitude, location.Longitude);
                return null;
            }
            catch (FeatureNotSupportedException)
            {
                Location = previous;
                return "Geolocation is not supported on this device.";
            }
            catch (FeatureNotEnabledException)
            {
                Location = previous;
                return "Please turn on location services.";
            }
            catch (PermissionException)
            {
                Location = previous;
                return "Permission to access location was denied.";
            }
            catch (Exception ex)
            {
                Location = previous;
                return $"Error retrieving location: {ex.Message}";
            }
        }
        private static async Task<string> GetAddressAsync(double lat, double lon)
        {
            var fallback = $"{lat:F5}, {lon:F5}";
            try
            {
                var lookup = Geocoding.Default.GetPlacemarksAsync(lat, lon);
                if (await Task.WhenAny(lookup, Task.Delay(4000)) != lookup)
                    return fallback;

                var p = (await lookup)?.FirstOrDefault();
                if (p == null) return fallback;

                var street = $"{p.SubThoroughfare} {p.Thoroughfare}".Trim();
                var address = string.Join(", ", new[] { street, p.SubLocality, p.Locality, p.AdminArea }
                     .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct());

                return string.IsNullOrWhiteSpace(address) ? fallback : address;
            }
            catch
            {
                return fallback; 
            }
        }
        public void BackToForm()
        {
            Screen = IncidentScreen.Form;
        }
        public void ResetForm()
        {
            Location = string.Empty;
            Notes = string.Empty;
            Photos.Clear();
            RefreshTime();
            Screen = IncidentScreen.Form;
        }

        private bool CanSend() => !IsSending && !string.IsNullOrWhiteSpace(Location)
                                            && !string.IsNullOrWhiteSpace(Notes)
                                            && (!PhotosRequired || Photos.Count > 0);

        private void RefreshSend() => (SendCommand as Command)?.ChangeCanExecute();

        private async Task SendAsync()
        {
            if (!CanSend()) return;

            try
            {
                IsSending = true;
                foreach (var photo in Photos)
                    photo.Uploads.Notes = Notes.Trim();

                var request = new MobileAppAction()
                {
                    UserId = _userContextService.UserId,
                    EmployeeId = _userContextService.EmployeeId,
                    CompanyId = _userContextService.CompanyId,
                    MobileAppAccess = _userContextService.MobileAppAccess

                };
                request.UploadDetails = new IncidentUploads
                {
                    UploadType = IncidentUploadType.Incident,
                    Location = Location.Trim(),
                    Notes = Notes.Trim(),
                    Photos = Photos.Select(p => p.Bytes).ToList()
                };
                var response = await _incidentsUploadService.SendUploadDetailsAsync(request);
                if (response == null)
                {
                    Fail("Couldn’t send your report", "No response received from server. Your details are still here.");
                    return;
                }

                if (response.HasAccessChanged)
                {
                    Fail("Please sign in again", "Your app access has changed. Please log in again.", canRetry: false);
                    return;
                }

                if (!response.IsUploadComplete)
                {
                    Fail("Couldn’t send your report", "Your details and photos are still here. Please try again.");
                    return;
                }

                SentLocation = Location.Trim();
                SentAtText = DateTime.Now.ToString("dd MMM yyyy, hh:mm tt");
                SentPhotosText = Photos.Count == 1 ? "1 attached" : $"{Photos.Count} attached";
                OnPropertyChanged(nameof(SentLocation));
                OnPropertyChanged(nameof(SentAtText));
                OnPropertyChanged(nameof(SentPhotosText));

                Screen = IncidentScreen.Sent;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SendAsync failed: {ex}");
                Fail("Couldn’t send your report", "Check your connection and try again. Your details are still here.");
            }
            finally
            {
                IsSending = false;
            }
        }

        private void Fail(string title, string message, bool canRetry = true)
        {
            ErrorTitle = title;
            ErrorMessage = message;
            CanRetry = canRetry;
            Screen = IncidentScreen.Failed;
        }
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
