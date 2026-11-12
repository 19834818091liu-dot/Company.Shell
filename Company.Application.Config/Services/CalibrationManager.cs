using Company.Algorithm.Unwrapper;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Run;
using Company.Core;
using Company.Core.Config;
using Company.Core.Models;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Hardware.Light.Base;
using Company.Logger;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using static Unity.Storage.RegistrationSet;

namespace Company.Application.Config.Services
{
    public class CalibrationManager :ReactiveObject, ICalibrationManager
    {
        private CancellationTokenSource cts = new CancellationTokenSource();
        [Reactive]
        public Visibility Visibility { get; set; } = Visibility.Collapsed;
        public ObservableCollection<CppParameterEntity> LeftCppParameters { get; set; } = new ObservableCollection<CppParameterEntity>();
        public ObservableCollection<CppParameterEntity> RightCppParameters { get; set; } = new ObservableCollection<CppParameterEntity>();
        public ObservableCollection<ProcessEntity> ProcessEntities { get; set; } = new ObservableCollection<ProcessEntity>();
        private IPhotoManager PhotoManager { get; set; }

        private IHardwareManager HardwareManager { get; set; }

        private ISystemConfigManager SystemConfigManager { get; set; }

        public ICamera LeftCamera => HardwareManager.leftCamera;
        public ICamera RightCamera => HardwareManager.rightCamera;
        private IControlCard ControlCard => HardwareManager.ControlCard;

        private ILight Light => HardwareManager.Light;
        private readonly object _lock = new object();
        

        public CalibrationManager(IPhotoManager photoManager, IHardwareManager hardwareManager, ISystemConfigManager systemConfigManager)
        {
            PhotoManager = photoManager;
            HardwareManager = hardwareManager;
            SystemConfigManager = systemConfigManager;
        }
        public async Task<double> CalibrateCameraAsync(CameraType cameraType, Rect rect)
        {
            double result = 0;       //标定结果，单位为mm/像素
            Task task;
            if(cameraType == CameraType.left)
            {
                task = Task.Run(() =>
                {
                    //todo 标定左相机
                    ProcessEntity process = new ProcessEntity(5000,"左相机标定中");
                    AddProcessEntity(process);
                    result = CppMethod.CameraCalibrate(LeftCamera.ImageU8C1,SystemConfigManager.SoftwareConfig.CppSetting,rect.ToCppRectangle());
                    
                    result = SystemConfigManager.SoftwareConfig.CalibrateInterval / result;
                    process.Complete($"左相机标定完成，标定结果为{result}mm/像素");
                    return result;
                });
               

            }
            else
            {
                task = Task.Run(() =>
                {
                    //todo 标定右相机
                    ProcessEntity process = new ProcessEntity(5000, "右相机标定中");
                    AddProcessEntity(process);
                    result = CppMethod.CameraCalibrate(RightCamera.ImageU8C1, SystemConfigManager.SoftwareConfig.CppSetting, rect.ToCppRectangle());
                    result = SystemConfigManager.SoftwareConfig.CalibrateInterval / result;
                    process.Complete($"右相机标定完成，标定结果为{result}mm/像素");
                    return result;
                });
            }
            await task;
            return result;
        }
        /// <summary>
        /// 加载页面命令
        /// </summary>
        public async Task LoadCppParameterAsync()
        {
            await Task.Run(() =>
            {
                //清空页面参数信息
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    LeftCppParameters.Clear();
                    RightCppParameters.Clear();
                });
                //添加左相机参数
                SystemConfigManager.CalibrationParameter.LeftCameraParameter.ToList().ForEach(x =>
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {

                        LeftCppParameters.Add(x.Value.ToCppParameterEntity());
                    });
                });
                SystemConfigManager.CalibrationParameter.RightCameraParameter.ToList().ForEach(x =>
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {

                        RightCppParameters.Add(x.Value.ToCppParameterEntity());
                    });
                });
            });
        }
        /// <summary>
        /// 保存
        /// </summary>
        /// <returns></returns>
        public async Task SaveCppParameterAsync()
        {
            await Task.Run(() =>
            {
                LeftCppParameters.ToList().ForEach(x =>
                {
                    var t = SystemConfigManager.CalibrationParameter.LeftCameraParameter.FirstOrDefault(item => item.Value.TapeWidth == x.TapeWidth);
                    SystemConfigManager.CalibrationParameter.LeftCameraParameter[t.Key] = x.ToCppParameter();
                });
                RightCppParameters.ToList().ForEach(x =>
                {
                    var t = SystemConfigManager.CalibrationParameter.RightCameraParameter.FirstOrDefault(item => item.Value.TapeWidth == x.TapeWidth);
                    SystemConfigManager.CalibrationParameter.RightCameraParameter[t.Key] = x.ToCppParameter();
                });
                SystemConfigManager.Save();
            });
            MessageBox.Show("保存成功");
        }
        /// <summary>
        /// 寻找Mark点
        /// </summary>
        /// <returns></returns>
        public async Task FindMarkAsync()
        {
            if(ControlCard.IOEntity.IN0 || ControlCard.IOEntity.IN1)
            {
                MessageBox.Show("请取出物料");
                return;
            }
            logs.LogInfo("开始搜索MARK点");
            cts= new CancellationTokenSource();
            Visibility = Visibility.Collapsed;
            LeftCppParameters.Clear();
            RightCppParameters.Clear();
            ClearProcessEntities();             //清空前端显示的业务流程
            Light.TurnOn(LightDirection.LeftDown);
            Light.TurnOn(LightDirection.RightDown);
            foreach (var item in SystemConfigManager.TrackAxisParameter.轨道宽度)
            {
                if (cts.Token.IsCancellationRequested)
                    break;
                ProcessEntity processEntity = new ProcessEntity(5000,$"正在搜索{item.Key.ToString()}");
                AddProcessEntity(processEntity);
                await ControlCard.MoveAbsoluteAsync(AxisType.轨道轴,item.Value,cts.Token);
                await Task.Delay(100);
                await Task.Factory.StartNew(() =>
                {
                    if(SystemConfig.HasHardware)
                    {
                        LeftCamera.Trigger();
                        RightCamera.Trigger();
                    }
                    else
                    {
                        LeftCamera.Load($"{Environment.CurrentDirectory}\\images\\Mark\\left{(int)item.Key}.bmp");
                        RightCamera.Load($"{Environment.CurrentDirectory}\\images\\Mark\\right{(int)item.Key}.bmp");
                    }

                    var LeftMark = CppMethod.FindMark(LeftCamera.ImageU8C1,LeftCamera.ImageU8C3,SystemConfigManager.SoftwareConfig.CppSetting);
                    var RightMark = CppMethod.FindMark(RightCamera.ImageU8C1, RightCamera.ImageU8C3, SystemConfigManager.SoftwareConfig.CppSetting);
                    PhotoManager.ShowImageU8C3(LeftCamera.ImageU8C3, CameraType.left);
                    PhotoManager.ShowImageU8C3(RightCamera.ImageU8C3, CameraType.right);
                    //如果有一个结果不为1，则说明搜索失败
                    if(LeftMark.Success != 1 || RightMark.Success != 1)
                    {
                        processEntity.Abort(item.Key.ToString()+$"Mark坐标搜索失败({LeftMark.Success},{RightMark.Success}");
                    }
                    else
                    {
                        //左相机MARK点信息保存参数
                        double leftCircleWidth = 2.5 /SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
                        var leftParameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[item.Key];
                        //MARK坐标
                        leftParameter.Mark = LeftMark.MARK;
                        leftParameter.X1 = LeftMark.X1;
                        leftParameter.X2 = LeftMark.X2;
                        leftParameter.SearchRadius = 30;

                        //齿轮孔坐标
                        leftParameter.circle.X = leftParameter.X1;
                        leftParameter.circle.Y = 0;
                        leftParameter.circle.Width = leftCircleWidth;
                        leftParameter.circle.Height = LeftCamera.Height - 1;
                        //元件坐标
                        leftParameter.element.X = leftParameter.X1 + leftCircleWidth;
                        leftParameter.element.Y = 0;
                        leftParameter.element.Width = leftParameter.X2 - leftCircleWidth - leftParameter.circle.X;
                        leftParameter.element.Height = LeftCamera.Height - 1;

                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            LeftCppParameters.Add(leftParameter.ToCppParameterEntity());
                        });
                        SystemConfigManager.CalibrationParameter.LeftCameraParameter[item.Key] = leftParameter;
                        //右相机MARK点信息保存参数
                        double rightCircleWidth = 2.2 / SystemConfigManager.CalibrationParameter.RightPixelToMillimeter;
                        var rightParameter = SystemConfigManager.CalibrationParameter.RightCameraParameter[item.Key];

                        //MARK坐标
                        rightParameter.Mark = RightMark.MARK;
                        rightParameter.X1 = RightMark.X1;
                        rightParameter.X2 = RightMark.X2;
                        rightParameter.SearchRadius = 30;
                        //元件坐标
                        rightParameter.element.X = rightParameter.X1;
                        rightParameter.element.Y = 0;
                        rightParameter.element.Width = rightParameter.X2 - rightCircleWidth - rightParameter.element.X;
                        rightParameter.element.Height = RightCamera.Height - 1;
                        //齿轮孔坐标
                        rightParameter.circle.X = rightParameter.X2-rightCircleWidth;
                        rightParameter.circle.Y = 0;
                        rightParameter.circle.Width = rightCircleWidth;
                        rightParameter.circle.Height = RightCamera.Height -1;

                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            RightCppParameters.Add(rightParameter.ToCppParameterEntity());
                        });
                        SystemConfigManager.CalibrationParameter.RightCameraParameter[item.Key] = rightParameter;
                        processEntity.Complete(item.Key.ToString() + $"Mark坐标搜索完成\r\nleft:({LeftMark.MARK.X},{LeftMark.MARK.Y}),right:({RightMark.MARK.X},{RightMark.MARK.Y})");
                    }
                });
            }
            var end = new ProcessEntity(500);
            AddProcessEntity(end);
            if(ProcessEntities.Any(p=>p.ProcessType == ProcessType.中止) || cts.IsCancellationRequested)
            {
                end.Abort("操作失败");
            }
            else
            {
                end.Complete("操作成功");
            }
            //关闭光源
            Light.TurnOff(LightDirection.LeftDown,0);
            Light.TurnOff(LightDirection.RightDown,0);
            Visibility = Visibility.Visible;              //MARK点搜索完成，显示保存按钮
            logs.LogInfo("结束搜索MARK点");
        }
        public void ClearProcessEntities()
        {
            lock(_lock)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    ProcessEntities.Clear();
                });
            }
        }
        /// <summary>
        /// 添加标定过程实体
        /// </summary>
        /// <param name="entity"></param>
        private void AddProcessEntity(ProcessEntity entity)
        {
            lock(_lock)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    ProcessEntities.Insert(0,entity);
                });
            }
        }
    }
}
