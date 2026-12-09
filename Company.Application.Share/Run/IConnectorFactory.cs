using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Run
{
    public interface IConnectorFactory
    {
        /// <summary>
        /// 创建运行策略
        /// </summary>
        /// <param name="taskParameter"></param>
        /// <param name="hardwareManager"></param>
        /// <param name="systemConfigManager"></param>
        /// <param name="session"></param>
        /// <returns></returns>
        IConnector CreateConnector(TaskParameter taskParameter,IHardwareManager hardwareManager,ISystemConfigManager systemConfigManager,ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager);
    }
}
