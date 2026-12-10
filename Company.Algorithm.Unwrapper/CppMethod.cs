using Company.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static Company.Core.Models.CppStruct;

namespace Company.Algorithm.Unwrapper
{
    /// <summary>
    /// 调用C++方法的类
    /// </summary>
    public static class CppMethod
    {
        private const string dll = "Company.Algorithm.Wrapper.dll";
        [DllImport(dll,EntryPoint ="#999",CallingConvention =CallingConvention.Cdecl)]
        public static extern int TestGetNumber(int number);
        [DllImport(dll, EntryPoint = "#1", CallingConvention = CallingConvention.Cdecl)]
        public static extern double CameraCalibrate(ImageU8C1 src_Image, CppSetting cppSetting, CppRectangle cppRectangle);
        [DllImport(dll, EntryPoint = "#2", CallingConvention = CallingConvention.Cdecl)]
        public static extern MarkResult FindMark(ImageU8C1 src_Image, ImageU8C3 jpg_Image, CppSetting cppSetting);
        [DllImport(dll, EntryPoint = "#3", CallingConvention = CallingConvention.Cdecl)]
        public static extern PointsResult Find_Points(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting cppSetting, CppRectangle cppRect, int direction);
        [DllImport(dll, EntryPoint = "#4", CallingConvention = CallingConvention.Cdecl)]
        public static extern CppMatrix FindMatrix(PointsResult image_Points, PointsResult world_Points);
        [DllImport(dll, EntryPoint = "#5", CallingConvention = CallingConvention.Cdecl)]
        public static extern PrepareResult Prepare(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting setting, CppParameter param, double piexl_mm, int direction);
        [DllImport(dll, EntryPoint = "#6", CallingConvention = CallingConvention.Cdecl)]
        public static extern ElementResult FindElement(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting setting, CppParameter param, CppRectangle cppRect, int direction);
        [DllImport(dll, EntryPoint = "#7", CallingConvention = CallingConvention.Cdecl)]
        public static extern CppPoint FindMove(CppMatrix matrix, CppPoint src_point);
        /// <summary>
        /// 寻找停料时机
        /// </summary>
        /// <param name="src_image"></param>
        /// <param name="jpg_image"></param>
        /// <param name="cppSetting"></param>
        /// <param name="param"></param>
        /// <param name="direction"></param>
        /// <returns></returns>
        [DllImport(dll, EntryPoint = "#8", CallingConvention = CallingConvention.Cdecl)]
        public static extern int FindStop(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting cppSetting, CppParameter param, int direction);
        [DllImport(dll, EntryPoint = "#9", CallingConvention = CallingConvention.Cdecl)]
        public static extern EmptyResult FindEmptyRect(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting cppSetting, CppParameter param, CppRectangle cppRect, int direction);
        [DllImport(dll, EntryPoint = "#10", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Crop(ImageU8C1 src_image, ImageU8C3 jpg_image, CppRectangle cppRect);
        [DllImport(dll, EntryPoint = "#11", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Save( ImageU8C3 jpg_image, string fullname);
        [DllImport(dll, EntryPoint = "#12", CallingConvention = CallingConvention.Cdecl)]
        public static extern int Silk(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting setting, CppParameter param, string filename, double threshold, int direction);
        [DllImport(dll, EntryPoint = "#13", CallingConvention = CallingConvention.Cdecl)]
        public static extern void OutImageU8C1(ImageU8C1 src_image, string filename, CppRectangle cppRect, int channel = 1);
        [DllImport(dll, EntryPoint = "#14", CallingConvention = CallingConvention.Cdecl)]
        public static extern void OutImageU8C3(ImageU8C3 src_image, string filename, CppRectangle cppRect, int channel = 3);
    }
}
