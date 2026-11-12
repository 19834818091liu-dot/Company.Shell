using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Core.Models
{
    public class CppStruct
    {
       
        public struct CppRectangle
        {
            public double X;
            public double Y;
            public double Width;
            public double Height;
        };
        public struct CppCircle
        {
            public double X;
            public double Y;
            public double Radius;
        };
        public struct CppSetting
        {
            /// <summary>
            /// 图片TOP向下偏移ROI的像素值
            /// </summary>
            public int OffSetup;
            /// <summary>
            /// 图片BOTTOM向上偏移ROI的像素值
            /// </summary>
            public int OffSetdown;
            /// <summary>
            /// 是否保存中间结果，0表示不保存，1表示保存
            /// </summary>
            public  int Output;
            /// <summary>
            /// 元件的二值化阈值
            /// </summary>
            public int threshold_element;
            /// <summary>
            /// 齿轮孔的二值化阈值
            /// </summary>
            public int threshold_circle;
        };
        /// <summary>
        /// 因为还要显示在UI界面，所以还需要写一个对应的类实体
        /// </summary>
        public struct CppParameter
        {
            /// <summary>
            /// 物料宽度mm
            /// </summary>
            public double TapeWidth;
            /// <summary>
            /// 搜索矩形
            /// </summary>
            public double SearchRadius;
            /// <summary>
            /// Mark圆的外接圆
            /// </summary>
            public CppCircle Mark;
            /// <summary>
            /// 齿轮孔外接矩形
            /// </summary>
            public CppRectangle circle;
            /// <summary>
            /// 元件孔外接矩形
            /// </summary>
            public CppRectangle element;
            public int X1;
            public int X2;
        };

        public struct MarkResult
        {
            public CppCircle MARK;
            public int X1;
            public int X2;
            public int Success;
        };

       public struct CppPoint
        {
            public double X;
            public double Y;
        };
        public struct PointsResult
        {
            public CppPoint P0;
            public CppPoint P1;
            public CppPoint P2;
            public CppPoint P3;
            public CppPoint P4;
            public CppPoint P5;
            public CppPoint P6;
            public CppPoint P7;
            public CppPoint P8;
        };
        public struct CppMatrix
        {
            public double item1;
            public double item2;
            public double item3;
            public double item4;

            public double item5;
            public double item6;
            public double item7;
            public double item8;
            public double item9;
        }
    }
}
