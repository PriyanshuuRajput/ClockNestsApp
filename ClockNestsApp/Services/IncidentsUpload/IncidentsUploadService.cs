using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.IncidentsUpload
{
    public class IncidentsUploadService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient _client;

        public IncidentsUploadService(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("ClockNestClient");
        }
        public async Task<MobileAppActionResponse?> SendUploadDetailsAsync(MobileAppAction request)
        {
            using var response = await _client.PostAsJsonAsync("clocknest/mobileapp/mobileappuploaddetails/post", request, JsonOptions);

            var json = await response.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine($"API clocknest/mobileapp/mobileappuploaddetails/post -> {(int)response.StatusCode}");
            System.Diagnostics.Debug.WriteLine(json);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"{(int)response.StatusCode}: {json}");
            }

            return JsonSerializer.Deserialize<MobileAppActionResponse>(json, JsonOptions);
        }
    }
}