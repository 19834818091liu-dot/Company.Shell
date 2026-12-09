using Company.DataBase.Base.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.DataBase.Base.Repositories
{
    public interface IElementRepository:IRepository<ElementEntity>
    {
        /// <summary>
        /// 判断元件型号是否存在
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        bool Exists(ElementEntity entity);
    }
}
