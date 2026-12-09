using Company.Algorithm.Unwrapper;
using Company.Application.Run.Services;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.Share.Run;
using Company.Core.Config;
using Company.Core.Extensions;
using Company.Core.Helpers;
using Company.Core.Models;
using Company.DataBase.Base.Models;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Hardware.Light.Base;
using Company.Logger;
using ControlzEx.Standard;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Company.Application.Run.Strategies
{
    public class SilkConnector :ConnectorBase, IConnector
    {
        public SilkConnector(TaskParameter taskParameter, IHardwareManager hardwareManager, ISystemConfigManager systemConfigManager, ISession session,IPhotoManager photoManager,IBridgeManager bridgeManager)
           : base(taskParameter, hardwareManager, systemConfigManager, session, photoManager, bridgeManager)
        {

        }
        public async Task<RunResult> RunAsync()
        {
            RunResult runResult = new RunResult();
            //业务流程：
            //左右进料，判断尺寸对否，
            //左右物料分别进行丝印检测，丝印检测需要打开上光源,检测的是打印的字符
            //如果左右物料与模板中的丝印不匹配，中止接料
            //如果模板没有制作，则优先制作模板
            //如果左右物料的模板对比成功，则进入接料流程

            var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
            var piexls = SystemConfigManager.SoftwareConfig.FeedingPixels;           //获取进料像素阈值
            await Task.Factory.StartNew(() => CompareElementSize(TaskParameter.mainCancellationTokenSource.Token));
            await Task.Factory.StartNew(() => CompareElementMeasure(TaskParameter.mainCancellationTokenSource.Token));
            await Task.Factory.StartNew(() => CreateGlue(TaskParameter.mainCancellationTokenSource.Token));
            var leftFeedingTask = Feeding(CameraType.left, runResult, TaskParameter.mainCancellationTokenSource.Token);
            var rightFeedingTask = Feeding(CameraType.right, runResult, TaskParameter.mainCancellationTokenSource.Token);
            await Task.WhenAll(leftFeedingTask, rightFeedingTask);
            await Task.Delay(1000);

            //关闭下光源，打开上光源
            Light.TurnOff(LightDirection.LeftDown);
            Light.TurnOff(LightDirection.RightDown);
            Light.TurnOn(LightDirection.LeftUp);
            Light.TurnOn(LightDirection.RightUp);

            if(!SystemConfig.HasHardware)
            {
                LeftCamera.Load($"{Environment.CurrentDirectory}\\images\\silk\\left{TaskParameter.BomEntity.Name}.bmp");
                RightCamera.Load($"{Environment.CurrentDirectory}\\images\\silk\\right{TaskParameter.BomEntity.Name}.bmp");
            }
            else
            {
                LeftCamera.Trigger();
                RightCamera.Trigger();
            }

            await Task.Run(() =>
            {
                if (!FileHelper.TemplateExists(TaskParameter.BomEntity.Name))
                {
                    Session.MessageBox("丝印模板不存在，请定义模板", System.Windows.MessageBoxButton.OK);
                    TaskParameter.ShowTemplateRegion = Visibility.Visible;
                    TaskParameter.TemplateWaiter.WaitOne();  //等待模板线程完成
                    TaskParameter.ShowTemplateRegion = Visibility.Collapsed;

                }
            });
            //定义好模板之后，进行模板匹配，也就是丝印检测，检测的是打印的字符
            ProcessEntity process = new ProcessEntity(1000 * 30, "开始进行丝印检测，丝印检测中...");
            TaskParameter.Add(process);
            var fullname = FileHelper.GetTemplateFullName(TaskParameter.BomEntity.Name);
            var threshold = SystemConfigManager.SoftwareConfig.SilkThreshold;
            var leftSilkTask = Task.Run<bool>(() =>
            {
                var param = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TaskParameter.TapeWidth];
                var jpg = LeftCamera.ImageU8C3;
                var r = CppMethod.Silk(LeftCamera.ImageU8C1,jpg,cppSetting,param,fullname,threshold,(int)CameraType.left);
                PhotoManager.ShowImageU8C3(LeftCamera.ImageU8C3,CameraType.left);
                return r == 0;     //r为0就为true


            });
            var rightSilkTask = Task.Run<bool>(() =>
            {
                var param = SystemConfigManager.CalibrationParameter.RightCameraParameter[TaskParameter.TapeWidth];
                var jpg = RightCamera.ImageU8C3;
                var r = CppMethod.Silk(RightCamera.ImageU8C1, jpg, cppSetting, param, fullname, threshold, (int)CameraType.right);
                PhotoManager.ShowImageU8C3(RightCamera.ImageU8C3,CameraType.right);
                return r == 0;     //r为0就为true

            });
            await Task.WhenAll(leftSilkTask, rightSilkTask);
            if (leftSilkTask.Result && rightSilkTask.Result)
            {
                // 丝印检测通过
                process.Complete("丝印检测通过，开始进行接料");
            }
            else
            {
                process.Abort($"丝印检测失败,left={leftSilkTask.Result},right={rightSilkTask.Result}");
                TaskParameter.Cancel();
                Session.MessageBox($"丝印检测失败", System.Windows.MessageBoxButton.OK);
            }
            //进入接料流程
            //计算元件的剪贴位
            //左右两边各自计算，因此再次开启两个线程，同时计算

            Light.TurnOff(LightDirection.LeftUp);
            Light.TurnOff(LightDirection.RightUp);
            Light.TurnOn(LightDirection.LeftDown);
            Light.TurnOn(LightDirection.RightDown);

            if(!SystemConfig.HasHardware)
            {
                if(leftSilkTask.Result)
                {
                    // 处理左相机检测结果
                    LeftCamera.Load($"{Environment.CurrentDirectory}\\Images\\bom\\left.bmp");
                }
                if (rightSilkTask.Result)
                {
                    // 处理右相机检测结果
                    RightCamera.Load($"{Environment.CurrentDirectory}\\Images\\bom\\right.bmp");
                }
            }

            //计算左右物料剪切位
            process = new ProcessEntity(1000 * 30, "开始计算左右物料剪切位");
            TaskParameter.Add(process);
            double leftCutmm = 0;
            double rightCutmm = 0;
            var leftCutTask = Task.Run<bool>(() =>
            {
                var piexlmm = SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                var cameraParameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TaskParameter.TapeWidth];
                var success = prepares.TryGetValue(CameraType.left, out var prepare);
                if (success)
                {
                    leftCutmm = (prepare.Circle1.Y - cameraParameter.Mark.Y) * piexlmm;
                }
                return  success;
            });
            var rightCutTask = Task.Run<bool>(() =>
            {
                var piexlmm = SystemConfigManager.CalibrationParameter.RightPixelToMillimeter;
                var cameraParameter = SystemConfigManager.CalibrationParameter.RightCameraParameter[TaskParameter.TapeWidth];
                var success = prepares.TryGetValue(CameraType.right, out var prepare);
                if (success)
                {
                    rightCutmm = (prepare.Circle1.Y - cameraParameter.Mark.Y) * piexlmm;
                }
                return success;
            });
            await Task.WhenAll(leftCutTask, rightCutTask);
            process.Complete("左右物料剪切位计算完成");
            if(!leftCutTask.Result)
            {
                process = new ProcessEntity(0, "左物料剪切位计算失败");
                TaskParameter.Add(process);
                process.Abort();
                TaskParameter.Cancel();
            }
            if(!rightCutTask.Result)
            {
                process = new ProcessEntity(0, "右物料剪切位计算失败");
                TaskParameter.Add(process);
                process.Abort();
                TaskParameter.Cancel();
            }

             process = new ProcessEntity(1000 * 30, "计算切料距离");
            TaskParameter.Add(process);
            leftCutmm = SystemConfigManager.CalibrationParameter.LeftCutmm + SystemConfigManager.CalibrationParameter.LeftCutOffsetmm;
            rightCutmm = SystemConfigManager.CalibrationParameter.RightCutmm + SystemConfigManager.CalibrationParameter.RightCutOffsetmm;
            var leftCutMoveTask = ControlCard.MoveAbsoluteAsync(AxisType.左棘轮轴, (float)leftCutmm, TaskParameter.mainCancellationTokenSource.Token);
            var rightCutMoveTask = ControlCard.MoveAbsoluteAsync(AxisType.右棘轮轴, (float)rightCutmm, TaskParameter.mainCancellationTokenSource.Token);
            await Task.WhenAll(leftCutMoveTask, rightCutMoveTask);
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
                    return runResult;
                }
            }
            if (TaskParameter.mainCancellationTokenSource.IsCancellationRequested)
                return runResult;
            //接料阶段
            process = new ProcessEntity(1000 * 3, "开始接料");
            TaskParameter.Add(process);
            await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, SystemConfigManager.YAxisParameter.等待位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.X轴, SystemConfigManager.XAxisParameter.校正位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.主轴, SystemConfigManager.MainAxisParameter.取带位, TaskParameter.mainCancellationTokenSource.Token);

            await ControlCard.MoveAbsoluteAsync(AxisType.轨道轴, SystemConfigManager.TrackAxisParameter.取料位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, SystemConfigManager.YAxisParameter.贴胶位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.X轴, SystemConfigManager.XAxisParameter.贴胶位, TaskParameter.mainCancellationTokenSource.Token);
            await ControlCard.MoveAbsoluteAsync(AxisType.主轴, SystemConfigManager.MainAxisParameter.压带位, TaskParameter.mainCancellationTokenSource.Token);
            process.Complete("接料完成");
            return runResult;
        }

        public Task<double> Feeding(CameraType cameraType, RunResult runResult, CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(() =>
            {
                var result = 0d;
                var setting = SystemConfigManager.SoftwareConfig.CppSetting;
                var pixels = SystemConfigManager.SoftwareConfig.FeedingPixels;

                var camera = LeftCamera;
                var axis = AxisType.左棘轮轴;
                var param = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TaskParameter.TapeWidth];
                var pixelmm = SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                var cppMatrix = SystemConfigManager.CalibrationParameter.LeftMatrix;
                if (cameraType == CameraType.right)
                {
                    camera = RightCamera;
                    param = SystemConfigManager.CalibrationParameter.RightCameraParameter[TaskParameter.TapeWidth];
                    pixelmm = SystemConfigManager.CalibrationParameter.RightPixelToMillimeter;
                    axis = AxisType.右棘轮轴;
                    cppMatrix = SystemConfigManager.CalibrationParameter.RightMatrix;
                }

                //等待进料
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (cameraType == CameraType.left && ControlCard.IOEntity.IN0)
                        break;
                    if (cameraType == CameraType.right && ControlCard.IOEntity.IN1)
                        break;
                    TaskParameter.GlueWaiter.Set();//此处表示感应到进料，让贴胶线程继续工作
                    if (!SystemConfig.HasHardware)
                        break;
                    Thread.Sleep(10);
                }

                if (cancellationToken.IsCancellationRequested)
                    return result;

                ControlCard.MoveRelativeAsync(axis, 10000);
                ProcessEntity process = new ProcessEntity(1000 * 3, $"{axis.ToString()}进料中");
                TaskParameter.Add(process);

                //判断进料
                while (!cancellationToken.IsCancellationRequested)
                {
                    Trigger(camera, cameraType);

                    var pixel = CppMethod.FindStop(camera.ImageU8C1, camera.ImageU8C3, setting, param, (int)cameraType);
                    if (pixel > pixels)
                    {
                        PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);
                        logs.LogInfo($"{axis.ToString()}停止进料，识别像素:{pixel}，判断标准:{pixels}");
                        ControlCard.StopAxis(axis);
                        break;
                    }

                    Thread.Sleep(10);
                }

                process.Complete($"{axis.ToString()}进料完成");

                //接下来分析物料
                var prepare = CppMethod.Prepare(camera.ImageU8C1, camera.ImageU8C3, setting, param, pixelmm, (int)cameraType);
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);
                double distance = 0;
                if (prepare.HasElement())
                    distance = (prepare.Element1.GetCenter().Y - param.Mark.Y) * pixelmm;//得到向前走的距离mm
                else
                    distance = (prepare.Circle1.Y - param.Mark.Y) * pixelmm;//得到向前走的距离mm
                ControlCard.MoveRelative(axis, (float)distance);//物料走到MARK点
                Trigger(camera, cameraType);
                prepare = CppMethod.Prepare(camera.ImageU8C1, camera.ImageU8C3, setting, param, pixelmm, (int)cameraType);
                prepares.TryAdd(cameraType, prepare);//检测结果放到字典中
                PhotoManager.ShowImageU8C3(camera.ImageU8C3, cameraType);
                if (TaskParameter.IsCheckEmpty)
                {
                    if (prepare.IsRect == 1)
                    {
                        //方孔检空
                        while (!cancellationToken.IsCancellationRequested)
                        {
                            var emptyResult = CppMethod.FindEmptyRect(camera.ImageU8C1, camera.ImageU8C3, setting, param, prepare.Element1, (int)cameraType);
                            if (emptyResult.Result > 0)
                            {
                                result = (emptyResult.GetCenter().Y - param.Mark.Y) * pixelmm;
                                break;
                            }
                            else
                            {
                                double pixel = prepare.Element2.Y - prepare.Element1.Y;
                                float step = (float)(pixel * pixelmm);
                                ControlCard.MoveRelative(axis, step);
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
