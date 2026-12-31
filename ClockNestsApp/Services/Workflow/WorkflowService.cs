using ClockNestsApp.MVVM.Models.Documents;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClockNestsApp.Services.Workflow
{
    public class WorkflowService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private readonly HttpClient _client;

        public WorkflowService(IHttpClientFactory factory)
        {
            _client = factory.CreateClient("ClockNestClient");
        }

        // TODO: confirm these routes with your new API
        public Task<List<EmployeeStageAssignment>?> GetStageAssignmentsAsync(int employeeId, int processId) =>
            PostAsync<List<EmployeeStageAssignment>>("ClockNest/humanresources/employeestageassignments/get",
                new { EmployeeId = employeeId, ProcessId = processId });

        public Task<MobileAppActionResponse?> GetCompanyDocumentAsync(MobileAppAction request) =>
            PostAsync<MobileAppActionResponse>("ClockNest/mobileapp/mobileappcompanydocument/get", request);

        public Task<MobileAppActionResponse?> SignAssignmentAsync(MobileAppAction request) =>
            PostAsync<MobileAppActionResponse>("ClockNest/mobileapp/mobileappupdateemployeeassignment/post", request);

        public Task<MobileAppActionResponse?> EmailCompanyDocumentAsync(MobileAppAction request) =>
            PostAsync<MobileAppActionResponse>("ClockNest/mobileapp/mobileappemailusercompanydocument/post", request);

        private async Task<T?> PostAsync<T>(string url, object request)
        {
            using var response = await _client.PostAsJsonAsync(url, request);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"{(int)response.StatusCode}: {json}");
            }

            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
    }
}