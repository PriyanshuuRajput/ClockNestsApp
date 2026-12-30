using ClockNestsApp.MVVM.Models.Documents;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.Services.Shared;
using ClockNestsApp.Services.Workflow;
using System.ComponentModel;

namespace ClockNestsApp.MVVM.ViewModels.WorkflowViewModels;

public record WorkflowProcess(int Id, string Name);

public class WorkflowViewModel(WorkflowService service, UserContextService context) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public List<WorkflowProcess> Processes { get; } = context.loggedInUser?.Processes?
        .Select(p => new WorkflowProcess((int)p.Id, p.Name)).ToList() ?? new();

    public WorkflowProcess? Process { get; set; }
    public List<EmployeeStageAssignment> Items { get; private set; } = new();
    public EmployeeStageAssignment? Selected { get; private set; }
    public bool IsBusy { get; private set; }

    public bool IsSheetOpen => Selected != null;
    public bool HasDocument => Selected?.CompanyDocumentId > 0;
    public bool HasLink => !string.IsNullOrEmpty(Selected?.LinkName);

    public void Select(EmployeeStageAssignment? item)
    {
        Selected = item;
        Refresh();
    }

    public async Task LoadAsync()
    {
        if (Process is null || context.EmployeeId is not int employeeId) return;
        Items = await service.GetStageAssignmentsAsync(employeeId, Process.Id) ?? new();
        Refresh();
    }

    public async Task<CompanyDocument?> GetDocumentAsync()
    {
        var request = CreateRequest();
        request.CompanyDocumentId = Selected!.CompanyDocumentId;
        return Check(await service.GetCompanyDocumentAsync(request)).CompanyDocument;
    }

    public async Task EmailAsync()
    {
        var request = CreateRequest();
        request.CompanyDocumentId = Selected!.CompanyDocumentId;
        Check(await service.EmailCompanyDocumentAsync(request));
    }

    public async Task<bool> SignAsync(EmployeeStageAssignment item)
    {
        var request = CreateRequest();
        request.StageAssignmentId = item.StageAssignmentId;
        return Check(await service.SignAssignmentAsync(request)).SignedStageAssignmentId > 0;
    }

    public async Task RunAsync(Func<Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        Refresh();
        try { await action(); }
        finally { IsBusy = false; Refresh(); }
    }

    private MobileAppAction CreateRequest() => new()
    {
        UserId = context.UserId,
        EmployeeId = context.EmployeeId,
        CompanyId = context.CompanyId,
        MobileAppAccess = context.MobileAppAccess,
        MobileAppRecentVersionDetails = $"V {AppInfo.VersionString} on {DeviceInfo.Platform}"
    };

    private static MobileAppActionResponse Check(MobileAppActionResponse? response)
    {
        if (response is null) throw new Exception("No response received from server.");
        if (response.HasAccessChanged) throw new Exception("Your app access has changed. Please log in again.");
        return response;
    }

    private void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}