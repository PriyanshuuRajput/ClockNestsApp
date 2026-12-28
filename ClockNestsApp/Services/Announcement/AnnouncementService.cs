using ClockNestsApp.MVVM.Models.ClockingModels;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.Services.Shared;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.Announcements
{
    public class AnnouncementService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private readonly HttpClient _client;
        private readonly UserContextService _userContextService;

        public AnnouncementService(IHttpClientFactory factory, UserContextService userContextService)
        {
            _client = factory.CreateClient("ClockNestClient");
            _userContextService = userContextService;
        }

        public Task<MobileAppActionResponse> GetAnnouncementsAsync() => PostAsync("clockNest/mobileapp/mobileappannouncement/get", CreateRequest());

        public Task<MobileAppActionResponse> SetActionedAsync(int announcementId) => PostAsync("clockNest/mobileapp/mobileappannouncementarchive/post", CreateRequest(announcementId));

        public Task<MobileAppActionResponse> SetReadAsync(int announcementId) => PostAsync("clockNest/mobileapp/mobileappannouncementread/post", CreateRequest(announcementId));

        public Task<MobileAppActionResponse> EmailDocumentAsync(int announcementId) => PostAsync("clockNest/mobileapp/mobileappemailuserannouncementdocument/post", CreateRequest(announcementId));

        public Task<MobileAppActionResponse> SendPushTokenAsync(string token)
        {
            var request = CreateRequest();
            request.UserPushNotificationToken = token;
            return PostAsync("clockNest/mobileapp/mobileappuserpushnotificationtoken/post", request);
        }
        private MobileAppAction CreateRequest(int announcementId = 0) => new()
        {
            ClockingInfo = new ClockingInfo(),
            UserId = _userContextService.UserId,
            EmployeeId = _userContextService.EmployeeId,
            CompanyId = _userContextService.CompanyId,
            MobileAppAccess = _userContextService.MobileAppAccess,
            MobileAppRecentVersionDetails = $"V {AppInfo.VersionString} on {DeviceInfo.Platform}",
            AnnouncementId = announcementId
        };

        private async Task<MobileAppActionResponse> PostAsync(string url, MobileAppAction request)
        {
            using var response = await _client.PostAsJsonAsync(url, request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"{(int)response.StatusCode}: {json}");

            return JsonSerializer.Deserialize<MobileAppActionResponse>(json, JsonOptions)
                   ?? throw new InvalidOperationException("Empty response from server.");
        }
    }
}