using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.DataBase.Base.Models
{
    /// <summary>
    /// 物料实体
    /// </summary>
    [Table(nameof(BomEntity))]
    public class BomEntity:EntityBase
    {
        /// <summary>
        /// 物料名称
        /// </summary>
        [Reactive]
        public string Name { get; set; }
        /// <summary>
        /// 型号
        /// </summary>
        [Reactive]
        public string Model { get; set; }
        /// <summary>
        /// 料带宽度
        /// </summary>
        [Reactive]
        public int TapeWidth { get; set; }
        /// <summary>
        /// 标准值
        /// </summary>
        [Reactive]
        public double StandardValue { get; set; }
        /// <summary>
        /// 精度
        /// </summary>
        [Reactive]
        public double Precision { get; set; }
        /// <summary>
        /// 精度上限
        /// </summary>
        [Reactive]
        public double UpLimit { get; set; }
        /// <summary>
        /// 精度下限
        /// </summary>
        [Reactive]
        public double DownLimit { get; set; }
        /// <summary>
        /// 工作模式
        /// </summary>
        [Reactive]
        public string RunMode { get; set; }

        /// <summary>
        /// 外键实体，不要映射到数据库
        /// </summary>
        [NotMapped]
        [Reactive]
        public ElementEntity Child { get; set; }
        /// <summary>
        /// 实测值
        /// </summary>
        [NotMapped]
        [Reactive]
        public double Value { get; set; }

        /// <summary>
        /// 实际测量结果
        /// </summary>
        [NotMapped]
        [Reactive]
        public string Result { get; set; }
    }
}
