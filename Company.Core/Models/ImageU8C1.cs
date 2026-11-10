using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Company.Core.Models
{
    /// <summary>
    /// 单通道8位位图,这里是结构体，是值类型，相当于复制数据，而如果是class的话就相当于是共享同一个对象
    /// </summary>
    public struct ImageU8C1
    {
        public IntPtr IntPtr;   // 指针在最前
        public int Width;
        public int Height;

        public ImageU8C1(IntPtr intPtr, int width, int height)
        {
            IntPtr = intPtr;
            Width = width;
            Height = height;
        }

        public static ImageU8C1 Create(int width, int height)
        {
            return new ImageU8C1(Marshal.AllocHGlobal(width * height), width, height);
        }
    }

}
