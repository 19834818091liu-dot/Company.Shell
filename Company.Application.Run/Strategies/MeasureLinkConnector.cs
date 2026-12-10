using Company.Algorithm.Unwrapper;
using Company.Application.Run.Services;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.Share.Run;
using Company.Core.Config;
using Company.Core.Extensions;
using Company.Core.Models;
using Company.DataBase.Base.Models;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Logger;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Run.Strategies
{
    public class MeasureLinkConnector :ConnectorBase, IConnector
    {
        private readonly object CanMoveXY = new object();
        public MeasureLinkConnector(TaskParameter taskParameter, IHardwareManager hardwareManager, ISystemConfigManager systemConfigManager, ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager)
           : base(taskParameter, hardwareManager, systemConfigManager, session, photoManager, bridgeManager)
        {

        }
        public async Task<RunResult> RunAsync()
        {
            RunResult result = new RunResult();
            /* 业务流程：
            * 左右进料后，先测量值
            * 然后判断两边的值是否相同，
            * 如果相同，各自计算剪切位距离，
            * 切刀剪切整齐后，各自走到贴胶位
            * 最后进行贴胶
            * (进料→测值→比较→切料→贴胶)
            */
            var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
            var piexls = SystemConfigManager.SoftwareConfig.FeedingPixels;               //获取进料像素阈值
            //比对左右物料型号
            await Task.Factory.StartNew(() => CompareElementSize(TaskParameter.mainCancellationTokenSource.Token));   //左右物料尺寸比对线程
            await Task.Factory.StartNew(() => CompareElementMeasure(TaskParameter.mainCancellationTokenSource.Token));   //左右物料元件值比对线程
            var leftFeedingTask = Feeding(CameraType.left,result,TaskParameter.mainCancellationTokenSource.Token);  //左进料线程
            var rightFeedingTask = Feeding(CameraType.right,result, TaskParameter.mainCancellationTokenSource.Token);   //右进料线程
            await Task.WhenAll(leftFeedingTask, rightFeedingTask);

            var leftCutmm = leftFeedingTask.Result;
            var rightCutmm = rightFeedingTask.Result;
            ProcessEntity process = new ProcessEntity(1000 * 30, "计算切料距离");
            TaskParameter.Add(process);
            leftCutmm = SystemConfigManager.CalibrationParameter.LeftCutmm + SystemConfigManager.CalibrationParameter.LeftCutOffsetmm;
            rightCutmm = SystemConfigManager.CalibrationParameter.RightCutmm + SystemConfigManager.CalibrationParameter.RightCutOffsetmm;
            var leftCutTask = ControlCard.MoveAbsoluteAsync(AxisType.左棘轮轴, (float)leftCutmm, TaskParameter.mainCancellationTokenSource.Token);
            var rightCutTask = ControlCard.MoveAbsoluteAsync(AxisType.右棘轮轴, (float)rightCutmm, TaskParameter.mainCancellationTokenSource.Token);
            await Task.WhenAll(leftCutTask, rightCutTask);
            await ControlCard.MoveAbsoluteAsync(AxisType.主轴, SystemConfigManager.MainAxisParameter.切刀位, TaskParameter.mainCancellationTokenSource.Token);
            process.Complete("切料已完成");
            process = new ProcessEntity(1000 * 30, $"移动物料到接料位");
            TaskParameter.Add(process);//就应该在这里先添加到observablecollection集合当中在UI显示，因为后续的任务是一个耗时操作，等待之后显示新的content到UI
            var leftTapeTask = ControlCard.MoveAbsoluteAsync(AxisType.左棘轮轴, SystemConfigManager.CalibrationParameter.LeftLinkPosition, TaskParameter.mainCancellationTokenSource.Token);//接料位
            var rightTapeTask = ControlCard.MoveAbsoluteAsync(AxisType.右棘轮轴, SystemConfigManager.CalibrationParameter.RightLinkPosition, TaskParameter.mainCancellationTokenSource.Token);//接料位
            await Task.WhenAll(leftTapeTask, rightTapeTask);     //这里是移动到接料位
            process.Complete("物料已到接料位");

            //贴胶线程同步判断
            if (!TaskParameter.mainCancellationTokenSource.IsCancellationRequested)
            {
                var r = TaskParameter.LinkWaiter.WaitOne(3000);       //如果3s内没有收到贴胶信号就失败
                if (!r)
                {
                    TaskParameter.Cancel();
                    return result;
                }
            }
            if (TaskParameter.mainCancellationTokenSource.IsCancellationRequested)
                return result;
            //接料阶段
            process = new ProcessEntity(1000 * 30, "开始接料");
            TaskParameter.Add(process);
            await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, SystemConfigManager.YAxisParameter.等待位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.X轴, SystemConfigManager.XAxisParameter.校正位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.主轴, SystemConfigManager.MainAxisParameter.取带位, TaskParameter.mainCancellationTokenSource.Token);

            await ControlCard.MoveAbsoluteAsync(AxisType.轨道轴, SystemConfigManager.TrackAxisParameter.取料位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, SystemConfigManager.YAxisParameter.贴胶位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.X轴, SystemConfigManager.XAxisParameter.贴胶位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.主轴, SystemConfigManager.MainAxisParameter.压带位, TaskParameter.mainCancellationTokenSource.Token);
            process.Complete("接料完成");
            return result;
        }
        /// <summary>
        /// 进料线程
        /// </summary>
        /// <param name="cameraType"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        private Task<double> Feeding(CameraType cameraType,RunResult runResult ,CancellationToken token)
        {
            return Task.Factory.StartNew(() =>
            {
                var result = 0d;
                var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
                var pixels = SystemConfigManager.SoftwareConfig.FeedingPixels;           //获取进料像素阈值
                //如果是左相机
                var camera = LeftCamera;
                var axis = AxisType.左棘轮轴;
                var parameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TaskParameter.TapeWidth];
                var pixelmm = SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                var cppMatrix = SystemConfigManager.CalibrationParameter.LeftMatrix;
                if (cameraType == CameraType.right)
                {
                    camera = RightCamera;
                    axis = AxisType.右棘轮轴;
                    parameter = SystemConfigManager.CalibrationParameter.RightCameraParameter[TaskParameter.TapeWidth];
                    pixelmm = SystemConfigManager.CalibrationParameter.RightPixelToMillimeter;
                    cppMatrix = SystemConfigManager.CalibrationParameter.RightMatrix;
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
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);
                double distance = 0;
                if (prepare.HasElement())
                    distance = (prepare.Element1.GetCenter().Y - parameter.Mark.Y) * pixelmm;//得到向前走的距离mm
                else
                    distance = (prepare.Circle1.Y - parameter.Mark.Y) * pixelmm;//得到向前走的距离mm
                ControlCard.MoveRelative(axis, (float)distance);//物料走到MARK点
                Trigger(camera, cameraType);
                //再次检测
                prepare = CppMethod.Prepare(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, pixelmm, (int)cameraType);
                prepares.TryAdd(cameraType, prepare);  //将最终检测到的结果添加到字典中
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);  //再次拍照确认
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
                                result = (emptyResult.GetCenter().Y - parameter.Mark.Y) * pixelmm;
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

                //物料已经达到测量位置，下一步进行元件测值，左边的物料先到达，就控制X Y Z轴把探针移动到左边的物料上面去测量，右边的先到达就移动到右边
                lock(CanMoveXY)
                {
                    var element = CppMethod.FindElement(camera.ImageU8C1, LeftCamera.ImageU8C3, cppSetting, parameter, prepare.Element1, (int)cameraType);
                    PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);
                     ControlCard.MoveToZero(AxisType.Z轴);   //Z轴先复位，避免撞轴
                    var cppPoint = CppMethod.FindMove(cppMatrix, element.InnerBox.GetCenter());
                    if (cppPoint.X >= 0 && cppPoint.X <= SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.X轴])
                    {
                        var process1 = new ProcessEntity(3000, "移动X轴到元件中心点");
                        TaskParameter.Add(process1);
                        ControlCard.MoveAbsolute(AxisType.X轴, (float)cppPoint.X, TaskParameter.mainCancellationTokenSource.Token);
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
                        ControlCard.MoveAbsolute(AxisType.Y轴, (float)cppPoint.Y, TaskParameter.mainCancellationTokenSource.Token);
                        process1.Complete("Y轴到达元件中心位置");
                    }
                    else
                    {
                        Session.MessageBox("Y轴超限位", System.Windows.MessageBoxButton.OK);
                        return result;
                    }
                    //到达指定元件中心之后开始测量元件值,这里并不知道测的是左边还是右边
                    bool sucess = false;
                    BomEntity bom = new BomEntity();
                    bom.Model = TaskParameter.BomEntity.Model;
                    bom.Name = TaskParameter.BomEntity.Name;
                    bom.Precision = TaskParameter.BomEntity.Precision;
                    bom.UpLimit = TaskParameter.BomEntity.UpLimit;
                    bom.DownLimit = TaskParameter.BomEntity.DownLimit;
                    bom.StandardValue = TaskParameter.BomEntity.StandardValue;
                    ProcessEntity process = new ProcessEntity(3000, "开始测量元件值");
                    TaskParameter.Add(process);
                    int maxMeasureTime = 0;      //探针检测次数
                    while (!sucess && !TaskParameter.mainCancellationTokenSource.IsCancellationRequested && maxMeasureTime++ < SystemConfigManager.SoftwareConfig.MaxMeasureTimes)
                    {
                        float ZAxisDeep = TaskParameter.BomEntity.Child.Deep;
                        ControlCard.MoveAbsolute(AxisType.Z轴, ZAxisDeep, TaskParameter.mainCancellationTokenSource.Token);
                        float elementWidth = (float)(element.InnerBox.Width * SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter);    //元件宽度，为了计算探针轴应该打开的宽度
                        ControlCard.MoveAbsolute(AxisType.探针轴, elementWidth, TaskParameter.mainCancellationTokenSource.Token);
                        int maxDescendTime = 0;
                        while (!sucess && !TaskParameter.mainCancellationTokenSource.IsCancellationRequested && maxDescendTime++ < SystemConfigManager.SoftwareConfig.MaxDescendTimes)
                        {
                            double measuerValue = BridgeManager.Trigger(TaskParameter.BomEntity);
                            if (measuerValue >= TaskParameter.BomEntity.DownLimit && measuerValue <= TaskParameter.BomEntity.UpLimit)
                            {
                                bom.StandardValue = measuerValue;
                                bom.Result = "PASS";
                                sucess = true;
                            }
                            else
                            {
                                ZAxisDeep += 0.1f;

                                ControlCard.MoveAbsolute(AxisType.Z轴, ZAxisDeep, TaskParameter.mainCancellationTokenSource.Token);
                            }
                        }
                        ///开始第二个元件的测量,首先是回零
                        ControlCard.MoveToZero(AxisType.Z轴, TaskParameter.mainCancellationTokenSource.Token);
                        if (prepares.TryGetValue(cameraType, out PrepareResult elements))
                        {
                            var d = (elements.Element2.Y - elements.Element1.Y) * SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                            ControlCard.MoveRelative(AxisType.左棘轮轴, (float)d, TaskParameter.mainCancellationTokenSource.Token);
                        }
                    }
                    if (sucess)
                    {
                        process.Complete($"{cameraType}元件测量成功，测量值为{bom.StandardValue}");
                    }
                    else
                    {
                        process.Abort("元件测量失败");
                        bom.Result = "NG";
                    }
                    measures.TryAdd(cameraType, sucess);
                    if (cameraType == CameraType.left)
                    {
                        runResult.LeftMeasureResult = bom;
                    }
                    else
                    {
                        runResult.RightMeasureResult = bom;
                    }
                    return result;
                }
            });
        }
    }
}
