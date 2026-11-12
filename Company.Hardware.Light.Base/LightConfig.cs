using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Hardware.Light.Base
{
    /// <summary>
    /// 光源参数
    /// </summary>
    public class LightConfig
    {
        public string portName { get; set; } = "COM9";
        public int baudRate { get; set; } = 9600;

        public byte Leftup { get; set; } = 127;

        public byte Rightup { get; set; } = 127;
        public byte Leftdown { get; set; } = 127;
        public byte Rightdown { get; set; } = 127;
       
    }
}
