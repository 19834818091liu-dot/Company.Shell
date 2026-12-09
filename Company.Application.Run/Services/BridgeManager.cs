using Company.Application.Share.Run;
using Company.Core.Enums;
using Company.DataBase.Base.Models;
using Company.Hardware.Briage.Base;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Run.Services
{
    public class BridgeManager :ReactiveObject, IBridgeManager
    {
        [Reactive]
        public double Value { get; set ; }
        public IBridge Bridge { get ; set ; }
        public BridgeManager(IBridge bridge)
        {
            Bridge = bridge ;
        }
        /// <summary>
        /// 电桥触发测量
        /// </summary>
        /// <param name="bomEntity"></param>
        /// <returns></returns>
        public double Trigger(BomEntity bomEntity)
        {
            if(bomEntity != null && bomEntity.Child != null)
            {
                int elementType = 0;
                int range = 0;
                if (bomEntity.Child.ElementType == (int)ElementType.电阻)
                {
                    elementType = 0;

                }
                else if (bomEntity.Child.ElementType == (int)ElementType.电容)
                {
                    elementType = 1;
                }
                string data = Bridge.Trigger();    //电桥测量的值一般是ASCII码值,需要转换
                //模拟转换过程
                Value = new Random().NextDouble() + 10;   //返回的是一个10.x-11.x的随机数

            }
            return Value;
        }
    }
}
