using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Hardware.Light.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Init
{
    /// <summary>
    /// 硬件加载及管理类接口
    /// </summary>
    public interface IHardwareManager
    {
        ICamera leftCamera { get; }
        ICamera rightCamera { get; }
        IControlCard ControlCard { get;}
        ILight Light { get; }
        bool Initialized { get; set; }

        Task<InitResult> InitAsync();

    }
}
