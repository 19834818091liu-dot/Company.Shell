using Company.Application.Share.Enums;
using Company.Core.Enums;
using Company.Core.Models;
using Company.DataBase.Base.Models;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Company.Application.Share.Run
{
    public class TaskParameter:ReactiveObject
    {
       private readonly object locker = new object();

        public ManualResetEvent TemplateWaiter { get; set; } = new ManualResetEvent(false);   //控制模板线程是否等待
        public ManualResetEvent GlueWaiter { get; set; } = new ManualResetEvent(false);   //控制贴胶线程是否等待
        public ManualResetEvent LinkWaiter { get; set; } = new ManualResetEvent(false);     //判断贴胶是否走到正确的位置
        public CancellationTokenSource mainCancellationTokenSource = new CancellationTokenSource();
        [Reactive]
        public Visibility ShowTemplateRegion { get; set; } = Visibility.Collapsed;
        [Reactive]

        public BitmapGDI TemplateGDI { get; set; }
        /// <summary>
        /// 运行流程提示
        /// </summary>
        [Reactive]
       public ObservableCollection<ProcessEntity> ProcessEntities { get; set; } = new ObservableCollection<ProcessEntity>();
        [Reactive]
        public BomEntity BomEntity { get; set; } 
        /// <summary>
        /// 设备运行状态，默认为停止
        /// </summary>
        [Reactive]
        public RunStatus RunStatus { get; set; } = RunStatus.停止;
        /// <summary>
        /// 是否检空
        /// </summary>
        [Reactive]
       public bool IsCheckEmpty { get; set; }
        /// <summary>
        /// 是否加热
        /// </summary>
        /// 
       [Reactive]
        public bool IsHeat { get; set; }
        /// <summary>
        /// 轨道宽度
        /// </summary>
        [Reactive]
        public TapeWidth TapeWidth { get; set; } = TapeWidth._8mm;
        /// <summary>
        /// 运行模式
        /// </summary>
        [Reactive]
        public RunMode RunMode { get; set; } = RunMode.默认接料;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="trackProcessEntity"></param>
        public void Add(ProcessEntity trackProcessEntity)
        {
            lock(locker)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    ProcessEntities.Add(trackProcessEntity);
                });
            }
        }
        /// <summary>
        /// 添加实体的命令
        /// </summary>
        /// <param name="bomEntity"></param>
        public void Add(BomEntity bomEntity)
        {
            this.BomEntity = bomEntity;
        }
        /// <summary>
        /// 清空上次界面中的流程
        /// </summary>
        public void Clear() 
        {
            lock (locker)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    ProcessEntities.Clear();
                });
            }
        }
        /// <summary>
        /// 重新开始设备运行之前的准备工作
        /// </summary>
        public void Reset()
        {
            mainCancellationTokenSource = new CancellationTokenSource();
            // 重新创建等待信号，都设为未触发
            GlueWaiter = new ManualResetEvent(false);
            LinkWaiter = new ManualResetEvent(false);
            TemplateWaiter = new ManualResetEvent(false);
        }
        public void Cancel()
        {
            mainCancellationTokenSource.Cancel();
            //放行等待信号
            GlueWaiter.Set();
            LinkWaiter.Set();
            TemplateWaiter.Set();
            RunStatus = RunStatus.中止;
            ProcessEntities.ToList().ForEach(x => x.Abort()); //遍历过程集合中的每一个中止命令

        }
    }
}
