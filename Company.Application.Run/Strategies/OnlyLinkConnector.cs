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

namespace Company.Application.Run.Strategies
{
    public class OnlyLinkConnector : ConnectorBase, IConnector
    {
        public OnlyLinkConnector(TaskParameter taskParameter, IHardwareManager hardwareManager, ISystemConfigManager systemConfigManager, ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager)
            : base(taskParameter, hardwareManager, systemConfigManager, session, photoManager, bridgeManager)
        {

        }
        public async Task<RunResult> RunAsync()
        {
            /*  默认接料流程：
         *  左右棘轮要上使能，感应进料口是否有料，如果有料，则一直进料
         *  分别创建左进料任务和右进料任务,还要比较两边的物料是否同一型号
         *  然后创建准备贴胶任务
         *  然后计算左右物料到达切刀点位，到位之后，再切料
         *  然后驱动左右棘轮到达贴胶位，到位之后，就贴胶
         *  然后结束工作
         *  (进料→比较→切料→贴胶)
         */
            RunResult result = new RunResult();
            var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
            var piexls = SystemConfigManager.SoftwareConfig.FeedingPixels;               //获取进料像素阈值
            //比对左右物料型号
            await Task.Factory.StartNew(() => CompareElementSize(TaskParameter.mainCancellationTokenSource.Token));   //左右物料比对线程
            var leftFeedingTask = Feeding(CameraType.left, TaskParameter.mainCancellationTokenSource.Token);  //左进料线程
            var rightFeedingTask = Feeding(CameraType.right, TaskParameter.mainCancellationTokenSource.Token);   //右进料线程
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
        private  Task<double> Feeding(CameraType cameraType, CancellationToken token)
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
                if(cameraType == CameraType.right)
                {
                    camera = RightCamera;
                    axis = AxisType.右棘轮轴;
                    parameter = SystemConfigManager.CalibrationParameter.RightCameraParameter[TaskParameter.TapeWidth];
                    pixelmm = SystemConfigManager.CalibrationParameter.RightPixelToMillimeter;
                }
                //只要没有料就一直等待进料
                while(!token.IsCancellationRequested)
                {
                    if (cameraType == CameraType.left && ControlCard.IOEntity.IN0)
                        break;
                    if (cameraType == CameraType.right && ControlCard.IOEntity.IN1)
                        break;
                    if (!SystemConfig.HasHardware)
                        break;
                    Thread.Sleep(100);
                }
                if(token.IsCancellationRequested)
                {
                    return result;    //如果取消了任务，则直接返回         
                }
                ControlCard.MoveRelativeAsync(axis,10000);
                ProcessEntity processEntity = new ProcessEntity(1000 * 30, $"{axis.ToString()}进料中");
                TaskParameter.Add(processEntity);
                //判断进料
                while (!token.IsCancellationRequested)
                {
                    Trigger(camera, cameraType);
                    var pixel = CppMethod.FindStop(camera.ImageU8C1,camera.ImageU8C3,cppSetting, parameter,(int)cameraType);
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
                var prepare = CppMethod.Prepare(camera.ImageU8C1,camera.ImageU8C3,cppSetting,parameter,pixelmm,(int)cameraType);  //
                PhotoManager.ShowImageU8C3(camera.ImageU8C3,cameraType);     //拍照显示到UI界面
                double distance = 0;
                if(prepare.HasElement())
                {
                    distance = (prepare.Element1.GetCenter().Y - parameter.Mark.Y) * pixelmm;
                }
                else
                {
                    distance = (prepare.Circle1.Y- parameter.Mark.Y)*pixelmm;
                }
                ControlCard.MoveRelativeAsync(axis, (float)distance);    //物料移动到Mark点
                Trigger(camera,cameraType);
                //再次检测
                prepare = CppMethod.Prepare(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, pixelmm, (int)cameraType);
                prepares.TryAdd(cameraType,prepare);  //将最终检测到的结果添加到字典中
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);  //再次拍照确认
                //是否开启检空
                if(TaskParameter.IsCheckEmpty)
                {
                    //方孔检空
                    if(prepare.IsRect == 1)
                    {
                        while(!token.IsCancellationRequested)
                        {
                            var emptyResult = CppMethod.FindEmptyRect(camera.ImageU8C1, camera.ImageU8C3, cppSetting, parameter, prepare.Element1, (int)cameraType);
                            //大于0表示找到有料的孔
                            if(emptyResult.Result > 0)
                            {
                                result = (emptyResult.GetCenter().Y - parameter.Mark.Y) * pixelmm;
                                break;
                            }
                            //没有找到有料的孔的话移动的距离就是元件2的Y减去元件1的Y
                            else
                            {
                                double step = (emptyResult.Element2.Y - emptyResult.Element1.Y) * pixelmm;
                                ControlCard.MoveRelative(axis,(float)step);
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
