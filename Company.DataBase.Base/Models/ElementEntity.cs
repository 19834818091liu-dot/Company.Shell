using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.DataBase.Base.Models
{
    [Table(nameof(ElementEntity))]
    public class ElementEntity: EntityBase
    {
        /// <summary>
        /// 物料型号
        /// </summary>
        [Reactive]
        public string Model {  get; set; }
        /// <summary>
        /// 元件类型
        /// </summary>
        [Reactive]
        public int ElementType { get; set; }
        /// <summary>
        /// 料带颜色
        /// </summary>
        [Reactive]
        public int Color { get; set; }
        /// <summary>
        /// 探针Z轴下降深度
        /// </summary>
        [Reactive]
        public float Deep {  get; set; }
    }
}
