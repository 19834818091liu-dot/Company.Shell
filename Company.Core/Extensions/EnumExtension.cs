using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Core.Extensions
{
    public class EnumExtension
    {
        /// <summary>
        /// 把枚举的所有名字转成List<string>
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static List<string> ToString<T>() where T : Enum
        {
            return Enum.GetNames(typeof(T)).ToList();
        }
        /// <summary>
        /// 把枚举的所有值转成List<T>
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static List<T> ToList<T>() where T: Enum
        {
            return  Enum.GetValues(typeof(T)).Cast<T>().ToList();
        }
    }
}
