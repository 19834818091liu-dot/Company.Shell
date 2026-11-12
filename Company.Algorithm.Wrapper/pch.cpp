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
/// 向图片写入文字
/// </summary>
/// <param name="src">原图</param>
/// <param name="point">文字位置</param>
/// <param name="text">文字内容</param>
/// <param name="fontScale">字体缩放比例</param>
void Write(const Mat& src, Point point, string text, double fontScale = 1, Scalar color = Scalar(0, 0, 255)) {
	int fontFace = FONT_HERSHEY_SIMPLEX;   //字体类型
	int thickness = 2;
	int lineType = LINE_AA;//抗锯齿线
	putText(src, text, point, fontFace, fontScale, color, thickness, lineType);   //在图片上写入文字
}
/// <summary>
/// 保存Mat图像到本地
/// </summary>
/// <param name="src">原图</param>
/// <param name="name">文件名</param>
/// <param name="direction">相机位置</param>
void SaveBitmap(const Mat src, string name, int direction)
{
	string filename;
	auto now = std::chrono::system_clock::now();
std:chrono::system_clock::duration duration = now.time_since_epoch();
	string now_str = to_string(std::chrono::duration_cast<std::chrono::seconds>(duration).count());
	if (direction == 0) {
		filename = "Images/_left_" + name + "_" + now_str + ".bmp";
	}
	else if (direction == 1) {
		filename = "Images/_right_" + name + "_" + now_str + ".bmp";
	}
	else {
		return;//不保存 
	}
	imwrite(filename, src);
}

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
MarkResult FindMark(const ImageU8C1& src_image, ImageU8C3& jpg_image, CppSetting cppSetting)
{
	MarkResult result{};
	Mat src = ImageU8C1ToMat(src_image);
	Mat jpg = src.clone();
	cvtColor(jpg,jpg,COLOR_GRAY2BGR);       //转成彩色图像
	//图像预处理
	threshold(src, src, 0, 255, THRESH_BINARY | THRESH_OTSU);      //自动阈值二值化处理
	GaussianBlur(src,src,Size(9,9),2,2);          //高斯模糊
	Mat element = getStructuringElement(MORPH_ELLIPSE, Size(5, 5));  //获取结构元素
	morphologyEx(src, src, MORPH_OPEN, element);
	imwrite("_findMark_threshold.bmp", src);         //获取处理后的图像
	vector<Vec3f> circles;      //意思是有多少个圆，每个圆有三个float参数，分别是圆心的X坐标、圆心的Y坐标和半径
	double dp = 2.0;   //累加器分辨率与图像分辨率的反比，霍夫空间分辨率是原图的1/2，加速用
	int minDist = 100;//最小距离
	double param1 = 100;//Canny边缘检测高阈值
	double param2 = 100;//Hough变换高阈值
	int minRadius = 30;//最小半径
	int maxRadius = 80;//最大半径
	Rect roi_mark(0, cppSetting.OffSetup, src_image.Width - 1, src_image.Height - (cppSetting.OffSetup + cppSetting.OffSetdown) - 1);
	Mat bmp = src(roi_mark);
	//HoughCircles(图像, 输出圆数组, 检测方法（霍夫梯度法）, dp, 最小圆间距, Canny高阈值, 累加器阈值, 最小半径, 最大半径);
	HoughCircles(bmp, circles, HOUGH_GRADIENT, dp, minDist, param1, param2, minRadius, maxRadius);
	//因为每一台相机只有一个MARK点，所以只取第一个圆
	if (circles.size() == 1) {
		//在jpg上画出圆心和圆，并写出坐标cvRound(circles[0][0])：圆心X坐标，cvRound(circles[0][1])：圆心Y坐标，cvRound(circles[0][2])：半径
		Point center(cvRound(circles[0][0]), cvRound(circles[0][1]) + cppSetting.OffSetup);
		int radius = cvRound(circles[0][2]);
		//circle(画在哪, 圆心, 半径, 颜色, 线宽, 线型, 坐标偏移);画绿色圆心
		circle(jpg, center, 3, Scalar(0,255,0), -1, 8, 0);
		//这里的Scalar(155, 50, 255)是BGR颜色空间的颜色值，可以根据需要修改为其他颜色，3:表示圆的线宽，8:表示连通，0:表示不使用偏移，画空心紫圆
		circle(jpg, center, radius, Scalar(155, 50, 255), 3, 8, 0);
		Write(jpg, Point(center.x, center.y + 100), "(" + to_string(center.x) + "," + to_string(center.y) + ")");   //结果显示
		//string filename = "Find_mark_" + to_string(center.x) + "_" + to_string(center.y) + ".bmp";
		imwrite("_findMark_jpg.bmp", jpg);//保存3通道区域图
		result.MARK.X = center.x;
		result.MARK.Y = center.y;
		result.MARK.Radius = radius;
		result.Success = 1; //1表示成功找到MARK点          
	}
	//找两条竖线
	CppRectangle rectangle{};
	Rect Roi(0, 900, src_image.Width - 1, 600);
	Mat image = src(Roi);
	imwrite("_findMark_rectangle.bmp", image);
	vector<Rect> results;
	vector<vector<Point>> contours;
	vector<Vec4i> hierarchy;
	findContours(image,contours,hierarchy,RETR_EXTERNAL,CHAIN_APPROX_SIMPLE);       //找到轮廓集合
	for (int i = 0; i < contours.size(); i++)
	{
		Rect box = boundingRect(contours[i]);      //获取当前轮廓的边界框，外接矩形
		if (box.height < 600 * 0.99)
			continue;
		int pixel = 10;
		box.x += pixel;
		box.width -= pixel * 2;
		rectangle.X = box.x;
		rectangle.Y = box.y + Roi.y;
		rectangle.Height = box.height;
		rectangle.Width = box.width;
		result.X1 = rectangle.X;
		result.X2 = rectangle.X + rectangle.Width;
		Rect rect(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
		cv::rectangle(jpg, rect, Scalar(0, 0, 255), 5);//画出找到的矩形
		break;
	}
	memcpy(jpg_image.IntPtr,jpg.data,jpg.total() * jpg.elemSize());
	imwrite("_findmark_jpg_end.bmp", jpg);//保存3通道区域图
	return result;
}
/// <summary>
/// 查找标定点坐标
/// </summary>
/// <param name="src_image"></param>
/// <param name="jpg_image"></param>
/// <param name="cppSetting"></param>
/// <param name="cppRect">选框</param>
/// <param name="direction"></param>
/// <returns></returns>
PointsResult Find_Points(const ImageU8C1& src_image, ImageU8C3& jpg_image, CppSetting cppSetting, CppRectangle cppRect, int direction)
{
	

	PointsResult result{};
	Scalar blueColor = Scalar(255, 0, 0);
	Scalar greenColor = Scalar(0, 255, 0);
	Scalar redColor = Scalar(0, 0, 255);
	Scalar whiteColor = Scalar(255, 255, 255);
	Scalar blackColor = Scalar(0, 0, 0);

	Mat src = ImageU8C1ToMat(src_image).clone();
	Mat jpg = ImageU8C1ToMat(src_image).clone();
	cvtColor(jpg,jpg,COLOR_GRAY2BGR);
	imwrite("_FindPoint_full.bmp", jpg);    // ← 加这行,保存完整图
	//图像预处理
	threshold(src, src, 0, 255, THRESH_BINARY | THRESH_OTSU);      //自动阈值二值化处理
	Mat element = getStructuringElement(MORPH_ELLIPSE, Size(5, 5));  //获取结构元素
	morphologyEx(src, src, MORPH_OPEN, element);
	//定义ROI
	Rect bmp_roi(cppRect.X, cppRect.Y, cppRect.Width, cppRect.Height);
	Mat bmp = src(bmp_roi);
	Mat jpg_ = jpg(bmp_roi);
	//轮廓检测
	vector<vector<Point>> contours;
	vector<Vec4i> hierachy;
	findContours(bmp,contours,hierachy,RETR_EXTERNAL,CHAIN_APPROX_SIMPLE,Point(0,0));
	drawContours(jpg_, contours, -1, greenColor,3);
	imwrite("_FindPoint_jpg.bmp",jpg_);
	//轮廓筛选
	vector<vector<Point>> dest_contours;
	for (int i = 0; i < contours.size(); i++)
	{
		double area = contourArea(contours[i]);         //轮廓面积
		Rect rect = boundingRect(contours[i]);           //外接矩形
		if (area < 100 || rect.area() < 500)    //排除小面积
			continue;
		if (rect.width > bmp_roi.width * 0.95)
			continue;
		dest_contours.push_back(contours[i]);

	}
	//凸包计算
	vector<vector<Point>> convexs(dest_contours.size());
	vector<Rect> rects;          //外接矩形的集合
	for (int i = 0; i < dest_contours.size(); i++)
	{
		convexHull(dest_contours[i],convexs[i],false,true);
		Rect rect = boundingRect(convexs[i]);
		rect.x += cppRect.X;
		rect.y += cppRect.Y;
		rects.push_back(rect);
	}
	//寻找每个轮廓的中心坐标
	vector<Point> points;
	for (int i = 0; i < rects.size(); i++)
	{
		Point center(rects[i].x + rects[i].width / 2, rects[i].y + rects[i].height / 2); //中心坐标
		points.push_back(center);
		circle(jpg, center, 4, redColor, -1);//画中心点
		Write(jpg, Point(center.x + 30, center.y), "[" + to_string(i) + "]" + to_string(center.x) + "," + to_string(center.y), 1);//写坐标值
	}
	imwrite("_FindPoint_jpg2.bmp", jpg);
	if (points.size() > 4)
	{
		result.P0.X = points[0].x;
		result.P0.Y = points[0].y;
		result.P1.X = points[1].x;
		result.P1.Y = points[1].y;
		result.P2.X = points[2].x;
		result.P2.Y = points[2].y;
		result.P3.X = points[3].x;
		result.P3.Y = points[3].y;
		//如果找到5个点，填P0-P5
		if (points.size() >= 5) {
			result.P4.X = points[4].x;
			result.P4.Y = points[4].y;
		}
		if (points.size() >= 6) {
			result.P5.X = points[5].x;
			result.P5.Y = points[5].y;
		}
		if (points.size() >= 7) {
			result.P6.X = points[6].x;
			result.P6.Y = points[6].y;
		}
		if (points.size() >= 8) {
			result.P7.X = points[7].x;
			result.P7.Y = points[7].y;
		}
		if (points.size() >= 9) {
			result.P8.X = points[8].x;
			result.P8.Y = points[8].y;
		}
		

		Write(jpg, Point(src_image.Width / 2, src_image.Height / 2), "OK", 8);
	}
	else {
		Write(jpg, Point(src_image.Width / 2, src_image.Height / 2), "NG", 8);
	}
	if (cppSetting.Output == 1) {
		SaveBitmap(jpg, "find_point", direction);//保存图像到本地
	}
	memcpy(jpg_image.IntPtr,jpg.data,jpg.total()*jpg.elemSize());         //将jpg复制到jpg_image，用于在UI上显示内容
	return result;
}
/// <summary>
/// 计算得到单应性矩阵
/// </summary>
/// <param name="image_Points"></param>
/// <param name="world_Points"></param>
/// <returns></returns>
CppMatrix FindMatrix(PointsResult image_points, PointsResult world_points)
{
	CppMatrix result{};
	vector<Point2f> srcPoints;   //6个像素坐标
	srcPoints.push_back(Point2f(image_points.P0.X, image_points.P0.Y));
	srcPoints.push_back(Point2f(image_points.P1.X, image_points.P1.Y));
	srcPoints.push_back(Point2f(image_points.P2.X, image_points.P2.Y));
	srcPoints.push_back(Point2f(image_points.P3.X, image_points.P3.Y));
	srcPoints.push_back(Point2f(image_points.P4.X, image_points.P4.Y));
	srcPoints.push_back(Point2f(image_points.P5.X, image_points.P5.Y));

	vector<Point2f> dstPoints;   //6个机械坐标
	dstPoints.push_back(Point2f(world_points.P0.X, world_points.P0.Y));
	dstPoints.push_back(Point2f(world_points.P1.X, world_points.P1.Y));
	dstPoints.push_back(Point2f(world_points.P2.X, world_points.P2.Y));
	dstPoints.push_back(Point2f(world_points.P3.X, world_points.P3.Y));
	dstPoints.push_back(Point2f(world_points.P4.X, world_points.P4.Y));
	dstPoints.push_back(Point2f(world_points.P5.X, world_points.P5.Y));
	Mat homography = findHomography(srcPoints, dstPoints, RANSAC, 3.0);//返回3*3矩阵
	if (!homography.empty()) {
		vector<double> matrix(9);
		for (size_t i = 0; i < 3; i++)
		{
			for (size_t j = 0; j < 3; j++)
			{
				matrix[i * 3 + j] = homography.at<double>(i, j);
			}
		}
		result.item1 = matrix[0];
		result.item2 = matrix[1];
		result.item3 = matrix[2];
		result.item4 = matrix[3];
		result.item5 = matrix[4];
		result.item6 = matrix[5];
		result.item7 = matrix[6];
		result.item8 = matrix[7];
		result.item9 = matrix[8];
	}
	return result;
}