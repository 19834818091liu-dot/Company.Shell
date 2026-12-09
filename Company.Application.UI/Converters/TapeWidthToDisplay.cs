using Company.Core.Enums;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace Company.Application.UI.Converters
{
    /// <summary>
    /// 去除下划线
    /// </summary>
    public class TapeWidthToDisplay : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TapeWidth tapeWidth)
            {
                return tapeWidth.ToString().TrimStart('_');     //_8mm变为8mm
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
