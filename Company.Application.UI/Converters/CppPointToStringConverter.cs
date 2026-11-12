using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using static Company.Core.Models.CppStruct;

namespace Company.Application.UI.Converters
{
    public class CppPointToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if(value is CppPoint cppPoint )
            {
                return $"({Math.Round(cppPoint.X, 2)},{Math.Round(cppPoint.Y, 2)})";
            }
            return null ;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
