using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
    }
}
