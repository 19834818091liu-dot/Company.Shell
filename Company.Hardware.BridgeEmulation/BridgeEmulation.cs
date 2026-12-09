using Company.Hardware.Briage.Base;
using Company.Logger;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Hardware.BridgeEmulation
{
    public class BridgeEmulation : IBridge
    {
        public bool Initialized {  get; set; }

        public bool Connected {  get; set; }

        public string Message { get; set; }

        public string Value { get; set; }

        public IObservable<string> MessageObservable { get; set; }

        public void Close()
        {
            logs.LogInfo("关闭电桥模块");
        }

        public bool Init(BridgeConfig bridgeConfig)
        {
            Initialized = true;
            Connected = true;
            return true;
        }

        public string Trigger(int elementType = 0, int range = 0)
        {
            return string.Empty;
        }
    }
}
