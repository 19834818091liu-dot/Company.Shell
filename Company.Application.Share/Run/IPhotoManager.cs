using Company.Core.Models;
using Company.Hardware.Camera.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Run
{
    public interface IPhotoManager
    {
        BitmapGDI Currentphoto { get; }
        BitmapGDI LeftPhoto { get; }      // 加这行
        BitmapGDI RightPhoto { get; }     // 加这行
        ICamera Camera { get; }

        void SetCurrentPhoto(CameraType cameraType);
        void ShowImageU8C3(ImageU8C3 photo, CameraType cameraType);
    }
}
