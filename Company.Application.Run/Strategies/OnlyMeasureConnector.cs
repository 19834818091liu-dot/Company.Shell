using Company.Algorithm.Unwrapper;
using Company.Application.Run.Services;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.Share.Run;
using Company.Core.Config;
using Company.Core.Extensions;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Logger;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Run.Strategies
{
    public class OnlyMeasureConnector : ConnectorBase, IConnector
    {
        public OnlyMeasureConnector(TaskParameter taskParameter, IHardwareManager hardwareManager, ISystemConfigManager systemConfigManager, ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager)
           : base(taskParameter, hardwareManager, systemConfigManager, session, photoManager, bridgeManager)
        {

        }
      
        public async Task<RunResult> RunAsync()
        {
            RunResult result = new RunResult();
            /*  只测元件的流程：
             *  左棘轮进料，分析，测量，返回结果，该策略下不需要元件值结果比对，所以只对左物料带元件进行测量
             *  会用到电桥：一种测量电容或电阻的电子设备
             */
            var cameraType = CameraType.left;
            var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
            var piexls = SystemConfigManager.SoftwareConfig.FeedingPixels;
            var parameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TaskParameter.TapeWidth];

            var cppRect = await Feeding(cameraType,TaskParameter.mainCancellationTokenSource.Token);
            var element =  CppMethod.FindElement(LeftCamera.ImageU8C1,LeftCamera.ImageU8C3,cppSetting,parameter,cppRect,(int)cameraType);
            PhotoManager.ShowImageU8C3(LeftCamera.ImageU8C3,cameraType);
            await ControlCard.MoveToZeroAsync(AxisType.Z轴);   //Z轴先复位，避免撞轴
            var cppPoint = CppMethod.FindMove(SystemConfigManager.CalibrationParameter.LeftMatrix,element.InnerBox.GetCenter());
            if(cppPoint.X >= 0 && cppPoint.X <= SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.X轴])
            {
                var process1 = new ProcessEntity(3000,"移动X轴到元件中心点");
                TaskParameter.Add(process1);
                await ControlCard.MoveAbsoluteAsync(AxisType.X轴,(float)cppPoint.X,TaskParameter.mainCancellationTokenSource.Token);
                process1.Complete("X轴到达元件中心位置");
            }
            else
            {
                Session.MessageBox("X轴超限位", System.Windows.MessageBoxButton.OK);
                return result;
            }
            if (cppPoint.Y >= 0 && cppPoint.Y <= SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.Y轴])
            {
                var process1 = new ProcessEntity(3000, "移动Y轴到元件中心点");
                TaskParameter.Add(process1);
                await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, (float)cppPoint.Y, TaskParameter.mainCancellationTokenSource.Token);
                process1.Complete("Y轴到达元件中心位置");
            }
            else
            {
                Session.MessageBox("Y轴超限位", System.Windows.MessageBoxButton.OK);
                return result;
            }
            //到达指定元件中心之后开始测量元件值
            bool sucess = false;
            result.LeftMeasureResult = new DataBase.Base.Models.BomEntity();
            result.LeftMeasureResult.Model = TaskParameter.BomEntity.Model;
            result.LeftMeasureResult.Name = TaskParameter.BomEntity.Name;
            result.LeftMeasureResult.Precision = TaskParameter.BomEntity.Precision;
            result.LeftMeasureResult.UpLimit = TaskParameter.BomEntity.UpLimit;
            result.LeftMeasureResult.DownLimit = TaskParameter.BomEntity.DownLimit;
            result.LeftMeasureResult.StandardValue = TaskParameter.BomEntity.StandardValue;
            ProcessEntity process = new ProcessEntity(3000, "开始测量元件值");
            TaskParameter.Add(process);
            int maxMeasureTime = 0;      //探针检测次数
            while(!sucess && !TaskParameter.mainCancellationTokenSource.IsCancellationRequested && maxMeasureTime++ < SystemConfigManager.SoftwareConfig.MaxMeasureTimes)
            {
                float ZAxisDeep = TaskParameter.BomEntity.Child.Deep;
                await ControlCard.MoveAbsoluteAsync(AxisType.Z轴,ZAxisDeep,TaskParameter.mainCancellationTokenSource.Token);
                float elementWidth = (float)(element.InnerBox.Width * SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter);    //元件宽度，为了计算探针轴应该打开的宽度
                await ControlCard.MoveAbsoluteAsync(AxisType.探针轴,elementWidth,TaskParameter.mainCancellationTokenSource.Token);
                int maxDescendTime = 0;
                while(!sucess && !TaskParameter.mainCancellationTokenSource.IsCancellationRequested && maxDescendTime++ < SystemConfigManager.SoftwareConfig.MaxDescendTimes)
                {
                    double measuerValue = BridgeManager.Trigger(TaskParameter.BomEntity);
                    if(measuerValue >= TaskParameter.BomEntity.DownLimit && measuerValue <= TaskParameter.BomEntity.UpLimit)
                    {
                        result.LeftMeasureResult.StandardValue = measuerValue;
                        result.LeftMeasureResult.Result = "PASS";
                        sucess = true;
                    }
                    else
                    {
                        ZAxisDeep += 0.1f;
                      
                        await ControlCard.MoveAbsoluteAsync(AxisType.Z轴,ZAxisDeep,TaskParameter.mainCancellationTokenSource.Token);
                    }
                }
                ///开始第二个元件的测量,首先是回零
                await ControlCard.MoveToZeroAsync(AxisType.Z轴,TaskParameter.mainCancellationTokenSource.Token);
                if(prepares.TryGetValue(cameraType,out PrepareResult prepare))
                {
                    var d = (prepare.Element2.Y - prepare.Element1.Y) * SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                    await ControlCard.MoveRelativeAsync(AxisType.左棘轮轴, (float)d, TaskParameter.mainCancellationTokenSource.Token);
                }
            }
            if(sucess)
            {
                process.Complete($"元件测量成功，测量值为{result.LeftMeasureResult.StandardValue}");
            }
            else
            {
                process.Abort("元件测量失败");
                result.LeftMeasureResult.Result = "NG";
            }
            return result;
        }
        /// <summary>
        /// 进料线程
        /// </summary>
        /// <param name="cameraType"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        private Task<CppRectangle> Feeding(CameraType cameraType, CancellationToken token)
        {
            return Task.Factory.StartNew(() =>
            {
                var result = new CppRectangle();
                var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
                var pixels = SystemConfigManager.SoftwareConfig.FeedingPixels;           //获取进料像素阈值
                //如果是左相机
                var camera = LeftCamera;
                var axis = AxisType.左棘轮轴;
                var parameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TaskParameter.TapeWidth];
                var pixelmm = SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                if (cameraType == CameraType.right)
                {
                    camera = RightCamera;
                    axis = AxisType.右棘轮轴;
                    parameter = SystemConfigManager.CalibrationParameter.RightCameraParameter[TaskParameter.TapeWidth];
                    pixelmm = SystemConfigManager.CalibrationParameter.RightPixelToMillimeter;
                }
                //只要没有料就一直等待进料
                while (!token.IsCancellationRequested)
                {
                    if (cameraType == CameraType.left && ControlCard.IOEntity.IN0)
                        break;
                    if (cameraType == CameraType.right && ControlCard.IOEntity.IN1)
                        break;
                    if (!SystemConfig.HasHardware)
                        break;
                    Thread.Sleep(100);
                }
                if (token.IsCancellationRequested)
                {
                    return result;    //如果取消了任务，则直接返回         
                }
                ControlCard.MoveRelativeAsync(axis, 10000);
                ProcessEntity processEntity = new ProcessEntity(1000 * 30, $"{axis.ToString()}进料中");
                TaskParameter.Add(processEntity);
                //判断进料
                while (!token.IsCancellationRequested)
                {
                    Trigger(camera, cameraType);
                    var pixel = CppMethod.FindStop(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, (int)cameraType);
                    //如果像素值大于阈值10000， 则停止进料，也就是先通过moverelative走一个大概的距离，
                    //然后通过像素值判断是否到达了进料位置，如果没有达到，则继续走，直到达到位置为止
                    if (pixel > pixels)
                    {
                        logs.LogInfo($"{axis.ToString()}停止进料，识别像素{pixel},判定阈值{pixels}");
                        ControlCard.StopAxis(axis);
                        break;
                    }
                    Thread.Sleep(10);
                }
                processEntity.Complete($"{axis.ToString()}进料完成");

                //进料停止
                //→ ① 初检定位: 算元件离 MARK 多远 → 推到 MARK 点(视觉归零)
                //→ ② 精检: 再拍照分析,结果存入 prepares
                //→ ③ 检空(MARK 点处):
                // MARK 处元件有料 → 收工,result = 距离
                // MARK 处元件空 → 往前走一个元件间距 → 再检 → 直到找到有料元件
                //等左右物料走到对应的MARK点，接下来分析物料
                //分析元件和齿轮孔的位置，得到物料需要走的距离mm
                var prepare = CppMethod.Prepare(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, pixelmm, (int)cameraType);  
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);     //拍照显示到UI界面
                double distance = 0;
                if (prepare.HasElement())
                {
                    distance = (prepare.Element1.GetCenter().Y - parameter.Mark.Y) * pixelmm;
                }
                else
                {
                    distance = (prepare.Circle1.Y - parameter.Mark.Y) * pixelmm;
                }
                ControlCard.MoveRelativeAsync(axis, (float)distance);    //物料移动到Mark点
                Trigger(camera, cameraType);
                //再次检测
                prepare = CppMethod.Prepare(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, pixelmm, (int)cameraType);
                prepares.TryAdd(cameraType, prepare);  //将最终检测到的结果添加到字典中
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);  //再次拍照确认
                result = prepare.Element1;
                //是否开启检空
                if (TaskParameter.IsCheckEmpty)
                {
                    //方孔检空
                    if (prepare.IsRect == 1)
                    {
                        while (!token.IsCancellationRequested)
                        {
                            var emptyResult = CppMethod.FindEmptyRect(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, prepare.Element1, (int)cameraType);
                            //大于0表示找到有料的孔
                            if (emptyResult.Result > 0)
                            {
                                result = emptyResult.Element1;
                                break;
                            }
                            //没有找到有料的孔的话移动的距离就是元件2的Y减去元件1的Y
                            else
                            {
                                double step = (emptyResult.Element2.Y - emptyResult.Element1.Y) * pixelmm;
                                ControlCard.MoveRelative(axis, (float)step);
                                Trigger(camera, cameraType);
                                logs.LogInfo($"{axis.ToString()}向前走{step}mm");
                            }
                        }
                    }
                    else
                    {
                        //圆孔检空
                    }
                }

                return result;
            });
        }
    }
}
