using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Collections;

namespace ClockNestsApp.MVVM.ViewModels.TimeRegisterViewModels
{
    public class TimeRegisterRecordViewModel : INotifyPropertyChanged
    {
        private bool _isLoading;
        private bool _isLoadingSuccessful;
        private bool _isUpdatingStart;
        private bool _isUpdatingEnd;
        private IEnumerable? _workRecords;

        public IEnumerable? WorkRecords
        {
            get => _workRecords;
            set
            {
                _workRecords = value;
                OnPropertyChanged();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public bool IsLoadingSuccessful
        {
            get => _isLoadingSuccessful;
            set
            {
                _isLoadingSuccessful = value;
                OnPropertyChanged();
            }
        }

        public bool IsUpdatingStart
        {
            get => _isUpdatingStart;
            set
            {
                _isUpdatingStart = value;
                OnPropertyChanged();
            }
        }

        public bool IsUpdatingEnd
        {
            get => _isUpdatingEnd;
            set
            {
                _isUpdatingEnd = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public virtual void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}