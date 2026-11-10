using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static Company.Core.Models.CppStruct;

namespace Company.Core
{
    /// <summary>
    /// Rect扩展方法
    /// </summary>
    public static class RectExtension
    {
        public static CppRectangle ToCppRectangle(this Rect rect)
        {
            CppRectangle cppRectangle = new CppRectangle();
            cppRectangle.X = rect.X;
            cppRectangle.Y = rect.Y;
            cppRectangle.Width = rect.Width;
            cppRectangle.Height = rect.Height;
            return cppRectangle;
        }
    }
}
