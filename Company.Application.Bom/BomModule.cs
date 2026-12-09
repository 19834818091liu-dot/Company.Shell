using Company.Application.Bom.Service;
using Company.Application.Bom.Views;
using Company.Application.Share.Bom;
using Company.Core.Models;
using Prism.Ioc;
using Prism.Modularity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Bom
{
    [Module(ModuleName =Names.BomModule,OnDemand =true)]
    public class BomModule : IModule
    {
        public void OnInitialized(IContainerProvider containerProvider)
        {
           
        }

        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.RegisterSingleton<IDatabaseManager, DatabaseManager>();
            containerRegistry.RegisterForNavigation<BomView>();
            containerRegistry.RegisterForNavigation<BomEntityView>();
            containerRegistry.RegisterForNavigation<ElementEntityView>();
        }
    }
}
