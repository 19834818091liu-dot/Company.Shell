using Company.Algorithm.Unwrapper;
using Company.Application.Share.Config;
using Company.Application.Share.Init;
using Company.Application.Share.Run;
using Company.Core;
using Company.Hardware.Camera.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Company.Application.Config.Services
{
    public class CalibrationManager : ICalibrationManager
    {
        private IPhotoManager PhotoManager { get; set; }

        private IHardwareManager HardwareManager { get; set; }

        private ISystemConfigManager SystemConfigManager { get; set; }

        public ICamera LeftCamera => HardwareManager.leftCamera;
        public ICamera RightCamera => HardwareManager.rightCamera;
        private readonly object _lock = new object();
        public ObservableCollection<ProcessEntity> ProcessEntities { get ; set; } = new ObservableCollection<ProcessEntity>();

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
