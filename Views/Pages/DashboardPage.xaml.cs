using System.Windows.Controls;
using ModbusTester.Models;
using ModbusTester.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace ModbusTester.Views.Pages
{
    public partial class DashboardPage : INavigableView<DashboardViewModel>
    {
        public DashboardViewModel ViewModel { get; }

        public DashboardPage(DashboardViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = this;

            InitializeComponent();
        }

        private async void DataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            // Only process if the edit is being committed (not cancelled)
            if (e.EditAction == DataGridEditAction.Commit)
            {
                // Get the edited signal
                var signal = e.Row.Item as ModbusSignal;
                if (signal != null)
                {
                    // Delay to ensure the binding has updated the property
                    await Task.Delay(100);

                    // Save the changes to database
                    await ViewModel.SaveSignalChangesAsync(signal);
                }
            }
        }
    }
}
