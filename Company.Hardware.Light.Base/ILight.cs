using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Hardware.Light.Base
{
    public interface ILight
    {
        string Message { get; set; }
        bool Initialized { get; set; }

        bool Connected { get; set; }

        IObservable<string> MessageObservable { get; }
        bool Init(LightConfig lightConfig);
        void Close();

        void CloseAll(byte value);

        bool TurnOff(LightDirection lightDirection, byte value = 0);

        bool TurnOn(LightDirection lightDirection, byte value = 127);
        void OpenAll(byte value = 255);
    }
}
