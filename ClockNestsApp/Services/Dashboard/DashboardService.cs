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
        private async Task<MobileAppActionResponse?> PostAsync(string url, MobileAppAction request)
        {
            using var response = await _client.PostAsJsonAsync(url, request);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                throw new Exception($"{(int)response.StatusCode}: {body}");
            }
            return await response.Content.ReadFromJsonAsync<MobileAppActionResponse>(JsonOptions);
        }
    }
}
