using ClockNestsApp.MVVM.Models.Enums;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClockNestsApp.MVVM.ViewModels.AccountViewModels
{
    public class RegionViewModel : INotifyPropertyChanged
    {
        private const string RegionKey = "clocknestregion";

        private RegionType _region;
        private bool _isLoadingSuccessful;
        public RegionViewModel()
        {
            _region = (RegionType)Preferences.Default.Get(RegionKey, (int)RegionType.India);
        }

        public string CurrentRegionText => _region switch
        {
            RegionType.UnitedKingdom => "U.K",
            RegionType.UnitedStatesOfAmerica => "U.S.A",
            _ => "India"
        };

        public string CurrentRegionTextDisplay => "Current region: " + CurrentRegionText;
        public RegionType Region => _region;
        public bool IsIndia => _region == RegionType.India;
        public bool IsUk => _region == RegionType.UnitedKingdom;
        public bool IsUs => _region == RegionType.UnitedStatesOfAmerica;
        public bool IsLoadingSuccessful
        {
            get => _isLoadingSuccessful;
            set
            {
                _isLoadingSuccessful = value;
                OnPropertyChanged();
            }
        }

        public void SetRegion(RegionType region)
        {
            _region = region;
            Preferences.Default.Set(RegionKey, (int)region);
            OnPropertyChanged(nameof(CurrentRegionText));
            OnPropertyChanged(nameof(CurrentRegionTextDisplay));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
