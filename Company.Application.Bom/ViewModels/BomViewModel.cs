using Company.Core.Models;
using Prism.Regions;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Company.Application.Bom.ViewModels
{
    public class BomViewModel:ReactiveObject
    {
        public ICommand NavigatonToViewCommand  { get; set; }
        public ICommand LoadedCommand {  get; set; }

        private IRegionManager RegionManager { get; set; }
        public BomViewModel(IRegionManager regionManager)
        {
            RegionManager = regionManager;
            NavigatonToViewCommand = ReactiveCommand.Create<string>(OnNavigatonToViewCommand);
            LoadedCommand = ReactiveCommand.Create(OnLoadedCommand);
        }

        private void OnLoadedCommand()
        {
            RegionManager.RequestNavigate(Names.BomRegion, Names.ElementEntityView);
        }

        private void OnNavigatonToViewCommand(string view)
        {
            RegionManager.RequestNavigate(Names.BomRegion, view);
        }
    }
}
