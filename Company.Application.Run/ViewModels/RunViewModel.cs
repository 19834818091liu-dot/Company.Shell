using Company.Algorithm.Unwrapper;
using Company.Application.Run.Services;
using Company.Application.Share.Run;
using Company.Core.Helpers;
using Company.Core.Models;
using Company.Hardware.Camera.Base;
using Microsoft.SqlServer.Server;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Run.ViewModels
{
    public class RunViewModel:ReactiveObject
    {
        [Reactive]
        public bool CanSelect { get; set; } 
        public ICommand SelectCameraCommand { get; set; }
        public ICommand RectChangedCommand { get; set; }
        public ICommand RunCommand { get; set; }
        public ICommand StopCommand { get; set; }
        public ICommand CanSelectRectCommand { get; set; }
        public ICommand SaveCommand { get; set; }

        public IPhotoManager PhotoManager { get; set; }
        public RunManager RunManager { get; set; }
        public RunViewModel(IPhotoManager photoManager,RunManager runManager)
        {
            PhotoManager = photoManager;
            RunManager = runManager;
            SelectCameraCommand = ReactiveCommand.Create<CameraType>(OnSelectCameraCommand);
            //RectChangedCommand = ReactiveCommand.Create(OnRectChangedCommand);
            RunCommand = ReactiveCommand.CreateFromTask(OnRunCommand);
            StopCommand = ReactiveCommand.CreateFromTask(OnStopCommand);
            CanSelectRectCommand = ReactiveCommand.Create(OnCanSelectRectCommand);
            SaveCommand = ReactiveCommand.Create(OnSaveCommand);

        }
        /// <summary>
        /// 保存图像
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnSaveCommand()
        {
            CppRectangle cppRect = new CppRectangle();
            cppRect.X = RunManager.SelectRect.X;
            cppRect.Y = RunManager.SelectRect.Y;
            cppRect.Width = RunManager.SelectRect.Width;
            cppRect.Height = RunManager.SelectRect.Height;
            var bitmap = PhotoManager.Currentphoto.ImageSource as WriteableBitmap;
            var format = bitmap.Format;
            var filename = FileHelper.SaveDialog();
            if(string.IsNullOrEmpty(filename))
            {
                return;
            }
            if(format == PixelFormats.Gray8)
            {
                var bmp = new ImageU8C1(bitmap.BackBuffer,(int)bitmap.Width,(int)bitmap.Height);
                CppMethod.OutImageU8C1(bmp, filename, cppRect, 1);
            }
            else if(format == PixelFormats.Bgr24)
            {
                var bmp = new ImageU8C3(bitmap.BackBuffer, (int)bitmap.Width, (int)bitmap.Height);
                CppMethod.OutImageU8C3(bmp, filename, cppRect, 3);
            }
        }

        private async Task OnStopCommand()
        {
           await RunManager.StopAsync();
        }

        private async Task OnRunCommand()
        {
           await RunManager.RunAsync();
        }

        /// <summary>
        /// 框选区域
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnCanSelectRectCommand()
        {
            CanSelect = !CanSelect;
        }

        /// <summary>
        /// 选择相机
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnSelectCameraCommand(CameraType cameraType)
        {
            PhotoManager.SetCurrentPhoto(cameraType); 
        }
    }
}
