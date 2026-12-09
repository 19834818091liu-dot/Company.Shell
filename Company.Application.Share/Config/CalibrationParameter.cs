using Company.Core.Enums;
using Company.Core.MVVM;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Company.Core.Models.CppStruct;

namespace Company.Application.Share.Config
{
    public class CalibrationParameter:ObservableObject
    {
        /// <summary>
        /// 左相机像素与毫米当量
        /// </summary>
        public double LeftPixelToMillimeter { get; set; }
        /// <summary>
        /// 右相机像素与毫米当量
        /// </summary>
        public double RightPixelToMillimeter { get; set; }

        /// <summary>
        /// 左剪切位距离
        /// </summary>
        public double LeftCutmm { get; set; }
        /// <summary>
        /// 右剪切位距离
        /// </summary>
        public double RightCutmm { get; set; }
        /// <summary>
        /// 左剪切位偏移量
        /// </summary>
        public double LeftCutOffsetmm { get; set; }
        /// <summary>
        /// 右剪切位偏移量
        /// </summary>
        public double RightCutOffsetmm { get; set; }
        /// <summary>
        /// 左接料位
        /// </summary>
        public float LeftLinkPosition { get; set; }
        /// <summary>
        /// 右接料位
        /// </summary>
        public float RightLinkPosition { get; set; }
        /// <summary>
        /// //左相机MARK相关标定参数
        /// </summary>
        private Dictionary<TapeWidth,CppParameter> _leftCameraParameter = new Dictionary<TapeWidth, CppParameter>()
        {
            { TapeWidth._8mm,new CppParameter(){TapeWidth = (double)TapeWidth._8mm} },
             { TapeWidth._12mm,new CppParameter(){TapeWidth = (double)TapeWidth._12mm} },
              { TapeWidth._16mm,new CppParameter(){TapeWidth = (double)TapeWidth._16mm} },
               { TapeWidth._24mm,new CppParameter(){TapeWidth = (double)TapeWidth._24mm} },
        };
        public Dictionary<TapeWidth, CppParameter> LeftCameraParameter
        {
            get { return _leftCameraParameter; }
            set { _leftCameraParameter = value; OnPropertyChanged(); }
        
        }
        //右相机MARK相关标定参数
        private Dictionary<TapeWidth, CppParameter> rightCameraParameter = new Dictionary<TapeWidth, CppParameter>()
        {
            {TapeWidth._8mm, new CppParameter(){TapeWidth=(double)TapeWidth._8mm} },
            {TapeWidth._12mm, new CppParameter{TapeWidth=(double)TapeWidth._12mm} },
            {TapeWidth._16mm, new CppParameter{TapeWidth=(double)TapeWidth._16mm} },
            {TapeWidth._24mm, new CppParameter{TapeWidth=(double)TapeWidth._24mm} },
        };

        /// <summary>
        /// 右相机MARK相关标定参数
        /// </summary>
        public Dictionary<TapeWidth, CppParameter> RightCameraParameter
        {
            get { return rightCameraParameter; }
            set { rightCameraParameter = value; OnPropertyChanged(); }
        }

        public PointsResult LeftImagePoints { get; set; }
       public PointsResult RightImagePoints { get; set; }
       public PointsResult LeftWorldPoints { get; set; }
       public PointsResult RightWorldPoints { get; set; }

        public CppMatrix LeftMatrix { get; set; }
        public CppMatrix RightMatrix { get; set; }
    }
}
