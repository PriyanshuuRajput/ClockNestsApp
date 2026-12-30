using System.ComponentModel;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClockNestsApp.MVVM.Models.Enums;
using ClockNestsApp.MVVM.Models.MobileApp;
using ClockNestsApp.MVVM.Models.MobileAppModels;
using ClockNestsApp.MVVM.Models.OfflineDataModels;
using ClockNestsApp.Services.Dashboard;
using ClockNestsApp.Services.Shared;

namespace ClockNestsApp.MVVM.ViewModels.OfflineDataViewModels;

public class OfflineDataViewModel(DashboardService dashboardService, UserContextService userContextService) : INotifyPropertyChanged
{
    private static readonly string FilePath = Path.Combine(FileSystem.AppDataDirectory, "offline_punches.json");
    private static readonly SemaphoreSlim FileGate = new(1, 1);
    private static readonly SemaphoreSlim SyncGate = new(1, 1);

    public event PropertyChangedEventHandler? PropertyChanged;

    public List<OfflineListData> Punches { get; private set; } = new();
    public bool IsBusy { get; private set; }
    public bool IsSuccess { get; private set; }
    public bool CanSync => !IsBusy && Punches.Count > 0;
    public string Summary => Punches.Count switch
    {
        0 => "Nothing waiting to be sent",
        1 => "1 punch waiting to be sent",
        var n => $"{n} punches waiting to be sent"
    };

    private static string KeyOf(MobileAppAction punch) => $"{punch.CompanyId}-{punch.UserId}";
    public static string OwnerKey(UserContextService session) => $"{session.CompanyId}-{session.UserId}";

    private string? CurrentOwner =>
        userContextService.loggedInUser is null ? null : OwnerKey(userContextService);

    public static Task AddAsync(MobileAppAction request)
    {
        request.ClockingInfo!.ClockingTime = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Utc); // same as old app
        request.ClockingInfo.ClockingDevice = (ClockingDevice)11;                                  // 11 = offline
        return ChangeAsync(list => list.Add(request));
    }

    // Returns only this user's punches
    public static async Task<List<MobileAppAction>> ReadAsync(string? ownerKey)
    {
        if (string.IsNullOrEmpty(ownerKey)) return new();

        await FileGate.WaitAsync();
        try { return (await ReadFileAsync()).Where(p => KeyOf(p) == ownerKey).ToList(); }
        finally { FileGate.Release(); }
    }

    private static async Task<List<MobileAppAction>> ReadFileAsync() =>
        File.Exists(FilePath)
            ? JsonSerializer.Deserialize<List<MobileAppAction>>(await File.ReadAllTextAsync(FilePath)) ?? new()
            : new();

    private static async Task ChangeAsync(Action<List<MobileAppAction>> change)
    {
        await FileGate.WaitAsync();
        try
        {
            var list = await ReadFileAsync();
            change(list);
            await File.WriteAllTextAsync(FilePath + ".tmp", JsonSerializer.Serialize(list));
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        finally { FileGate.Release(); }
    }

    // ---------- Page ----------

    public async Task LoadAsync()
    {
        Punches = (await ReadAsync(CurrentOwner))
            .Select(p => new OfflineListData
            {
                ClockingTime = p.ClockingInfo!.ClockingTime.GetValueOrDefault(),
                ClockingTypeName = Regex.Replace($"{p.ClockingInfo.ClockingType}", "(?<=[a-z])(?=[A-Z])", " ")
            })
            .OrderBy(r => r.ClockingTime)
            .ToList();
        Refresh();
    }

    // Returns how many punches are still waiting
    public async Task<int> SyncAsync()
    {
        IsBusy = true;
        Refresh();
        await SyncGate.WaitAsync();   // never send the same punch twice at once
        try
        {
            var owner = CurrentOwner;
            var queue = (await ReadAsync(owner)).OrderBy(p => p.ClockingInfo!.ClockingTime).ToList();

            foreach (var punch in queue)
            {
                if (CurrentOwner != owner) break;   // user changed during sync

                try
                {
                    var response = await dashboardService.SubmitInAsync(punch);
                    if (response?.ApiResponse?.Status != true) continue;   // rejected: keep it

                    // Remove straight away, so a later failure can't resend it
                    var sent = JsonSerializer.Serialize(punch);
                    await ChangeAsync(list => list.RemoveAll(p => JsonSerializer.Serialize(p) == sent));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Offline sync failed: {ex}");
                }
            }

            await LoadAsync();
            IsSuccess = Punches.Count == 0;
            return Punches.Count;
        }
        finally
        {
            SyncGate.Release();
            IsBusy = false;
            Refresh();
        }
    }

    public void HideSuccess() { IsSuccess = false; Refresh(); }

    private void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}