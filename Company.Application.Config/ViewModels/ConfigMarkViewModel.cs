using Company.Application.Config.Services;
using Company.Application.Share.Config;
using DynamicData;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Company.Application.Config.ViewModels
{
    public class ConfigMarkViewModel:ReactiveObject
    {
        public ICommand LoadedCommand { get; set; }
        public ICommand FindMarkCommad { get; set; }
        public ICommand SaveCommand { get; set; }

        public CalibrationManager CalibrationManager { get; set; }
        public ConfigMarkViewModel(CalibrationManager calibrationManager)
        {
            CalibrationManager = calibrationManager;
            LoadedCommand = ReactiveCommand.CreateFromTask(OnLoadedCommand);
            FindMarkCommad = ReactiveCommand.CreateFromTask(OnFindMarkCommad);
            SaveCommand = ReactiveCommand.CreateFromTask(OnSaveCommand);

        }

        private async Task OnSaveCommand()
        {
            await CalibrationManager.SaveCppParameterAsync(); 
        }

        private async Task OnFindMarkCommad()
        {
            await CalibrationManager.FindMarkAsync();
        }

        private async Task OnLoadedCommand()
        {
            await CalibrationManager.LoadCppParameterAsync();
        }
    }
}
