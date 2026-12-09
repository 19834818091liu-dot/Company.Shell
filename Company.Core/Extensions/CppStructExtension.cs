using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static Company.Core.Models.CppStruct;

namespace Company.Core.Extensions
{
    public static class CppStructExtension
    {
        /// <summary>
        /// 求矩形中心坐标
        /// </summary>
        /// <param name="rect"></param>
        /// <returns></returns>
        public static CppPoint GetCenter(this CppRectangle rect)
        {
            CppPoint result = new CppPoint();
            result.X = rect.X + rect.Width / 2;
            result.Y = rect.Y + rect.Height / 2;
            return result;
        }
        public static bool IsSuccess(this CppMatrix matrix)
        {
            double result = 0;
            result += matrix.item1;
            result += matrix.item2;
            result += matrix.item3;
            result += matrix.item4;
            result += matrix.item5;
            result += matrix.item6;
            result += matrix.item7;
            result += matrix.item8;
            result += matrix.item9;
            return result != 0;
        }
        /// <summary>
        /// 获取元件的间距，这就是两个元件中心点的Y坐标差值，乘以像素密度
        /// </summary>
        /// <param name="result"></param>
        /// <param name="pixelmm">标定系数</param>
        /// <returns></returns>
        public static int GetElementInterval(this PrepareResult result,double piexlmm)
        {
            double temp = result.Element2.Y - result.Element1.Y;
            temp *= piexlmm;
            return (int)Math.Round(temp);
        }
        /// <summary>
        /// 是否有元件
        /// </summary>
        /// <param name="prepareResult"></param>
        /// <returns></returns>
        public static bool HasElement(this PrepareResult prepareResult)
        {
            if(prepareResult.Element1.Width * prepareResult.Element1.Height > 100 && prepareResult.Element2.Width * prepareResult.Element2.Height > 100)
                return true;
            else
                return false;
        }
        /// <summary>
        /// 是否有齿轮孔，没有齿轮孔表示透明带
        /// </summary>
        /// <param name="prepareResult"></param>
        /// <returns></returns>
        public static bool HasCircle(this PrepareResult prepareResult)
        {
            if(prepareResult.Circle1.X>0 &&　prepareResult.Circle2.X>0)
                return true;
            else
                return false;
        }
        /// <summary>
        /// 获取两个元件之间的中心坐标
        /// </summary>
        /// <param name="emptyResult"></param>
        /// <returns></returns>
        public static Point GetCenter(this EmptyResult emptyResult)
        {
            Point point = new Point();
            point.X = (emptyResult.Element1.X + emptyResult.Element2.X)/ 2;
            point.Y = (emptyResult.Element2.Y + emptyResult.Element1.Y + emptyResult.Element1.Height) / 2;
            return point;
        }
    }
}
