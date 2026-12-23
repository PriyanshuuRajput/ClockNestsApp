using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.TimeRegister
{
    public class TimeRegisterService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private readonly HttpClient _client;

        public TimeRegisterService(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("ClockNestClient");
        }

        public Task<MobileAppActionResponse?> GetTimesheetAsync(MobileAppAction request) => PostAsync("clocknest/mobileapp/mobileapptimesheet/get", request);
        public Task<MobileAppActionResponse?> SetShiftAvailabilityAsync(MobileAppAction request) => PostAsync("clocknest/mobileapp/mobileappemployeeavailability/post", request);
        public Task<MobileAppActionResponse?> SendHolidayRequestAsync(MobileAppAction request) => PostAsync("clocknest/timeattendance/mobileappholidayrequest/post", request);
        public Task<MobileAppActionResponse?> GetWorkRecordsWithoutOvertimeAsync(MobileAppAction request) =>PostAsync("clocknest/mobileapp/workrecordswithoutovertime/get", request);

        private async Task<MobileAppActionResponse?> PostAsync(string url, MobileAppAction request)
        {
            using var response = await _client.PostAsJsonAsync(url, request);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"{(int)response.StatusCode}: {json}");
            }

            return JsonSerializer.Deserialize<MobileAppActionResponse>(json, JsonOptions);
        }
    }
}