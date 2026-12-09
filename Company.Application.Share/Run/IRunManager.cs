using Company.DataBase.Base.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Run
{
    public interface IRunManager
    {
        TaskParameter TaskParameter { get; }
        string Message { get; }
        Task RunAsync(BomEntity entity = null);
        Task StopAsync();
    }
}
