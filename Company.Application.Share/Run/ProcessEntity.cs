using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;

namespace Company.Application.Share.Run
{
    public class ProcessEntity : ReactiveObject
    {
        public SolidColorBrush SolidColorBrush = new SolidColorBrush(Colors.Green);
        [Reactive]
        public string Content { get; set; }
        [Reactive]
        public double Seconds { get; set; }
        [Reactive]
        public double Percent { get; set; }
        [Reactive]
        public ProcessType ProcessType { get; set; }

        public ProcessEntity(double tatalMilliseconds = 1000 * 30, string content = "")
        {
            if (!string.IsNullOrEmpty(content))
            {
                Content = content;
            }
            //计算耗时
            Task.Factory.StartNew(() =>
            {
                Stopwatch stopwatch = Stopwatch.StartNew();
                while (!(ProcessType == ProcessType.完成 || ProcessType == ProcessType.中止))
                {
                    Thread.Sleep(1);
                    Seconds = stopwatch.ElapsedMilliseconds / 1000.0;    //这里要除以1000.0，确保是double类型的除法，否则会丢失小数部分
                }
            });
            //计算百分比
            Task.Factory.StartNew(() =>
            {
                Stopwatch stopwatch = Stopwatch.StartNew();
                while (!(ProcessType == ProcessType.完成 || ProcessType == ProcessType.中止))
                {
                    Thread.Sleep(1);
                    Percent = stopwatch.ElapsedMilliseconds / tatalMilliseconds *100.0;
                    if (Percent >= 99.99)
                    {
                        Percent = 99.99;
                    }

                }
                if (ProcessType == ProcessType.完成)
                {
                    Percent = 100.0;
                }
            });
        }
        public void Abort(string content = "")
        {
            if (ProcessType == ProcessType.运行)
            {
                ProcessType = ProcessType.中止;
                if (!string.IsNullOrEmpty(content))
                {
                    Content = content;
                }
            }
        }
        public void Complete(string content = "")
        {
            if (ProcessType == ProcessType.运行)
            {
                ProcessType = ProcessType.完成;
                if (!string.IsNullOrEmpty(content))
                {
                    Content = content;
                }
            }
        }
    }
}
