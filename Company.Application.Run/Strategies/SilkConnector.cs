using Company.Application.Run.Services;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.Share.Run;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Run.Strategies
{
    public class SilkConnector :ConnectorBase, IConnector
    {
        public SilkConnector(TaskParameter taskParameter, IHardwareManager hardwareManager, ISystemConfigManager systemConfigManager, ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager)
           : base(taskParameter, hardwareManager, systemConfigManager, session, photoManager, bridgeManager)
        {

        }
        public Task<RunResult> RunAsync()
        {
            throw new NotImplementedException();
        }
    }
}
