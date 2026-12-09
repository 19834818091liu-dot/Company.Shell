using Company.Hardware.Light.Base;
using Company.Logger;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Company.Hardware.LightEmulation
{
    public class LightEmulation :ReactiveObject, ILight
    {
        private SerialPort serialPort;
        private readonly object _lock = new object();
        private AutoResetEvent autoResetEvent = new AutoResetEvent(false);
        private LightConfig LightConfig;
        [Reactive]
        public string Message { get ; set ; }
        [Reactive]
        public bool Initialized { get; set; }
        [Reactive]
        public bool Connected { get; set; }

        public IObservable<string> MessageObservable { get; set; }

        public LightEmulation()
        {
            MessageObservable = this.WhenAnyValue(p => p.Message);
        }
        public void Close()
        {
            serialPort.Close();
        }

        public void CloseAll(byte value)
        {
            SetValue(LightDirection.LeftUp,value);
            SetValue(LightDirection.RightUp, value);
            SetValue(LightDirection.LeftDown, value);
            SetValue(LightDirection.RightDown, value);
        }

        public bool Init(LightConfig lightConfig)
        {
            LightConfig = lightConfig;
            try
            {
                if (Initialized)
                {
                    return true;
                }
                if (serialPort == null)
                {
#if DEBUG
                    Initialized = true;
                    Connected = true;
                    return true;
#endif
                    serialPort = new SerialPort(lightConfig.portName,lightConfig.baudRate);
                    serialPort.Open();
                    serialPort.DataReceived += SerialPort_DataReceived;
                    Initialized = true;
                    Connected = true;
                    logs.LogInfo("光源已连接");
                   
                }
                return true;
            }
            catch (Exception EX)
            {

                logs.LogError(EX);
                return false;
            }
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                byte[] buffer = new byte[serialPort.BytesToRead];
                serialPort.Read(buffer, 0, buffer.Length);
                autoResetEvent.Set();            //通知发送线程，数据已经接收
            }
            catch (Exception ex)
            {

                logs.LogError(ex);
            }
        }

        public void OpenAll(byte value = 255)
        {
            SetValue(LightDirection.LeftUp, value);
            SetValue(LightDirection.RightUp, value);
            SetValue(LightDirection.LeftDown, value);
            SetValue(LightDirection.RightDown, value);
        }

        public bool TurnOff(LightDirection lightDirection, byte value = 0)
        {
            return SetValue(lightDirection, value);
        }

        public bool TurnOn(LightDirection lightDirection, byte value = 127)
        {
            return SetValue(lightDirection, value);
        }
        private bool SetValue(LightDirection lightDirection,byte value)
        {
            logs.LogInfo($"设置光源{lightDirection.ToString()}={value}");
            string direct = string.Empty;
            switch (lightDirection)
            {
                case LightDirection.LeftUp:
                    direct = "SA";
                    break;
                case LightDirection.RightUp:
                    direct = "SB";
                    break;
                case LightDirection.LeftDown:
                    direct = "SC";
                    break;
                case LightDirection.RightDown:
                    direct = "SD";
                    break;
                default:
                    break;
            }
            string lightValue = value.ToString("D4");
            string command = $"{direct}{lightValue}#";
            return Send(command);
        }

        private bool Send(string command)
        {
#if DEBUG
            return true;

#endif
            try
            {
                lock(_lock)
                {
                    serialPort.Write(command);
                    var result = autoResetEvent.WaitOne(5000);   //等待接收线程通知接收成功
                    if(!result)
                    {
                        logs.LogError("串口写入超时");
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {

                logs.LogError(ex);
                return false;
            }
        }
    }
}
