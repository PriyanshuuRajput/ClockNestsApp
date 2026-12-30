using ClockNestsApp.MVVM.Models.WorkRecordModels;
using ClockNestsApp.Services.Shared;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace ClockNestsApp.MVVM.ViewModels.AccountViewModels;

public class CostCentreViewModel : INotifyPropertyChanged
{
    public const string PreferenceKey = "clocknestdefaultcostcentre";

    private readonly List<CostCentre> _all;
    private List<CostCentre> _costCentres;
    private CostCentre? _selected;
    private string _searchText = "";

    public CostCentreViewModel(UserContextService userContext)
    {
        _all = (userContext.loggedInUser?.CostCentres ?? Enumerable.Empty<CostCentre>()).ToList();
        _costCentres = _all;
    }

    public List<CostCentre> CostCentres
    {
        get => _costCentres;
        private set { _costCentres = value; OnPropertyChanged(); }
    }

    public CostCentre? Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanSet));
        }
    }

    public bool CanSet => Selected is not null;

    public string SearchText
    {
        get => _searchText;
        set
        {
            _searchText = value ?? "";
            Selected = null;
            CostCentres = _all
                .Where(c => c.Name?.Contains(_searchText, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();
        }
    }

    public string CurrentText
    {
        get
        {
            var json = Preferences.Default.Get(PreferenceKey, "");
            var saved = json.Length == 0 ? null : JsonSerializer.Deserialize<CostCentre>(json);
            return "Current cost centre: " + (saved?.Name ?? "Not set");
        }
    }

    public void Save()
    {
        if (Selected is not null)
            Preferences.Default.Set(PreferenceKey, JsonSerializer.Serialize(Selected));
    }

    public void Clear() => Preferences.Default.Remove(PreferenceKey);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}