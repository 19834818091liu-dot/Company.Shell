using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.Share.Run;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Hardware.Light.Base;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using Company.Core.Models;
using static Company.Core.Models.CppStruct;
using System.Threading;
using Company.Core.Extensions;
using Company.Logger;
using Company.Core.Config;
using System.Diagnostics;

namespace Company.Application.Run.Strategies
{
    public abstract class ConnectorBase
    {
        /// <summary>
        /// 左右物料初检结果，也就是比较左右物料的尺寸
        /// </summary>
        protected ConcurrentDictionary<CameraType, PrepareResult> prepares;
        /// <summary>
        /// 左右物料元件值比对结果
        /// </summary>
        protected ConcurrentDictionary<CameraType, bool> measures;

        protected IHardwareManager HardwareManager { get; set; }
        public ISession Session { get; set; }
        public TaskParameter TaskParameter {  get; set; }
        public ISystemConfigManager SystemConfigManager { get; set; }
        public IPhotoManager PhotoManager { get; set; }
        public IBridgeManager BridgeManager { get; set; }
        public IControlCard ControlCard => HardwareManager.ControlCard;
        public ILight Light => HardwareManager.Light;
        public ICamera LeftCamera => HardwareManager.leftCamera;
        public ICamera RightCamera => HardwareManager.rightCamera;
        public ConnectorBase(TaskParameter taskParameter,IHardwareManager hardwareManager,ISystemConfigManager systemConfigManager, ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager)
        {
            TaskParameter = taskParameter;
            HardwareManager = hardwareManager;
            PhotoManager = photoManager;
            BridgeManager = bridgeManager;
            Session = session;
            SystemConfigManager = systemConfigManager;
            prepares = new ConcurrentDictionary<CameraType, PrepareResult>();
            measures = new ConcurrentDictionary<CameraType, bool>();
        }
        /// <summary>
        /// 贴胶准备线程
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task CreateGlue(CancellationToken cancellationToken)
        {
            return Task.Run(async () =>
            {
                TaskParameter.GlueWaiter.WaitOne();          //等待
                if (cancellationToken.IsCancellationRequested)
                    return;
                //移动轴到吸胶位
                var x = ControlCard.MoveAbsoluteAsync(AxisType.X轴, SystemConfigManager.XAxisParameter.吸胶位, cancellationToken);
                var y = ControlCard.MoveAbsoluteAsync(AxisType.Y轴, SystemConfigManager.YAxisParameter.吸胶位, cancellationToken);
                var z = ControlCard.MoveAbsoluteAsync(AxisType.剥刀轴, SystemConfigManager.KnifeAxisParameter.前进位, cancellationToken);
                await Task.WhenAll(x,y,z);
                //todo 打开真空阀
                await Task.Delay(1000);
                //移动XY轴走到贴胶位
                await ControlCard.MoveAbsoluteAsync(AxisType.X轴,SystemConfigManager.XAxisParameter.贴胶位,cancellationToken);
                await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, SystemConfigManager.YAxisParameter.贴胶位, cancellationToken);
                //todo 更新贴胶剩余数量

                //发出贴胶信号
                TaskParameter.GlueWaiter.Set();
            });
        }
        /// <summary>
        /// 比对左右物料的尺寸
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        protected Task CompareElementSize(CancellationToken cancellationToken)
        {

            return Task.Run(() => 
            { 
                while (!cancellationToken.IsCancellationRequested)
                { 
                    /// 判断左右物料是否已经检测完毕,检测完毕的话字典里就会有2个键值对
                    if(prepares.Count == 2)
                    {
                        bool sucess = true;
                        sucess &= prepares.TryGetValue(CameraType.left,out var leftResult);
                        sucess &= prepares.TryGetValue(CameraType.right,out var rightResult);
                        //如果成功代表提取到了各自的结果
                        if(sucess)
                        {
                            //比对的方法就是看左右元件间距是否相等，相等则为同一型号，这里不用的元件带口距不一样，有的是4mm，有的是8mm
                            int leftInterval = leftResult.GetElementInterval(SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter);
                            int rightInterval = rightResult.GetElementInterval(SystemConfigManager.CalibrationParameter.RightPixelToMillimeter);
                            if(leftInterval != rightInterval)
                            {
                                ProcessEntity processEntity = new ProcessEntity(0,"左右元件测量不一致");
                                TaskParameter.Add(processEntity);
                                processEntity.Abort();
                                TaskParameter.Cancel();
                            }
                        }
                    }
                    Thread.Sleep(10);
                }
            });
        }
        /// <summary>
        /// 左右物料元件值比对
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        protected Task CompareElementMeasure(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    /// 判断左右物料是否已经检测完毕,检测完毕的话字典里就会有2个键值对
                    if (measures.Count == 2)
                    {
                        bool sucess = true;
                        sucess &= measures.TryGetValue(CameraType.left, out var left);
                        sucess &= measures.TryGetValue(CameraType.right, out var right);
                        //如果成功代表提取到了各自的结果
                        if (sucess)
                        {
                           
                            if (!(left && right))
                            {
                                ProcessEntity processEntity = new ProcessEntity(0, "左右元件测量值不一致");
                                TaskParameter.Add(processEntity);
                                processEntity.Abort();
                                TaskParameter.Cancel();
                            }
                        }
                    }
                    Thread.Sleep(10);
                }
            });
        }
        /// <summary>
        /// 触发相机拍照，默认为无硬件
        /// </summary>
        /// <param name="camera"></param>
        /// <param name="cameraType"></param>
        protected void Trigger(ICamera camera,CameraType cameraType)
        {
            if(!SystemConfig.HasHardware)
            {
                camera.Load($"{Environment.CurrentDirectory}\\images\\bom\\{cameraType.ToString()}.bmp");
            }
            else
            {
                camera.Trigger();
            }
        }
    }
}
