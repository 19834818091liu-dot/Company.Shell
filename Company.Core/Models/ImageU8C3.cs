using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Company.Core.Models
{
    /// <summary>
    /// 三通道8位位图
    /// </summary>
    public struct ImageU8C3
    {
        public IntPtr IntPtr;   // 指针在最前
        public int Width;
        public int Height;

        public ImageU8C3(IntPtr intPtr, int width, int height)
        {
            IntPtr = intPtr;
            Width = width;
            Height = height;
        }

        public static ImageU8C3 Create(int width, int height)
        {
            return new ImageU8C3(Marshal.AllocHGlobal(width * height), width, height);
        }
    }

}
