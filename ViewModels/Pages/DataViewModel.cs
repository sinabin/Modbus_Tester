using Wpf.Ui.Abstractions.Controls;

namespace ModbusTester.ViewModels.Pages
{
    public partial class DataViewModel : ObservableObject, INavigationAware
    {
        private bool _isInitialized = false;

        public Task OnNavigatedToAsync()
        {
            if (!_isInitialized)
                InitializeViewModel();

            return Task.CompletedTask;
        }

        public Task OnNavigatedFromAsync() => Task.CompletedTask;

        private void InitializeViewModel()
        {
            // TODO: Modbus 관련 데이터 초기화 로직 구현
            _isInitialized = true;
        }
    }
}
