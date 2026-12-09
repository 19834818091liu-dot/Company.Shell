using Company.Core.Config;
using Company.Core.Models;
using Company.Hardware.Briage.Base;
using Prism.Ioc;
using Prism.Modularity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

namespace Company.Hardware.BridgeEmulation
{
    [Module(ModuleName =Names.BridgeEmulationModule,OnDemand =true)]
    public class BridgeEmulationModule : IModule
    {
        public void OnInitialized(IContainerProvider containerProvider)
        {
            
        }

        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
           if(!SystemConfig.HasHardware)
            {
                containerRegistry.RegisterSingleton<IBridge, BridgeEmulation>();

            }
        }
    }
}
