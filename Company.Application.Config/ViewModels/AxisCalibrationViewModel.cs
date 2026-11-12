using Company.Algorithm.Unwrapper;
using Company.Application.Config.Services;
using Company.Application.Share.Config;
using Company.Application.Share.Enums;
using Company.Application.Share.Init;
using Company.Application.UI.Controls;
using Company.Application.UI.Extensions;
using Company.Core;
using Company.Core.Models;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Hardware.Light.Base;
using Company.Logger;
using DynamicData;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using static Company.Core.Models.CppStruct;
using Company.Core.Extensions;


namespace Company.Application.Config.ViewModels
{
    public class AxisCalibrationViewModel:ReactiveObject
    {
        public ISystemConfigManager SystemConfigManager { get; set; }
        public CalibrationManager CalibrationManager { get; set; }
        public IHardwareManager HardwareManager { get; set; }

        private PointsResult leftImagePoint;
        private PointsResult rightImagePoint;
        private PointsResult leftWorldPoint;
        private PointsResult rightWorldPoint;
        public BitmapGDI LeftBitmap { get; set; }
        public BitmapGDI RightBitmap { get;set; }
        [Reactive]
        public Rect LeftSelectRect { get; set; }
        [Reactive]
        public Rect RightSelectRect { get; set; }
        public ICamera LeftCamera => HardwareManager.leftCamera;
        public ICamera RightCamera => HardwareManager.rightCamera;
        public ILight Light => HardwareManager.Light;
        public IControlCard ControlCard => HardwareManager.ControlCard;

        #region 坐标集合
        public ObservableCollection<string> Matrixs { get; set; } = new ObservableCollection<string>();
        [Reactive]
        public CppPoint LeftPoint0 {  get; set; }
        [Reactive]
        public CppPoint LeftPoint1 { get; set; }
        [Reactive]
        public CppPoint LeftPoint2 { get; set; }
        [Reactive]
        public CppPoint LeftPoint3 { get; set; }
        [Reactive]
        public CppPoint LeftPoint4 { get; set; }
        [Reactive]
        public CppPoint LeftPoint5 { get; set; }
        [Reactive]
        public CppPoint RightPoint0 { get; set; }
        [Reactive]
        public CppPoint RightPoint1 { get; set; }
        [Reactive]
        public CppPoint RightPoint2 { get; set; }
        [Reactive]
        public CppPoint RightPoint3 { get; set; }
        [Reactive]
        public CppPoint RightPoint4 { get; set; }
        [Reactive]
        public CppPoint RightPoint5 { get; set; }


        #endregion
        
        public ICommand LeftRectChangedCommand { get; set; }
        public ICommand LeftPointCommand { get; set; }
        public ICommand RightPointCommand { get; set; }
        public ICommand RightRectChangedCommand { get; set; }
        public ICommand TakePictureCommand  { get; set; }
        public ICommand FindPointCommand { get; set; }
        public ICommand FindMatrixCommand   { get; set; }
        public ICommand SaveCommand { get; set; }
        public AxisCalibrationViewModel(ISystemConfigManager systemConfigManager,CalibrationManager calibrationManager,IHardwareManager hardwareManager)
        {
            SystemConfigManager = systemConfigManager;
            CalibrationManager = calibrationManager;
            HardwareManager = hardwareManager;
            LeftBitmap = new BitmapGDI(LeftCamera.Width,LeftCamera.Height);
            RightBitmap = new BitmapGDI(RightCamera.Width, RightCamera.Height);
            LeftCamera.ImageU8C1Observable.ObserveOn(RxApp.MainThreadScheduler).Subscribe(LeftCamera_OnGrabbed);
            RightCamera.ImageU8C1Observable.ObserveOn(RxApp.MainThreadScheduler).Subscribe(RightCamera_OnGrabbed);
            LeftRectChangedCommand = ReactiveCommand.Create<RectEventArgs>(OnLeftRectChangedCommand);
            RightRectChangedCommand = ReactiveCommand.Create<RectEventArgs>(OnRightRectChangedCommand);
            LeftPointCommand = ReactiveCommand.Create<PointType>(OnLeftPointCommand);
            RightPointCommand = ReactiveCommand.Create<PointType>(OnRightPointCommand);
            TakePictureCommand = ReactiveCommand.Create(OnTakePictureCommand);
            FindPointCommand = ReactiveCommand.Create(OnFindPointCommand);
            FindMatrixCommand = ReactiveCommand.Create(OnFindMatrixCommand);
            SaveCommand = ReactiveCommand.Create(() =>
            {
                SystemConfigManager.Save();
                MessageBox.Show("保存成功");
            });
        }
      

        private void OnFindMatrixCommand()
        {
            leftWorldPoint = new PointsResult()
            {
                P0 = LeftPoint0,
                P1 = LeftPoint1,
                P2 = LeftPoint2,
                P3 = LeftPoint3,
                P4 = LeftPoint4,
                P5 = LeftPoint5,

            };
            rightWorldPoint = new PointsResult()
            {
                P0 = RightPoint0,
                P1 = RightPoint1,
                P2 = RightPoint2,
                P3 = RightPoint3,
                P4 = RightPoint4,
                P5 = RightPoint5,
            };
            SystemConfigManager.CalibrationParameter.LeftImagePoints = leftImagePoint;
            SystemConfigManager.CalibrationParameter.RightImagePoints = rightImagePoint;
            SystemConfigManager.CalibrationParameter.LeftWorldPoints = leftWorldPoint;
            SystemConfigManager.CalibrationParameter.RightWorldPoints = rightWorldPoint;

            var leftMatrix = CppMethod.FindMatrix(leftImagePoint, leftWorldPoint);
            var rightMatrix = CppMethod.FindMatrix(rightImagePoint, rightWorldPoint);
            SystemConfigManager.CalibrationParameter.LeftMatrix = leftMatrix;
            SystemConfigManager.CalibrationParameter.RightMatrix = rightMatrix;
            Matrixs.Clear();
            Matrixs.Add($"左相机:");
            Matrixs.Add($"{leftMatrix.item1:F6}");
            Matrixs.Add($"{leftMatrix.item2:F6}");
            Matrixs.Add($"{leftMatrix.item3:F6}");
            Matrixs.Add($"{leftMatrix.item4:F6}");
            Matrixs.Add($"{leftMatrix.item5:F6}");
            Matrixs.Add($"{leftMatrix.item6:F6}");
            Matrixs.Add($"{leftMatrix.item7:F6}");
            Matrixs.Add($"{leftMatrix.item8:F6}");
            Matrixs.Add($"{leftMatrix.item9:F6}");
            Matrixs.Add($"右相机:");
            Matrixs.Add($"{rightMatrix.item1:F6}");
            Matrixs.Add($"{rightMatrix.item2:F6}");
            Matrixs.Add($"{rightMatrix.item3:F6}");
            Matrixs.Add($"{rightMatrix.item4:F6}");
            Matrixs.Add($"{rightMatrix.item5:F6}");
            Matrixs.Add($"{rightMatrix.item6:F6}");
            Matrixs.Add($"{rightMatrix.item7:F6}");
            Matrixs.Add($"{rightMatrix.item8:F6}");
            Matrixs.Add($"{rightMatrix.item9:F6}");
            if (leftMatrix.IsSuccess() && rightMatrix.IsSuccess())
            {
                MessageBox.Show("标定成功");
            }
            else
            {
                MessageBox.Show("标定失败");
            }

        }
        /// <summary>
        /// 检测相机坐标集合
        /// </summary>
        private void OnFindPointCommand()
        {
            logs.LogInfo($"LeftCamera.ImageU8C1.IntPtr={LeftCamera.ImageU8C1.IntPtr}, Width={LeftCamera.ImageU8C1.Width}");

            var cppSetting = SystemConfigManager.SoftwareConfig.CppSetting;
            //左相机
            var left_Image = LeftCamera.ImageU8C1;//左相机图片
            var left_jpg = LeftCamera.ImageU8C3;   //彩色图片
            var left_param = SystemConfigManager.CalibrationParameter.LeftCameraParameter[Core.Enums.TapeWidth._8mm];  //左相机的c++参数
            var left_rect = LeftSelectRect.ToCppRectangle();
            if(!left_rect.IsRect())
            {
                MessageBox.Show("请框选左相机图像区域");
                return;
            }

            //右相机
            var right_Image = RightCamera.ImageU8C1;//左相机图片
            var right_jpg = RightCamera.ImageU8C3;   //彩色图片
            var right_param = SystemConfigManager.CalibrationParameter.RightCameraParameter[Core.Enums.TapeWidth._8mm];  //右相机的c++参数
            var right_rect = RightSelectRect.ToCppRectangle();
            if (!right_rect.IsRect())
            {
                MessageBox.Show("请框选右相机图像区域");
                return;
            }
           
            leftImagePoint = CppMethod.Find_Points(left_Image,left_jpg,cppSetting,left_rect,(int)CameraType.left);
            rightImagePoint = CppMethod.Find_Points(right_Image, right_jpg, cppSetting, right_rect, (int)CameraType.right);
            LeftBitmap.WritePixels(left_jpg, 0, 0);
            RightBitmap.WritePixels(right_jpg, 0, 0);
        }
        /// <summary>
        /// 当物料带通过轨道轴走进相机视野后拍照片
        /// </summary>
        private void OnTakePictureCommand()
        {
            Light.TurnOn(LightDirection.LeftDown, 127);
            Light.TurnOn(LightDirection.RightDown);
            LeftCamera.Trigger();
            RightCamera.Trigger();
            Light.TurnOff(LightDirection.LeftDown,0);
            Light.TurnOff(LightDirection.RightDown,0);
        }
        /// <summary>
        /// 拾取右相机的每个世界坐标点
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnRightPointCommand(PointType pointType)
        {
            switch (pointType)
            {
                case PointType.Point0:
                    RightPoint0 = new CppPoint() { X = ControlCard.XAxisPosition,Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point1:
                    RightPoint1 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point2:
                    RightPoint2 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point3:
                    RightPoint3 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point4:
                    RightPoint4 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point5:
                    RightPoint5 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point6:
                    //RightPoint6 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point7:
                    //RightPoint7 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point8:
                    //RightPoint8 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                default:
                    break;
            }
        }
        /// <summary>
        /// 拾取左相机的每个世界坐标点
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnLeftPointCommand(PointType pointType)
        {
            switch (pointType)
            {
                case PointType.Point0:
                    LeftPoint0 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point1:
                    LeftPoint1 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point2:
                    LeftPoint2 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point3:
                    LeftPoint3 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point4:
                    LeftPoint4 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point5:
                    LeftPoint5 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point6:
                    //RightPoint6 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point7:
                    //RightPoint7 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                case PointType.Point8:
                    //RightPoint8 = new CppPoint() { X = ControlCard.XAxisPosition, Y = ControlCard.YAxisPosition };
                    break;
                default:
                    break;
            }
        }
        /// <summary>
        /// 右相机框选图
        /// </summary>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private void OnRightRectChangedCommand(RectEventArgs args)
        {
            RightSelectRect = args.GetSelectRect(RightCamera.Width, RightCamera.Height);
        }
        /// <summary>
        /// 左相机框选图
        /// </summary>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private void OnLeftRectChangedCommand(RectEventArgs args)
        {
            LeftSelectRect = args.GetSelectRect(LeftCamera.Width, LeftCamera.Height);
            
        }
        /// <summary>
        /// 右相机图像抓取
        /// </summary>
        /// <param name="c"></param>
        /// <exception cref="NotImplementedException"></exception>
        private void RightCamera_OnGrabbed(ImageU8C1 photo)
        {
            RightBitmap.WritePixels(photo, 0, 0);
        }
        /// <summary>
        /// 左相机图像抓取
        /// </summary>
        /// <param name="c"></param>
        /// <exception cref="NotImplementedException"></exception>
        private void LeftCamera_OnGrabbed(ImageU8C1 photo)
        {
            LeftBitmap.WritePixels(photo, 0, 0);
        }
    }
}
