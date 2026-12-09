using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Run
{
    public interface IConnector
    {
        /// <summary>
        /// 开始异步运行
        /// </summary>
        /// <returns></returns>
        Task<RunResult> RunAsync();
    }
}
