using Company.DataBase.Base.Models;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Run
{
    /// <summary>
    /// 左右元件测量结果
    /// </summary>
    public class RunResult:ReactiveObject
    {
        /// <summary>
        /// 左测量元件结果
        /// </summary>
        [Reactive]
        public BomEntity LeftMeasureResult { get; set; } = new BomEntity();
        /// <summary>
        /// 右测量元件结果
        /// </summary>
        [Reactive]
        public BomEntity RightMeasureResult { get; set; } = new BomEntity();
    }
}
