using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Hardware.Briage.Base
{
    /// <summary>
    /// 电桥接口
    /// </summary>
    public interface IBridge
    {
        bool Initialized {  get; }
        bool Connected { get; }
        string Message {  get; }
        string Value { get; }
        IObservable<string> MessageObservable { get; }

        string Trigger(int elementType = 0,int range = 0);

        bool Init(BridgeConfig bridgeConfig);
        void Close();
    }
}
