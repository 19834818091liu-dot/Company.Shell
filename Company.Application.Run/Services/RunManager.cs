using Company.Application.Share.Run;
using Company.DataBase.Base.Models;
using Company.Logger;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Controls;
using Company.Application.Share.Config;
using Company.Hardware.ControlCard.Base;
using Company.Core.Config;
using Company.Hardware.Light.Base;
using Company.Hardware.Camera.Base;
using Company.Application.Share.Init;
using System.Windows.Media.Media3D;
using Company.Core.Enums;
using Company.Application.Run.Strategies;
using Company.Application.Share.Login;
using Company.Application.Share.Bom;
using Company.Application.UI.Controls;
using Company.Core.Models;
using System.Windows;
using Company.Application.UI.Extensions;
using static Company.Core.Models.CppStruct;
using System.Runtime.InteropServices;
using Company.Algorithm.Unwrapper;
using Company.Core.Helpers;

namespace Company.Application.Run.Services
{
    public class RunManager :ReactiveObject, IRunManager
    {
        private ImageU8C3 jpg;     //三通道模板图像
        private TextBox leftTextBox;
        private TextBox rightTextBox;
        [Reactive]
        public string LeftBomName { get; set; }
        [Reactive]
        public string RightBomName { get; set; }
        [Reactive]
        /// <summary>
        /// 设备运行时需要的任务参数
        /// </summary>
        public TaskParameter TaskParameter { get; set; } = new TaskParameter();
        /// <summary>
        /// 框选的矩形
        /// </summary>
        [Reactive]
        public Rect SelectRect { get; set; }
        /// <summary>
        /// 运行消息
        /// </summary>
        [Reactive]
        public string Message { get; set; }
        [Reactive]
        public bool Is8mm { get; set; }
        [Reactive]
        public bool Is12mm { get; set; }
        [Reactive]
        public bool Is16mm { get; set; }
        [Reactive]
        public bool Is24mm { get; set; }
        [Reactive]
        public bool IsNormalLink { get; set; }
        [Reactive]
        public bool IsMeasureLink { get; set; }
        [Reactive]
        public bool IsSilk { get; set; }
        [Reactive]
        public bool IsMeasure { get; set; }
        /// <summary>
        /// 轨道宽度改变命令
        /// </summary>
        public ICommand TapeWidthChangedCommand { get; set; }
        /// <summary>
        /// 运行模式改变命令
        /// </summary>
        public ICommand RunModeChangedCommand { get; set; }
        public ICommand LeftTextBoxLoadedCommand { get; set; }
        public ICommand LeftTextBoxKeyUpCommand { get; set; }
        public ICommand RightTextBoxLoadedCommand { get; set; }
        public ICommand RightTextBoxKeyUpCommand { get; set; }
        public ICommand RectChangedCommand { get; set; }
        public ICommand OKTempateCommand { get; set; }
        public ICommand CancelTempateCommand { get; set; }


        public IConnectorFactory ConnectorFactory { get; set; }
        public ISystemConfigManager SystemConfigManager { get; set; }
        public IPhotoManager PhotoManager { get; set; }
        public IBridgeManager BridgeManager { get; set; }
        private IHardwareManager HardwareManager { get; set; }
        public IDatabaseManager DatabaseManager { get; set; }
        private ISession Session { get; set; }
        private IControlCard ControlCard { get; }
        private ILight Light { get; set; }
        private ICamera RightCamera { get; set; }
        private ICamera LeftCamera { get; set; }
        public RunManager(ISystemConfigManager systemConfigManager,IHardwareManager hardwareManager,
            IDatabaseManager databaseManager,
            ISession session,IPhotoManager photoManager, IBridgeManager bridgeManager,IConnectorFactory connectorFactory)
        {
            SystemConfigManager = systemConfigManager;
            Session = session;
            PhotoManager = photoManager;
            BridgeManager = bridgeManager;
            ConnectorFactory = connectorFactory;
            HardwareManager = hardwareManager;
            DatabaseManager = databaseManager;
            ControlCard = HardwareManager.ControlCard;
            Light = HardwareManager.Light;
            LeftCamera = HardwareManager.leftCamera;
            RightCamera = HardwareManager.rightCamera;
            TapeWidthChangedCommand = ReactiveCommand.Create<TapeWidth>(OnTapeWidthChangedCommand);
            RunModeChangedCommand = ReactiveCommand.Create<RunMode>(OnRunModeChangedCommand);
            LeftTextBoxLoadedCommand = ReactiveCommand.Create<TextBox>(textbox => leftTextBox = textbox);
            LeftTextBoxKeyUpCommand = ReactiveCommand.Create<KeyEventArgs>(OnLeftTextBoxKeyUpCommand);
            RightTextBoxLoadedCommand = ReactiveCommand.Create<TextBox>(textbox => rightTextBox = textbox);
            RightTextBoxKeyUpCommand = ReactiveCommand.Create<KeyEventArgs>(OnRightTextBoxKeyUpCommand);
            RectChangedCommand = ReactiveCommand.Create<RectEventArgs>(OnRectChangedCommand);
            OKTempateCommand = ReactiveCommand.Create(OnOKTempateCommand);
            CancelTempateCommand = ReactiveCommand.Create(OnCancelTempateCommand);

        }
        /// <summary>
        /// 矩形框选事件
        /// </summary>
        /// <param name="args"></param>
        /// <exception cref="NotImplementedException"></exception>
        private void OnRectChangedCommand(RectEventArgs args)
        {
            SelectRect = args.GetSelectRect(PhotoManager.Camera.Width,PhotoManager.Camera.Height);
            if(TaskParameter.ShowTemplateRegion == Visibility.Visible)
            {
               CppRectangle cppRect = new CppRectangle()
               {
                   X = (int)SelectRect.X,
                   Y = (int)SelectRect.Y,
                   Width = (int)SelectRect.Width,
                   Height = (int)SelectRect.Height
               };
               if(cppRect.Width * cppRect.Height > 0)
                {
                    if(jpg.IntPtr != IntPtr.Zero)
                    {
                        // Do something
                        Marshal.FreeHGlobal(jpg.IntPtr);
                    }
                    var jpg_ptr = Marshal.AllocHGlobal((int)(cppRect.Width * cppRect.Height * 3.0));
                    jpg = new ImageU8C3()
                    {
                        IntPtr = jpg_ptr,
                        Width = (int)cppRect.Width,
                        Height = (int)cppRect.Height
                    };
                    CppMethod.Crop(PhotoManager.Camera.ImageU8C1, jpg, cppRect);
                    BitmapGDI  g = new BitmapGDI(jpg.Width, jpg.Height);
                    g.WritePixels(jpg,0,0);
                    TaskParameter.TemplateGDI = g;
                }
            }
        }

        private void OnCancelTempateCommand()
        {
            TaskParameter.TemplateWaiter.Set();
            TaskParameter.Cancel();
        }

        private void OnOKTempateCommand()
        {
            if(TaskParameter.BomEntity != null)
            {
                var fullName = FileHelper.GetTemplateFullName(TaskParameter.BomEntity.Name);
                var result = CppMethod.Save(jpg,fullName);
                var message = result ==0 ? "保存模板成功" : "保存模板失败";
                Session.MessageBox(message, System.Windows.MessageBoxButton.OK);
                TaskParameter.TemplateWaiter.Set();
                TaskParameter.ShowTemplateRegion = Visibility.Collapsed;
            }
            else
            {
                Session.MessageBox("请选择正确的BOM名称", System.Windows.MessageBoxButton.OK);
            }
        }

        /// <summary>
        /// 右键弹起命令
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private async void OnRightTextBoxKeyUpCommand(KeyEventArgs e)
        {
            if(e.Key == Key.Enter && !string.IsNullOrEmpty(RightBomName.Trim()) && LeftBomName == RightBomName)
            {
                var bomEntity = DatabaseManager.BomEntities.FirstOrDefault(t=> t.Name == RightBomName);
                if(bomEntity != null)
                {
                    TaskParameter.TapeWidth = (TapeWidth)bomEntity.TapeWidth;
                    TaskParameter.RunMode = (RunMode)Enum.Parse(typeof(RunMode), bomEntity.RunMode);
                    Is8mm = TaskParameter.TapeWidth == TapeWidth._8mm;  //返回的结果是一个bool类型
                    Is12mm = TaskParameter.TapeWidth == TapeWidth._12mm;
                    Is16mm = TaskParameter.TapeWidth == TapeWidth._16mm;
                    Is24mm = TaskParameter.TapeWidth == TapeWidth._24mm;
                    IsNormalLink = TaskParameter.RunMode == RunMode.默认接料;
                    IsMeasureLink = TaskParameter.RunMode == RunMode.测量接料;
                    IsMeasure = TaskParameter.RunMode == RunMode.元件测量;
                    IsSilk = TaskParameter.RunMode == RunMode.丝印检测;
                    await RunAsync(bomEntity);
                }
            }
        }

        

        /// <summary>
        /// 左键弹起命令
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnLeftTextBoxKeyUpCommand(KeyEventArgs e)
        {
            if(e.Key ==Key.Enter && !string.IsNullOrEmpty(LeftBomName.Trim()) )
            {
                rightTextBox.Focus();
            }
        }
       
        /// <summary>
        /// 运行模式改变命令
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnRunModeChangedCommand(RunMode runMode)
        {
            TaskParameter.RunMode = runMode;
        }
        /// <summary>
        /// 轨道宽度改变命令
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnTapeWidthChangedCommand(TapeWidth tapeWidth)
        {
            TaskParameter.TapeWidth = tapeWidth;
        }

        public async Task RunAsync(BomEntity entity = null)
        {
            logs.LogInfo("开始任务运行++++++++++++++++++++++++++++");
            TaskParameter.Clear();
            TaskParameter.Reset();
            TaskParameter.Add(entity);          //拿到入参后赋给taskparameter
            TaskParameter.RunStatus = Share.Enums.RunStatus.运行;
            Message = string.Empty;
            //左右棘轮轴上使能
            ControlCard.SetSingleOutput(IOType.IO0,0);
            ControlCard.SetSingleOutput(IOType.IO1, 0);
            //每次运行前必须还原Y轴和Z轴
            await ControlCard.MoveToZeroAsync(AxisType.Z轴);   //先Z,避免撞针
            await ControlCard.MoveToZeroAsync(AxisType.Y轴); //后Y
            ProcessEntity trackProcessEntity = new ProcessEntity(5000,"变轨轴复位中");
            TaskParameter.Add(trackProcessEntity);
            TaskParameter.Add(entity);
            float tapeWidth = SystemConfigManager.TrackAxisParameter.轨道宽度[TaskParameter.TapeWidth];
            await ControlCard.MoveAbsoluteAsync(AxisType.轨道轴,tapeWidth,TaskParameter.mainCancellationTokenSource.Token);

            if (SystemConfig.HasHardware)
            {
                Light.TurnOn(LightDirection.LeftDown, 127);
                Light.TurnOn(LightDirection.RightDown, 127);
                LeftCamera.Trigger();
                RightCamera.Trigger();
            }
            else
            {
                //这里调试过程中有一个注意点：先加载对应宽度的mark图，之后会在mark图上面覆盖上只有8mm宽度的bom图，使得效果上看起来图的宽度好像没有发生改变
                LeftCamera.Load($"{Environment.CurrentDirectory}\\Images\\Mark\\left{(int)TaskParameter.TapeWidth}.bmp");
                RightCamera.Load($"{Environment.CurrentDirectory}\\Images\\Mark\\right{(int)TaskParameter.TapeWidth}.bmp");
            }
            //如果变轨轴复位中没有按下中止键则完成
            if (!TaskParameter.mainCancellationTokenSource.Token.IsCancellationRequested)
            {
                trackProcessEntity.Complete("变轨轴复位完成");
            }
            else
            {
                trackProcessEntity.Abort("变轨轴复位中止");
            }

            IConnector connector = ConnectorFactory.CreateConnector(TaskParameter, HardwareManager, SystemConfigManager, Session,PhotoManager,BridgeManager);

            var result = await connector.RunAsync();             //运行
            //去使能
            ControlCard.SetSingleOutput(IOType.IO0, 1);
            ControlCard.SetSingleOutput(IOType.IO1, 1);
           System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Message = result.LeftMeasureResult.Result + " " + result.RightMeasureResult.Result;
            });

            TaskParameter.RunStatus = Share.Enums.RunStatus.停止;
            Light.TurnOff(LightDirection.LeftDown);
            Light.TurnOff(LightDirection.RightDown);
            logs.LogInfo("结束运行");
        }

        public async Task StopAsync()
        {
            TaskParameter.Cancel();
        }
    }
}
