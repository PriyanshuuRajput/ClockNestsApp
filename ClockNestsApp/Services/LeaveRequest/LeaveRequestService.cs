using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.LeaveRequest
{
        public class LeaveRequestService
        {
            private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
            private readonly HttpClient _client;

            public LeaveRequestService(IHttpClientFactory factory)
            {
                _client = factory.CreateClient("ClockNestClient");
            }

            public Task<MobileAppActionResponse?> GetEntitlementsAsync(MobileAppAction request) => PostAsync("clockNest/timeattendance/mobileappentitlement/get", request);
            public Task<MobileAppActionResponse?> GetEntitlementDetailsAsync(MobileAppAction request) => PostAsync("clockNest/mobileapp/mobileappentitlementdetails/get", request);
            public Task<MobileAppActionResponse?> SendRequestAsync(MobileAppAction request) => PostAsync("clockNest/timeattendance/mobileappholidayrequest/post", request);
            public Task<MobileAppActionResponse?> DeleteRequestAsync(MobileAppAction request) => PostAsync("clockNest/mobileapp/mobileappdeleteholidays/post", request);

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
