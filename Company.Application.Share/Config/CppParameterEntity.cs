using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Share.Config
{
    public class CppParameterEntity : ReactiveObject
    {
        /// <summary>
        /// 物料宽度mm
        /// </summary>
        [Reactive]
        public double TapeWidth { get; set; }
        /// <summary>
        /// MARK点搜索半径
        /// </summary>
        [Reactive]
        public double SearchRadius { get; set; }
        /// <summary>
        /// Mark点坐标
        /// </summary>
        [Reactive]
        public CppCircleEntity Mark { get; set; }
        /// <summary>
        /// 齿轮孔搜索区域
        /// </summary>
        [Reactive]
        public CppRectangleEntity Circle { get; set; }
        /// <summary>
        /// 元件孔搜索区域
        /// </summary>
        [Reactive]
        public CppRectangleEntity Element { get; set; }
        /// <summary>
        /// 从图像左到右的第1条竖线的X坐标 
        /// </summary>
        [Reactive]
        public int X1 { get; set; }
        /// <summary>
        ///  从图像左到右的第2条竖线的X坐标 
        /// </summary>
        [Reactive]
        public int X2 { get; set; }
    }

    public class CppCircleEntity : ReactiveObject
    {
        [Reactive]
        public double X { get; set; }
        [Reactive]
        public double Y { get; set; }
        [Reactive]
        public double Radius { get; set; }
    }

    public class CppRectangleEntity : ReactiveObject
    {
        [Reactive]
        public double X { get; set; }
        [Reactive]
        public double Y { get; set; }
        [Reactive]
        public double Width { get; set; }
        [Reactive]
        public double Height { get; set; }
    }
    public static class  CalibrationParameterExtension
    {
        /// <summary>
        /// cppParameter转换为CppParameterEntity
        /// </summary>
        /// <param name="cppParameter"></param>
        /// <returns></returns>
        public static CppParameterEntity ToCppParameterEntity(this CppParameter cppParameter)
        {
            CppParameterEntity cppParameterEntity = new CppParameterEntity
            {
                TapeWidth = cppParameter.TapeWidth,
                SearchRadius = cppParameter.SearchRadius,
                Mark = new CppCircleEntity
                {
                    X = cppParameter.Mark.X,
                    Y = cppParameter.Mark.Y,
                    Radius = cppParameter.Mark.Radius
                },
                Circle = new CppRectangleEntity
                {
                    X = cppParameter.circle.X,
                    Y = cppParameter.circle.Y,
                    Width = cppParameter.circle.Width,
                    Height = cppParameter.circle.Height
                },
                Element = new CppRectangleEntity
                {
                    X = cppParameter.element.X,
                    Y = cppParameter.element.Y,
                    Width = cppParameter.element.Width,
                    Height = cppParameter.element.Height
                },
                X1 = cppParameter.X1,
                X2 = cppParameter.X2
            };
            return cppParameterEntity;
        }
        public static CppParameter ToCppParameter(this CppParameterEntity cppParameterEntity)
        {
            CppParameter cppParameter = new CppParameter
            {
                TapeWidth = cppParameterEntity.TapeWidth,
                SearchRadius = cppParameterEntity.SearchRadius,
                Mark = new CppCircle
                {
                    X = cppParameterEntity.Mark.X,
                    Y = cppParameterEntity.Mark.Y,
                    Radius = cppParameterEntity.Mark.Radius
                },
                circle = new CppRectangle
                {
                    X = cppParameterEntity.Circle.X,
                    Y = cppParameterEntity.Circle.Y,
                    Width = cppParameterEntity.Circle.Width,
                    Height = cppParameterEntity.Circle.Height
                },
                element = new CppRectangle
                {
                    X = cppParameterEntity.Element.X,
                    Y = cppParameterEntity.Element.Y,
                    Width = cppParameterEntity.Element.Width,
                    Height = cppParameterEntity.Element.Height
                },
                X1 = cppParameterEntity.X1,
                X2 = cppParameterEntity.X2
            };
            return cppParameter;
        }
    }
}
