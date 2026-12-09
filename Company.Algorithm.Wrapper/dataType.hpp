#pragma once
#include <opencv2/opencv.hpp>

namespace Company
{
	/// <summary>
	/// 这里要和c#中的字段顺序保持一致，否则会出现数据错乱，第一个为指针，后面为宽高
	/// </summary>
	struct ImageU8C1
	{
		uchar* IntPtr;
		int Width;
		int Height;
	};
	struct ImageU8C3
	{
		uchar* IntPtr;
		int Width;
		int Height;
	};

	/// <summary>
	/// ImageU8C1指针转换为opencv的Mat对象
	/// </summary>
	/// <param name="img"></param>
	/// <returns></returns>
	__declspec(dllexport) cv::Mat ImageU8C1ToMat(const ImageU8C1& img) {
		return cv::Mat(img.Height, img.Width, CV_8UC1, img.IntPtr);
	}

	/// <summary>
	/// ImageU8C3指针转换为opencv的Mat对象
	/// </summary>
	/// <param name="img"></param>
	/// <returns></returns>
	__declspec(dllexport) cv::Mat ImageU8C3ToMat(const ImageU8C3& img) {
		return cv::Mat(img.Height, img.Width, CV_8UC3, img.IntPtr);
	}
	struct CppRectangle
	{
		double X;
		double Y;
		double Width;
		double Height;
	};
	struct CppCircle
	{
		double X;
		double Y;
		double Radius;
	};
	struct CppSetting
	{
		/// <summary>
		/// 图片TOP向下偏移ROI的像素值
		/// </summary>
		int OffSetup;
		/// <summary>
		/// 图片BOTTOM向上偏移ROI的像素值
		/// </summary>
		int OffSetdown;
		/// <summary>
		/// 是否保存中间结果，0表示不保存，1表示保存
		/// </summary>
		int Output; 
		/// <summary>
		/// 元件的二值化阈值
		/// </summary>
		int threshold_element;
		/// <summary>
		/// 齿轮孔的二值化阈值
		/// </summary>
		int threshold_circle;
	};
	struct CppParameter
	{
		double TapeWidth;
		/// <summary>
		/// 搜索矩形
		/// </summary>
		double SearchRadius;
		/// <summary>
		/// Mark圆的外接圆
		/// </summary>
		CppCircle Mark;
		/// <summary>
		/// 齿轮孔外接矩形
		/// </summary>
		CppRectangle circle;
		/// <summary>
		/// 元件孔外接矩形
		/// </summary>
		CppRectangle element;
		int X1;
		int X2;
	};
	struct MarkResult
	{
		CppCircle MARK;
		int X1;
		int X2;
		int Success;
	};
	struct CppPoint
	{
		double X;
		double Y;
	};
	struct PointsResult
	{
		CppPoint P0;
		CppPoint P1;
		CppPoint P2;
		CppPoint P3;
		CppPoint P4;
		CppPoint P5;
		CppPoint P6;
		CppPoint P7;
		CppPoint P8;
	};
	struct CppMatrix
	{
		double item1;
		double item2;
		double item3;
		double item4;
		double item5;
		double item6;
		double item7;
		double item8;
		double item9;
	};
	/// <summary>
		/// 检测图片返回结果
		/// </summary>
	struct PrepareResult
	{
		CppRectangle Element1;
		CppRectangle Element2;
		CppCircle Circle1;
		CppCircle Circle2;
		//元件孔的类型:圆孔或者方孔。是否为矩形，0为圆孔，1为方孔
		int IsRect;
	};
	/// <summary>
	   /// 检空返回结果
	   /// </summary>
	struct EmptyResult
	{
		/// <summary>
		/// 元件1外框
		/// </summary>
		CppRectangle Element1;
		CppRectangle Element2;
		/// <summary>
		/// 元件1自身尺寸
		/// </summary>
		CppRectangle InnerBox;
		/// <summary>
		/// 0 = 无料，1=黑带有料，2=白带有料，透明带不需要检空
		/// </summary>
		int Result;
	};
	/// <summary>
	/// 表示元件的内框和外框区域坐标
	/// </summary>
	struct  ElementResult
	{
		CppRectangle InnerBox;
		CppRectangle OuterBox;
	};
}