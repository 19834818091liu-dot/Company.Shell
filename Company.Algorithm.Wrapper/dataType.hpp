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
}