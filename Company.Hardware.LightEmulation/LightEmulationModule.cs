using Company.Application.Initialize.Services;
using Company.Application.Share.Config;
using Company.Core.Config;
using Company.Core.Models;
using Company.Hardware.Light.Base;
using Prism.Ioc;
using Prism.Modularity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Hardware.LightEmulation
{
    [Module(ModuleName =Names.LightEmulationModule,OnDemand =true)]
    public class LightEmulationModule : IModule
    {
        public void OnInitialized(IContainerProvider containerProvider)
        {
            
        }

        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            if(!SystemConfig.HasHardware)
            {
                containerRegistry.Register<ILight, LightEmulation>();
            }
        }
    }
}
