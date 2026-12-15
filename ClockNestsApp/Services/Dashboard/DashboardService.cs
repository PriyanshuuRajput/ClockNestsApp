using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.Dashboard
{
    public class DashboardService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private readonly HttpClient _client;

        public DashboardService(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("ClockNestClient");
        }

        public Task<MobileAppActionResponse?> GetDashboardDetailsAsync(MobileAppAction request) => PostAsync("ClockNest/mobileapp/homescreendetails/get", request);
        public Task<MobileAppActionResponse?> SubmitInAsync(MobileAppAction request) => PostAsync("ClockNest/timeattendance/mobileappaction/post", request);
        public Task<MobileAppActionResponse?> GetEmployeePhotoAsync(MobileAppAction request) => PostAsync("ClockNest/mobileapp/employeephoto/get", request);
        public Task<MobileAppActionResponse?> GetWeeklySummaryAsync(MobileAppAction request) => PostAsync("ClockNest/mobileapp/mobileapptimesheet/get", request);
        public Task<MobileAppActionResponse?> RegisterUserForFaceRecognitionAsync(
            MobileAppAction request, string faceRecognitionPersonId, byte[] photoBytes)
        {
            request.ClockingInfo ??= new ClockingInfo
            {
                EmployeeId = request.EmployeeId ?? 0,
                ClockingDevice = ClockingDevice.SmartPhone
            };
            request.MobileAppActionType = MobileAppActionType.RegisterFaceRecognition;
            request.FaceRecognitionPersonId = faceRecognitionPersonId;
            request.PhotoBytes = photoBytes;

            return SubmitInAsync(request);
        }
        public Task<MobileAppActionResponse?> SendClockInPhotoAsync(MobileAppAction request, byte[] photoBytes)
        {
            request.ClockingInfo ??= new ClockingInfo
            {
                EmployeeId = request.EmployeeId ?? 0,
                ClockingType = ClockingType.ClockIn,
                ClockingDevice = ClockingDevice.SmartPhone
            };
            request.MobileAppActionType = MobileAppActionType.SendClockInPhoto;
            request.PhotoBytes = photoBytes;
            request.RaiseFaceRecognitionException = true;

            return SubmitInAsync(request);
        }

        private async Task<MobileAppActionResponse?> PostAsync(string url, MobileAppAction request)
        {
            using var response = await _client.PostAsJsonAsync(url, request);

            var json = await response.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine("API JSON Response:");
            System.Diagnostics.Debug.WriteLine(json);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"{(int)response.StatusCode}: {json}");
            }

            return JsonSerializer.Deserialize<MobileAppActionResponse>(json, JsonOptions);
        }
    }
}