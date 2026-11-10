// pch.cpp: 与预编译标头对应的源文件

#include "pch.h"

// 当使用预编译的头时，需要使用此源文件，编译才能成功。
int TestGetNumber(int number)
{
	number += 1;
	return number;
}

#include "pch.h"
#include <opencv2/opencv.hpp>
#include <opencv2/highgui/highgui.hpp>
#include <opencv2/imgproc/imgproc.hpp>
#include <chrono>
#include <string>
#include <fstream>
#include <iostream>

using namespace Company;
using namespace cv;
using namespace std;

/// <summary>
/// 相机标定
/// </summary>
/// <param name="src_Image">原图</param>
/// <param name="cppSetting">相机参数</param>
/// <param name="cppRectangle">选框区域</param>
/// <returns></returns>
double CameraCalibrate(const ImageU8C1& src_Image, CppSetting cppSetting, CppRectangle cppRectangle)
{
	if (cppRectangle.Width == 0 || cppRectangle.Height == 0)	
	{
		return 0;
	}
	if (cppRectangle.X + cppRectangle.Width > src_Image.Width)
		return 0;
	if (cppRectangle.Y + cppRectangle.Height > src_Image.Height)
		return 0;
	double result = 0;
	Scalar blueColor(255, 0, 0);   //蓝色
	Mat src = ImageU8C1ToMat(src_Image).clone();     //对原图转换为单通道图像并复制
	Mat jpg = ImageU8C1ToMat(src_Image).clone();     //对原图转换为单通道图像并复制
	cvtColor(jpg, jpg, COLOR_GRAY2BGR);              //转换为三通道彩色图像
	//图像预处理
	threshold(src, src, 0, 255, THRESH_BINARY_INV | THRESH_OTSU);      //自动阈值二值化反向处理
	Mat element = getStructuringElement(MORPH_ELLIPSE, Size(5,5));  //获取结构元素
	morphologyEx(src,src,MORPH_OPEN,element);
	imwrite("_cameraCalibrate_threshold.bmp", src);         //获取处理后的图像

	//根据选框寻找齿轮孔
	Rect roi_circle(cppRectangle.X, cppRectangle.Y, cppRectangle.Width, cppRectangle.Height);
	Mat bmp_circle = src(roi_circle);
	Mat jpg_circle = jpg(roi_circle);
	vector<vector<Point>> contours_circle;      //轮廓集合
	vector<Vec4i> hierarchy_circle;            //轮廓层级
	findContours(bmp_circle, contours_circle, hierarchy_circle, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));
	drawContours(bmp_circle, contours_circle, -1, blueColor);
	imwrite("_cameraCalibrate_contours.bmp", bmp_circle);         //获取处理后的图像


	//遍历和排除非目标轮廓
	vector<Point> points;
	for (size_t i = 0; i < contours_circle.size(); i++)
	{
		Rect outsideRect = boundingRect(contours_circle[i]);
		if (outsideRect.width > roi_circle.width *0.95)
		{
			continue;          //意思是这个轮廓为最外层的外接矩形，排除掉
		}
		RotatedRect rect = fitEllipse(contours_circle[i]);
		float w = rect.size.width;
		float h = rect.size.height;
		Point center = rect.center;
		auto area = rect.size.area();
		if (area < 9000 || area > 15000)
			continue;
		float angle = 4 * CV_PI * area / (pow(w + h, 2));   //计算圆度
		if (angle < 3)
			continue;
		float radius = sqrt(area / 3.14);
		points.push_back(center);
	}
	if (points.size() > 1)
	{
		double sum = 0;
		for (size_t i = 1; i < points.size(); i++)
		{
			sum += abs(points[i].y - points[i - 1].y);
		}	
		sum /= (points.size() - 1);
		result = sum;
	}
	return result;
}