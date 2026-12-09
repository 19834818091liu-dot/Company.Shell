using Company.Algorithm.Unwrapper;
using Company.Application.Share.Bom;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Login;
using Company.Application.UI.Controls;
using Company.Application.UI.Extensions;
using Company.Core.Config;
using Company.Core.Enums;
using Company.Core.Extensions;
using Company.Core.Models;
using Company.DataBase.Base.Models;
using Company.Hardware.Camera.Base;
using Company.Hardware.ControlCard.Base;
using Company.Hardware.Light.Base;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Bom.ViewModels
{
    public class ElementEntityViewModel:ReactiveObject
    {
        private PrepareResult prepare = new PrepareResult();     //图片返回结果
        /// <summary>
        /// 当前元件实体
        /// </summary>
        [Reactive]
        public ElementEntity Current {  get; set; } = new ElementEntity();
        /// <summary>
        /// 元件类型
        /// </summary>
        [Reactive]
        public List<ElementType> ElementTypes {  get; set; } = EnumExtension.ToList<ElementType>();
        [Reactive]
        public ElementType ElementType { get; set; }
        /// <summary>
        /// 料带颜色
        /// </summary>
        [Reactive]
        public List<TapeColor> TapeColors { get; set; } = EnumExtension.ToList<TapeColor>();
        [Reactive]
        public TapeColor TapeColor { get; set; }
        [Reactive]
        public BitmapGDI LeftBitmap { get; set; }
        
        public ICommand LoadedCommand { get; set; }
        public ICommand UnloadedCommand { get; set; }
        public ICommand LeftRectChangedCommand { get; set; }
        public ICommand TakePictureCommand { get; set; }
        public ICommand MoveXYAxisCommand { get; set; }
        public ICommand AddElementCommand { get; set; }
        public ICommand DeleteElementCommand { get; set; }
        public IControlCard ControlCard { get; set; }
        public ILight Light { get; set; }
        public ICamera Camera { get; set; }
        public ISession Session { get; set; }
        public IHardwareManager HardwareManager { get; set; }
        public ISystemConfigManager SystemConfigManager { get; set; }
        public ICalibrationManager CalibrationManager { get; set; }
        public IDatabaseManager DatabaseManager { get; set; }
        public ElementEntityViewModel(IHardwareManager hardwareManager,ISystemConfigManager systemConfigManager,
            ICalibrationManager calibrationManager,
            IDatabaseManager databaseManager,ISession session)
        {
            HardwareManager = hardwareManager;
            SystemConfigManager = systemConfigManager;
            CalibrationManager = calibrationManager;
            DatabaseManager = databaseManager;
            Session = session;
            Light = HardwareManager.Light;
            ControlCard = HardwareManager.ControlCard;
            Camera = HardwareManager.leftCamera;
            LeftBitmap = new BitmapGDI(HardwareManager.leftCamera.Width, HardwareManager.leftCamera.Height);
            Camera.ImageU8C1Observable.ObserveOn(RxApp.MainThreadScheduler).Subscribe(LeftCamera_OnGrabbed);
            LoadedCommand = ReactiveCommand.Create(OnLoadedCommand);
            UnloadedCommand = ReactiveCommand.Create(OnUnloadedCommand);
            LeftRectChangedCommand = ReactiveCommand.CreateFromTask<RectEventArgs>(OnLeftRectChangedCommand);
            TakePictureCommand = ReactiveCommand.Create(OnTakePictureCommand);
            MoveXYAxisCommand = ReactiveCommand.Create(OnMoveXYAxisCommand);
            AddElementCommand = ReactiveCommand.Create(OnAddElementCommand);
            DeleteElementCommand = ReactiveCommand.Create<ElementEntity>(OnDeleteElementCommand);


        }
        /// <summary>
        /// 删除元件命令
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnDeleteElementCommand(ElementEntity entity)
        {
            if(Session.MessageBox("是否执行删除操作",System.Windows.MessageBoxButton.YesNo))
            {
                DatabaseManager.ElementRepository.Delete(entity);
                OnLoadedCommand();
            }
        }

        /// <summary>
        /// 图像抓取事件,将相机拍到的图像显示到UI界面
        /// </summary>
        /// <param name="photo"></param>
        private void LeftCamera_OnGrabbed(ImageU8C1 photo)
        {
            LeftBitmap.WritePixels(photo,0,0);
        }
        /// <summary>
        /// 添加元件命令
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnAddElementCommand()
        {
            if(Current == null)
            {
                Session.MessageBox("插入数据不能为空",System.Windows.MessageBoxButton.OK);
                return;
            }
            if(string.IsNullOrEmpty(Current.Model))
            {
                Session.MessageBox("元件型号不能为空", System.Windows.MessageBoxButton.OK);
                return;
            }
            if(Current.Deep <= 0)
            {
                Session.MessageBox("探针下降深度不能为负", System.Windows.MessageBoxButton.OK);
                return;
            }
            Current.ElementType = (int)ElementType;
            Current.Color = (int)TapeColor;
            Current.InsertDate = DateTime.Now;
            var exist = DatabaseManager.ElementRepository.Exists(Current);
            if (exist)
            {
                Session.MessageBox($"{Current.Model}已经存在", System.Windows.MessageBoxButton.OK);
                return;

            }
            var count = DatabaseManager.ElementRepository.Insert(Current);
            if (count > 0)
            {
                Session.MessageBox($"{Current.Model}添加成功");
                DatabaseManager.GetAll();
                Current = new ElementEntity();
            }
            else
            {
                Session.MessageBox($"{Current.Model}添加失败");
            }
        }
        /// <summary>
        /// 移动XY轴命令
        /// 先寻找元件位置，得到其像素坐标
        /// 再通过像素坐标以及单应性矩阵得到世界坐标，然后移动XY轴
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private async Task OnMoveXYAxisCommand()
        {
            if(prepare.Element1.X == 0 || prepare.Element1.Y == 0)
            {
                return;       //说明还没有进行拍照，所以就没有找到位置
            }
            var setting = SystemConfigManager.SoftwareConfig.CppSetting;
            var parameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TapeWidth._8mm];
            var bmp = Camera.ImageU8C1;
            var jpg = Camera.ImageU8C3;
            var element = CppMethod.FindElement(bmp, jpg, setting, parameter, prepare.Element1, (int)CameraType.left);
            Task.Delay(500).ContinueWith(t =>
            {
                LeftBitmap.WritePixels(jpg, 0, 0);
            });
            //移动XY轴
            CppPoint cppPoint = CppMethod.FindMove(SystemConfigManager.CalibrationParameter.LeftMatrix, element.InnerBox.GetCenter());
            await ControlCard.MoveToZeroAsync(AxisType.Z轴);
            if(cppPoint.X >= 0 && cppPoint.X < SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.X轴])
            {
                await ControlCard.MoveAbsoluteAsync(AxisType.X轴,(float)cppPoint.X);
            }
            else
            {
                Session.MessageBox("X轴移动距离超软限位",System.Windows.MessageBoxButton.OK);
            }
            if (cppPoint.Y >= 0 && cppPoint.Y < SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.Y轴])
            {
                await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, (float)cppPoint.Y);
            }
            else
            {
                Session.MessageBox("Y轴移动距离超软限位", System.Windows.MessageBoxButton.OK);
            }

        }
        /// <summary>
        /// 相机拍照命令
        /// </summary>
        private void OnTakePictureCommand()
        {
            Light.TurnOn(LightDirection.LeftDown, 127);
            if(SystemConfig.HasHardware)
            {
                Camera.Trigger();
            }
            else
            {
                Camera.Load("images/bom/left.bmp");
            }
            Light.TurnOff(LightDirection.LeftDown, 0);
            var setting = SystemConfigManager.SoftwareConfig.CppSetting;
            var parameter = SystemConfigManager.CalibrationParameter.LeftCameraParameter[TapeWidth._8mm];
            var pixelmm = SystemConfigManager.CalibrationParameter.LeftPixelToMillimeter;
            var bmp = Camera.ImageU8C1;
            var jpg = Camera.ImageU8C3;
            prepare = CppMethod.Prepare(bmp,jpg,setting,parameter,pixelmm,(int)CameraType.left);
            Task.Delay(500).ContinueWith(t =>
            {
                LeftBitmap.WritePixels(jpg, 0, 0);
            });

           
        }
        /// <summary>
        /// 框选命令
        /// </summary>
        private async Task OnLeftRectChangedCommand(RectEventArgs args)
        {
            var selectRect = args.GetSelectRect(Camera.Width,Camera.Height);
            CppPoint cppPoint = CppMethod.FindMove(SystemConfigManager.CalibrationParameter.LeftMatrix, new CppPoint { X = selectRect.X, Y = selectRect.Y });
            await ControlCard.MoveToZeroAsync(AxisType.Z轴);
            if (cppPoint.X >= 0 && cppPoint.X < SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.X轴])
            {
                await ControlCard.MoveAbsoluteAsync(AxisType.X轴, (float)cppPoint.X);
            }
            else
            {
                Session.MessageBox("X轴移动距离超软限位", System.Windows.MessageBoxButton.OK);
            }
            if (cppPoint.Y >= 0 && cppPoint.Y < SystemConfigManager.ControlCardConfig.ControlCardParameter.AxisSoftLimit[AxisType.Y轴])
            {
                await ControlCard.MoveAbsoluteAsync(AxisType.Y轴, (float)cppPoint.Y);
            }
            else
            {
                Session.MessageBox("Y轴移动距离超软限位", System.Windows.MessageBoxButton.OK);
            }
        }

        private void OnUnloadedCommand()
        {
            DatabaseManager.Save();
        }
        /// <summary>
        /// 加载命令
        /// </summary>
        private void OnLoadedCommand()
        {
            DatabaseManager.GetAll();
        }
    }
}
