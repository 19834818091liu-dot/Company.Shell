using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Share.Config
{
    public class SoftwareConfig
    {
        public string Title { get; set; } = "视觉对位运动控制系统";
        public double WindowWidth { get; set; }
        public double WindowHeight { get; set; }

        public float AxisMoveStepMM { get; set; } = 1f;
        public CppSetting CppSetting { get; set; } = new CppSetting() { threshold_circle = 127, threshold_element = 127, OffSetup = 100 };
        /// <summary>
        /// 齿轮孔间距
        /// </summary>
        public float CalibrateInterval { get; set; } = 4f;
    }
}
