using Company.DataBase.Base.Models;
using Company.Hardware.Briage.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Run
{
    public interface IBridgeManager
    {
        double Value { get; set; }
        IBridge Bridge { get; set; }

        double Trigger(BomEntity bomEntity);
    }
}
