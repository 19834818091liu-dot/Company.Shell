using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.Share.Run;
using Company.Core.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Run.Strategies
{
    /// <summary>
    /// 策略工厂
    /// </summary>

     class ConnectorFactory : IConnectorFactory
    {
      public IConnector CreateConnector(
        TaskParameter taskParameter,
        IHardwareManager hardwareManager,
        ISystemConfigManager systemConfigManager,
        ISession session,
        IPhotoManager photoManager,
        IBridgeManager bridgeManager)
        {
            IConnector connector = null;
            switch(taskParameter.RunMode)
            {
                 case RunMode.默认接料:
                      connector = new OnlyLinkConnector(taskParameter,hardwareManager,systemConfigManager,session,photoManager,bridgeManager);
                    break;
                    case RunMode.测量接料:
                      connector = new MeasureLinkConnector(taskParameter,hardwareManager,systemConfigManager,session, photoManager, bridgeManager);
                    break;
                    case RunMode.元件测量:
                      connector = new OnlyMeasureConnector(taskParameter,hardwareManager,systemConfigManager,session, photoManager, bridgeManager);
                    break;
                    case RunMode.丝印检测:
                      connector = new SilkConnector(taskParameter,hardwareManager,systemConfigManager,session, photoManager, bridgeManager);
                    break;
                default:
                    break;
            }
            return connector;
        }
    }
}
