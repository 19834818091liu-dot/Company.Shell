using Company.Application.Share.Enums;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace Company.Application.UI.Converters
{
    /// <summary>
    /// 因为绑定到了停止按钮上，当设备运行状态时显示停止按钮
    /// </summary>
    public class RunToVisibleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if(value == null) return Visibility.Collapsed;
            if(value is RunStatus runStatus)
            {
                //如果是运行状态，就显示停止按钮，否则就隐藏
                return runStatus == RunStatus.运行 ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
