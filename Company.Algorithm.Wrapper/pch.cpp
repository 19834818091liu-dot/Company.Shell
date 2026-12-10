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
/// 判断外接矩形是不是正方形，使用的是比例容差
/// </summary>
/// <param name="rect">外接矩形</param>
/// <param name="p">比例系数</param>
/// <returns></returns>
bool isSquare(const cv::Rect& rect, double p)
{
	double side1 = static_cast<double>(rect.width);      //宽
	double side2 = static_cast<double>(rect.height);     //高
	double maxLength = max(side1, side2);
	double tolerance = maxLength * p;//计算比例容差 = 最大边长 * 比例，下面传的比例系数为0.05
	double diff = fabs(side1 - side2);//宽高的绝对差值
	return diff <= tolerance;//是否在容差范围内
}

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
/// <summary>
/// 分析图像前2个齿轮孔和元件外框的位置
/// </summary>
/// <param name="src_image">单通道8位原图</param>
/// <param name="jpg_image">返回3通道图</param>
/// <param name="setting">公共参数</param>
/// <param name="param">当前料带宽度的搜索区域参数</param>
/// <param name="pixel_mm">当前相机的标定参数</param>
/// <param name="direction">当前相机安装位置</param>
/// <returns>返回前2个齿轮孔和元件外框的位置</returns>
PrepareResult Prepare(const ImageU8C1& src_image, ImageU8C3& jpg_image, CppSetting setting, CppParameter param, double piexl_mm, int direction)
{
	Scalar greenColor = Scalar(0, 255, 0);//绿色
	Scalar redColor = Scalar(0, 0, 255);//红色
	Scalar blueColor = Scalar(255, 0, 0);//蓝色
	Scalar whiteColor = Scalar(255, 255, 255);//白色
	Scalar blackColor = Scalar(0, 0, 0);//黑色
	Scalar yellowColor = Scalar(255, 255, 0);//黄色
	PrepareResult result{};//返回结果

	Mat src = ImageU8C1ToMat(src_image).clone();    //单通道原图
	Mat jpg = ImageU8C1ToMat(src_image).clone(); //三通道原图
	cvtColor(jpg, jpg, COLOR_GRAY2BGR);           //灰度转换为彩色3通道
	//先寻找两个齿轮孔
	//寻找ROI区域图像，这里指的是齿轮孔所在区域，Circle指的是齿轮孔搜索区域
	Rect roi_circle(param.circle.X, param.circle.Y+setting.OffSetup, param.circle.Width, param.circle.Height-setting.OffSetup);   
	Mat bmp_circle = src.clone()(roi_circle);   //裁剪出齿轮孔的搜索区域
	Mat jpg_circle = jpg(roi_circle);         //裁剪出齿轮孔的搜索区域，这里用的是浅拷贝，在jpg_circle上作画相当于在jpg原图上作画
	rectangle(jpg, roi_circle, yellowColor, 2);//画齿轮孔的搜索区域 

	//图像处理
	threshold(bmp_circle, bmp_circle, setting.threshold_circle, 255, THRESH_BINARY);//二值化
	morphologyEx(bmp_circle, bmp_circle, MORPH_OPEN, getStructuringElement(MORPH_RECT, Size(3, 3)));//开运算，去除斑点
	imwrite("_prepare_morphologyEx.bmp", bmp_circle);    //保存处理后的图像
	imwrite("_prepare_morphologyEx.jpg", jpg_circle);      //保存处理后的彩色图像

	//寻找轮廓
	vector<vector<Point>> circle_contours;    //轮廓集合
	vector<Vec4i> circle_hierachy;              //轮廓层级关系
	findContours(bmp_circle, circle_contours, circle_hierachy, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));
	drawContours(jpg_circle, circle_contours, -1, greenColor);//画所有轮廓
	 imwrite("_prepare_drawContours.jpg", jpg_circle);
	//筛选轮廓，倒着去找
	for (int i = circle_contours.size() - 1; i >= 0; i--)
	{
		if (circle_contours[i].size() < 5)
			continue;
		double area_ = contourArea(circle_contours[i]);//齿轮孔轮廓的面积
		if (area_ < 5000 || area_>20000)
			continue;
		Rect outRect = boundingRect(circle_contours[i]);//轮廓外接矩形
		if (outRect.width >= roi_circle.width * 0.95)
			continue;

		RotatedRect rect = fitEllipse(circle_contours[i]); //拟合椭圆
		float w = rect.size.width;              //椭圆的宽度
		float h = rect.size.height;          
		Point center = rect.center;             //椭圆的中心点
		auto area = rect.size.area();           //椭圆的面积

		float circularity = 4 * CV_PI * area / (pow(w + h, 2));//计算圆度，3.14表示正圆
		if (circularity < 3.0 || area < 9000 || area>20000)
			continue;
		//找齿轮孔的话就是圆度判断以及齿轮孔的面积判断
		//找到的第一个齿轮孔
		if (result.Circle1.X == 0) 
		{
			result.Circle1.X = center.x;
			result.Circle1.Y = center.y + setting.OffSetup;
			result.Circle1.Radius = sqrt(area / 3.14);
			Write(jpg, Point(result.Circle1.X + center.x, result.Circle1.Y),
				to_string((int)center.x) + "," + to_string((int)center.y) + "," + to_string((int)result.Circle1.Radius));
		}
		else 
		{
			result.Circle2.X = center.x;
			result.Circle2.Y = center.y + setting.OffSetup;
			result.Circle2.Radius = sqrt(area / 3.14);
			Write(jpg, Point(result.Circle2.X + center.x, result.Circle2.Y),
				to_string((int)center.x) + "," + to_string((int)center.y) + "," + to_string((int)result.Circle2.Radius));
			break;
		}
	}


	//寻找2个元件框
	Rect roi_element(param.element.X, param.element.Y + setting.OffSetup, param.element.Width, param.element.Height - setting.OffSetup);
	Mat bmp_element = src.clone()(roi_element);
	Mat jpg_element = jpg(roi_element);
	rectangle(jpg, roi_element, yellowColor, 2);//画元件的搜索区域

	//图像处理
	threshold(bmp_element, bmp_element, setting.threshold_element, 255, THRESH_BINARY);//二值化
	morphologyEx(bmp_element, bmp_element, MORPH_OPEN, getStructuringElement(MORPH_RECT, Size(3, 3)));//开运算，去除斑点
	
	//寻找轮廓
	vector<vector<Point>> element_contours; //元件轮廓集合
	vector<vector<Point>> dest_contours;//筛选结果
	vector<Vec4i> element_hierachy;    //元件轮廓层级关系
	findContours(bmp_element, element_contours, element_hierachy, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));
	drawContours(jpg_element, element_contours, -1, greenColor);//画所有轮廓
	imwrite("_prepare_drawContours.jpg", jpg_element);    

	//轮廓筛选
	for (int i = 0; i < element_contours.size(); i++) 
	{
		double area = contourArea(element_contours[i]);//轮廓面积
		Rect rect = boundingRect(element_contours[i]);//外接矩形
		if (area < 100 || rect.area() < 500)//排除小面积
			continue;
		if (rect.width >= roi_element.width * 0.95)//排除大面积
			continue;
		if (rect.width < 25) //最小的元件的像素宽度都不会小于该值
			continue;
		dest_contours.push_back(element_contours[i]);//初步筛选结果推入队列
	}
	drawContours(jpg_element, dest_contours, -1, redColor);//这里画的是初步筛选过的轮廓图
	imwrite("_prepare_drawContours.jpg", jpg_element);

	//凸包计算
	vector<vector<Point>> convexs(dest_contours.size());//筛选结果
	vector<Rect> rects;
	for (size_t i = 0; i < dest_contours.size(); i++)
	{
		convexHull(dest_contours[i], convexs[i], false, true);
		Rect rect = boundingRect(convexs[i]);//凸包外接矩形
		rects.push_back(rect);           //将找到的凸包外接矩形推入队列
	}
	//drawContours(jpg_element, convexs, -1, redColor);//画所有凸包
	
	//凸包外接矩形筛选
	vector<Rect> temp_rects;
	//外层循环选择候选矩形，内层循环判断候选矩形是否被其他矩形包含或与其他矩形相交，如果都没有被包含或相交，则将候选矩形加入最终结果
	for (int i = 0; i < rects.size(); i++)
	{
		bool success = true;
		Rect temp = rects[i];//凸包外接矩形
		Point p1(temp.x, temp.y);//凸包外接矩形左上角
		Point p2(temp.x + temp.width, temp.y + temp.height);//右下角
		for (int j = 0; j < rects.size(); j++)
		{
			Rect item = rects[j];
			Point p3(item.x, item.y);//凸包外接矩形左上角
			Point p4(item.x + item.width, item.y + item.height);//右下角

			//去掉内矩形,temp 整个在 item 里 (4 条件全满足)，如果满足条件的话P1、P2相当于内接矩形
			if (p1.x > p3.x && p1.y > p3.y && p2.x < p4.x && p2.y < p4.y)
			{
				success = false;
				break;
			}
			//否则交集
			else 
			{
				//计算交集的边界
				int left = max(p1.x, p3.x);
				int right = min(p2.x, p4.x);
				int top = max(p1.y, p3.y);
				int bottom = min(p2.y, p4.y);
				if (left < right && top < bottom) {
					//说明有交集，设置边界
					if (temp.area() < item.area()) {
						success = false;
						break;
					}
				}
			}
		}
		if (success) {
			temp_rects.push_back(temp);
		}
	}

	//排除过分小或过分大的矩形
	//使用平均值和标准差来确定合理的面积范围
	//设定阈值[mean -k*stdDev,mean+k*stdDev]，k是常数，通常取1，2，3
	
	//计算总面积
	double totalArea = 0;
	for (int i = 0; i < temp_rects.size(); i++)
	{
		totalArea += temp_rects[i].area();
	}

	//计算平均面积
	double meanArea = totalArea / temp_rects.size();

	double variance = 0;          //把所有矩形的离差平方累加起来。 
	for (const Rect& rect : temp_rects)
	{
		double area = rect.area();
		variance += (area - meanArea) * (area - meanArea);       //(当前矩形的面积-矩形平均面积)开平方再做累加
	}

	double stdDev = sqrt(variance / temp_rects.size());    //标准差
	
	//设定动态阈值(k=1)
	double k = 1.0;
	double minArea = meanArea - k * stdDev;     //最小区域
	double maxArea = meanArea + k * stdDev;

	//过滤矩形:temp_rects 里都是凸包外接矩形(已剔除嵌套/相交)
	vector<Rect> filteredArray;
	for (const Rect& rect : temp_rects) {
		double area = rect.area();
		if (area >= minArea && area <= maxArea) {
			filteredArray.push_back(rect);//筛选结果
		}
	}

	for (int i = 0; i < temp_rects.size(); i++)
	{
		rectangle(jpg_element, temp_rects[i], blueColor, 1);//初筛凸包外接矩形结果
	}
	imwrite("_prepare_drawContours.jpg", jpg_element);
	for (int i = 0; i < filteredArray.size(); i++)
	{
		rectangle(jpg_element, filteredArray[i], redColor, 1);//最终结果
		Write(jpg_element, Point(filteredArray[i].x + filteredArray[i].width / 2 + 10, filteredArray[i].y + filteredArray[i].height / 2), to_string(i));
	}

	imwrite("_prepare_drawContours.jpg", jpg_element);
	int size = filteredArray.size();
	//找元件的话就是圆度判断以及外接矩形近似为正方形
	//获取结果，也就是获取前两个元件,最终返回结果也只取前两个存进 `Element1 / Element2`,但filteredArray保留了全部信息
	for (int i = size - 1; i >= 0; i--)
	{
		Rect rect = filteredArray[i];
		if (result.Element1.X == 0) {
			result.Element1.X = rect.x;
			result.Element1.Y = rect.y + setting.OffSetup;
			result.Element1.Width = rect.width;
			result.Element1.Height = rect.height;
			circle(jpg, Point(param.element.X + result.Element1.X + result.Element1.Width / 2, result.Element1.Y + result.Element1.Height / 2), 5, redColor, -1);//画点
		}
		else 
		{
			result.Element2.X = rect.x;
			result.Element2.Y = rect.y + setting.OffSetup;
			result.Element2.Width = rect.width;
			result.Element2.Height = rect.height;
			RotatedRect rotatedRect = fitEllipse(convexs[i]);   //拟合椭圆，圆度判断 
			float w = rotatedRect.size.width;
			float h = rotatedRect.size.height;
			Point center = rotatedRect.center;
			auto area = rotatedRect.size.area();
			float circularity = 4 * CV_PI * area / (pow(w + h, 2));//计算圆度，3.14表示正圆
			//判断元件孔是圆形还是矩形，如果圆度大于3.0且外接矩形近似为正方形，则认为是圆形，否则认为是矩形
			if (circularity > 3.0 && isSquare(rect, 0.05))
			{
				result.IsRect = 0;//元件孔是圆形
			}
			else 
			{
				result.IsRect = 1;//元件孔是矩形
			}
			break;
		}
	}

	//画元件外接矩形结果
	for (int i = 0; i < filteredArray.size(); i++)
	{
		Rect r = filteredArray[i];
		Write(jpg, Point(src_image.Width/2, filteredArray[i].y + +setting.OffSetup), to_string(r.x) + "," + to_string(r.y) + "," + to_string(r.width) + "," + to_string(r.height));
	}
	


	Point p1(param.circle.X + result.Circle1.X, result.Circle1.Y);             //第一个齿轮孔的中心点
	Point p2(param.circle.X + result.Circle2.X, result.Circle2.Y);             
	circle(jpg, p1, result.Circle1.Radius, redColor, 2);//画圆
	circle(jpg, p2, result.Circle2.Radius, redColor, 2);//画圆
	circle(jpg, p1, 5, redColor, -1);//画点
	circle(jpg, p2, 5, redColor, -1);//画点

	imwrite("_prepare_end.jpg", jpg);
	memcpy(jpg_image.IntPtr, jpg.data, jpg.total() * jpg.elemSize());//将jpg复制到jpg_image，可以显示到UI上

	return result;
}
/// <summary>
/// 根据指定元件区域寻找内框和外框区域，得到的结果是像素坐标
/// </summary>
/// <param name="src_image"></param>
/// <param name="jpg_image"></param>
/// <param name="setting"></param>
/// <param name="param"></param>
/// <param name="cppRect"></param>
/// <param name="direction"></param>
/// <returns></returns>
ElementResult FindElement(const ImageU8C1& src_image, ImageU8C3& jpg_image, CppSetting setting, CppParameter param, CppRectangle cppRect, int direction)
{
	Scalar greenColor = Scalar(0, 255, 0);//绿色
	Scalar redColor = Scalar(0, 0, 255);//红色
	Scalar blueColor = Scalar(255, 0, 0);//蓝色
	Scalar whiteColor = Scalar(255, 255, 255);//白色
	Scalar blackColor = Scalar(0, 0, 0);//黑色
	Scalar yellowColor = Scalar(255, 255, 0);//黄色
	ElementResult result{};
	Mat src = ImageU8C1ToMat(src_image).clone();
	Mat jpg = ImageU8C1ToMat(src_image).clone();
	cvtColor(jpg, jpg, COLOR_GRAY2BGR);

	//寻找1个元件,根据cppRect对象
	Rect roi_element(param.element.X, param.element.Y + setting.OffSetup, param.element.Width, param.element.Height - setting.OffSetup);
	Mat bmp_element = src.clone()(roi_element);
	Mat jpg_element = jpg(roi_element);
	rectangle(jpg, roi_element, yellowColor, 2);//画元件的搜索区域

	//图像处理
	threshold(bmp_element, bmp_element, setting.threshold_element, 255, THRESH_BINARY);//二值化
	morphologyEx(bmp_element, bmp_element, MORPH_OPEN, getStructuringElement(MORPH_RECT, Size(3, 3)));//开运算，去除斑点

	//寻找轮廓
	vector<vector<Point>> element_contours;
	vector<vector<Point>> dest_contours;//筛选结果
	vector<Vec4i> element_hierachy;
	findContours(bmp_element, element_contours, element_hierachy, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));
	drawContours(jpg_element, element_contours, -1, greenColor);//画所有轮廓
	imwrite("_prepare_drawContours.jpg", jpg_element);

	//轮廓筛选
	for (int i = 0; i < element_contours.size(); i++)
	{
		double area = contourArea(element_contours[i]);//轮廓面积
		Rect rect = boundingRect(element_contours[i]);//外接矩形
		if (area < 100 || rect.area() < 500)//排除小面积
			continue;
		if (rect.width >= roi_element.width * 0.95)//排除大面积
			continue;
		if (rect.width < 25) //最小的元件的像素宽度都不会小于该值
			continue;
		dest_contours.push_back(element_contours[i]);//初步筛选结果
	}

	//寻找与cppRect最接近的元件位置
	int index = -1;
	int min = src_image.Height;
	Point cppRect_center(cppRect.X + cppRect.Width / 2, cppRect.Y + cppRect.Height / 2);
	double cppRectArea = cppRect.Width * cppRect.Height;
	for (int i = dest_contours.size() - 1; i >= 0; i--)
	{
		vector<Point> convex;//凸包
		convexHull(dest_contours[i], convex, false, true);//轮廓凸包
		Rect rect = boundingRect(convex);//凸包外接矩形
		rect.y += setting.OffSetup;//补偿y方向偏移量
		Point rect_center(rect.x + rect.width / 2, rect.y + rect.height / 2);
		double rect_area = rect.area();
		double percent = abs(rect_area - cppRectArea) / cppRectArea;
		if (percent > 0.1)
			continue;
		if (abs(rect_center.y - cppRect_center.y) < min)
		{
			min = abs(rect_center.y - cppRect_center.y);
			index = i;
		}
	}

	if (index >= 0)
	{
		vector<Point> convex;//凸包
		convexHull(dest_contours[index], convex, false, true);
		Rect outerBox = boundingRect(convex);//元件外框 
		result.OuterBox.X = outerBox.x + param.element.X;
		result.OuterBox.Y = outerBox.y;
		result.OuterBox.Width = outerBox.width;
		result.OuterBox.Height = outerBox.height;
		rectangle(jpg_element, outerBox, redColor, 2);//画元件外框

		//下一步，在元件外框中寻找元件本身的矩形
		Rect roi_inner(result.OuterBox.X, result.OuterBox.Y + setting.OffSetup, result.OuterBox.Width, result.OuterBox.Height);
		Mat mat_inner = src.clone()(roi_inner);
		Mat jpg_inner = jpg(roi_inner);

		//图像处理
		threshold(mat_inner, mat_inner, 0, 255, THRESH_BINARY_INV | THRESH_OTSU);//自动阈值反二值化
		morphologyEx(mat_inner, mat_inner, MORPH_OPEN, getStructuringElement(MORPH_RECT, Size(3, 3)));//开运算，去除斑点
		rectangle(mat_inner, Rect(0, 0, roi_inner.width, roi_inner.height), blackColor, 3);//画黑色外框
		imwrite("_find_element_inner.bmp", mat_inner);
		imwrite("_find_element_inner.jpg", jpg_inner);
		findContours(mat_inner, element_contours, element_hierachy, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));

		//寻找最大轮廓
		int location = -1;
		int maxArea = 0;
		for (int i = 0; i < element_contours.size(); i++)
		{
			double temp = contourArea(element_contours[i]);
			if (temp > maxArea) {
				maxArea = temp;
				location = i;
			}
		}

		if (location >= 0)
		{
			vector<Point> convext_inner;//凸包
			convexHull(element_contours[location], convext_inner, false, true);
			Rect innerBox = boundingRect(convext_inner);//元件框 
			rectangle(jpg_inner, innerBox, redColor, 2);//画元件框
			Point center(innerBox.x + innerBox.width / 2, innerBox.y + innerBox.height / 2);
			circle(jpg_inner, center, 1, redColor, -1);//画中心点
			result.InnerBox.X = innerBox.x + roi_inner.x;
			result.InnerBox.Y = innerBox.y + roi_inner.y;
			result.InnerBox.Width = innerBox.width;
			result.InnerBox.Height = innerBox.height;
		}

	}

	imwrite("_find_element_end.jpg", jpg);
	memcpy(jpg_image.IntPtr, jpg.data, jpg.total() * jpg.elemSize());//将jpg复制到jpg_image，可以显示到UI上

	return result;
}
CppPoint FindMove(CppMatrix matrix, CppPoint src_point)
{
	CppPoint result{};
	vector<double> points;
	points.push_back(matrix.item1);
	points.push_back(matrix.item2);
	points.push_back(matrix.item3);
	points.push_back(matrix.item4);
	points.push_back(matrix.item5);
	points.push_back(matrix.item6);
	points.push_back(matrix.item7);
	points.push_back(matrix.item8);
	points.push_back(matrix.item9);
	Mat mat(3, 3, CV_64F, Scalar(0));
	for (int i = 0; i < 3; i++)
	{
		for (int j = 0; j < 3; j++)
		{
			mat.at<double>(i, j) = points[i * 3 + j];
		}
	}
	//定义要转换的像素坐标
	Point2f pixelPoint(src_point.X, src_point.Y);
	vector<Point2f> pixelPoints = { pixelPoint };
	//将像素坐标转换为世界坐标
	vector<Point2f> worldPoints;
	perspectiveTransform(pixelPoints, worldPoints, mat);
	if (worldPoints.size() == 1) {
		result.X = worldPoints[0].x;
		result.Y = worldPoints[0].y;
	}
	return result;
}
int FindStop(const ImageU8C1& src_image, ImageU8C3& jpg_image, CppSetting setting, CppParameter param, int direction)
{
	int offset = 500;
	Scalar greenColor = Scalar(0, 255, 0);//绿色
	Scalar redColor = Scalar(0, 0, 255);//红色
	Scalar blueColor = Scalar(255, 0, 0);//蓝色
	Scalar whiteColor = Scalar(255, 255, 255);//白色
	Scalar blackColor = Scalar(0, 0, 0);//黑色
	Scalar yellowColor = Scalar(255, 255, 0);//黄色
	//寻找ROI区域图像，(x,y,width,height)
	Rect roi(
		param.X1 + param.Mark.Radius / 2,
		param.Mark.Y,
		param.X2 - param.X1 - param.Mark.Radius,
		src_image.Height - param.Mark.Y - offset);
	try
	{
		Mat src = ImageU8C1ToMat(src_image).clone();      //把 C# 传过来的裸指针包成 Mat 头
		Mat jpg = ImageU8C1ToMat(src_image).clone();      //同一张图的两次拷贝
		cvtColor(jpg, jpg, COLOR_GRAY2BGR);          //让显示图变成三通道，上面的src是计算图，依然为单通道
		rectangle(jpg, roi, redColor, 2);
		Mat bmp = src(roi);       //在ROI区域中寻找
        Mat jpg_ = jpg(roi);
		threshold(bmp, bmp, 0, 255, THRESH_BINARY_INV | THRESH_OTSU);
		memcpy(jpg_image.IntPtr, jpg.data, jpg.total() * jpg.elemSize());
		int result = countNonZero(bmp);            //统计非零像素点的数量
        return result;
	}
	catch (Exception ex)
	{

	}
	return 0;
}
/// <summary>
/// 方孔检空
/// </summary>
/// <param name="src_image"></param>
/// <param name="jpg_image"></param>
/// <param name="cppSetting"></param>
/// <param name="param"></param>
/// <param name="cppRect">目标元件的参照外框，c#代码中使用的是Element1(也就是靠近Mark点的元件)</param>
/// <param name="direction"></param>
/// <returns></returns>
EmptyResult FindEmptyRect(const ImageU8C1& src_image, ImageU8C3& jpg_image, CppSetting cppSetting, CppParameter param, CppRectangle cppRect, int direction)
{
	Scalar greenColor = Scalar(0, 255, 0);//绿色
	Scalar redColor = Scalar(0, 0, 255);//红色
	Scalar blueColor = Scalar(255, 0, 0);//蓝色
	Scalar whiteColor = Scalar(255, 255, 255);//白色
	Scalar blackColor = Scalar(0, 0, 0);//黑色
	Scalar yellowColor = Scalar(0, 255, 255);//黄色
	EmptyResult result{};
	Mat src = ImageU8C1ToMat(src_image).clone();     //计算用
	Mat jpg = ImageU8C1ToMat(src_image).clone();     //界面显示用
	cvtColor(jpg,jpg,COLOR_GRAY2BGR);
	Rect roi(param.element.X, param.element.Y + cppSetting.OffSetup, param.element.Width, param.element.Height - cppSetting.OffSetup);
	rectangle(jpg, roi, redColor, 3);
	Mat bmp = src(roi);
	Mat jpg_small = jpg(roi);
	threshold(bmp, bmp, cppSetting.threshold_element, 255, THRESH_BINARY);
	morphologyEx(bmp, bmp, MORPH_OPEN, getStructuringElement(MORPH_RECT, Size(3, 3)));//开运算，去除斑点
	/*
* 轮廓检索模式。常用的模式包括：
cv2.RETR_EXTERNAL: 只检测最外层的轮廓。
cv2.RETR_LIST: 检测所有轮廓，但不建立层次关系。
cv2.RETR_CCOMP: 检测所有轮廓，并将它们组织为两层结构（外层和孔）。
cv2.RETR_TREE: 检测所有轮廓，并建立完整的层次结构树。
*/
	//寻找轮廓
	vector<vector<Point>> contours;
	vector<Vec4i> hierachy;
	findContours(bmp,contours,hierachy, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));
	drawContours(jpg_small, contours, -1, greenColor, 2);//绘制轮廓
	vector<vector<Point>> dest_contours;    //筛选轮廓
	for (int i = 0; i < contours.size(); i++)
	{
		double area = contourArea(contours[i]);    //面积
		Rect rect = boundingRect(contours[i]);
		if (area < 100 || rect.area() < 500)
			continue;
		//候选轮廓的外接矩形与目标元件的矩形的比值
		if (rect.width / cppRect.Width < 0.85 || rect.width / cppRect.Width>1.25)
			continue;
		if (rect.height / cppRect.Height < 0.85 || rect.height / cppRect.Height>1.25)
			continue;
		dest_contours.push_back(contours[i]);
	}
	//寻找与cppRect最接近的元件位置
	int index = -1;
	int min = src_image.Height;   //也就是相机的高度2048
	Point cppRect_center(cppRect.X + cppRect.Width / 2, cppRect.Y + cppRect.Height / 2);
	double cppRectArea = cppRect.Width * cppRect.Height;
	for (int i = dest_contours.size() - 1; i >= 0; i--)
	{
		vector<Point> convex;//凸包
		convexHull(dest_contours[i], convex, false, true);//轮廓凸包
		Rect rect = boundingRect(convex);//凸包外接矩形
		rect.y += cppSetting.OffSetup;//补偿y方向偏移量
		Point rect_center(rect.x + rect.width / 2, rect.y + rect.height / 2);
		double rect_area = rect.area();
		double percent = abs(rect_area - cppRectArea) / cppRectArea;
		//百分比大于0.1说明两个参考矩形与候选凸包矩形的面积差距太大(面积差不超过10%)
		if (percent > 0.1)
			continue;
		//如果候选矩形的Y-模板矩形的Y<2048，其实都小于
		if (abs(rect_center.y - cppRect_center.y) < min)
		{
			min = abs(rect_center.y - cppRect_center.y);
			index = i;
		}
	}
	//只要index大于等于0，说明至少有一颗元件的轮廓满足上面的筛选条件，距离模板轮廓最近
	//如果一颗都没有，那么index为-1
	if (index >= 0)
	{
		vector<Point> convex;//凸包
		convexHull(dest_contours[index], convex, false, true);
		Rect outerBox = boundingRect(convex);//元件外框 
		result.Element1.X = outerBox.x + param.element.X;
		result.Element1.Y = outerBox.y;
		result.Element1.Width = outerBox.width;
		result.Element1.Height = outerBox.height;
		rectangle(jpg_small, outerBox, redColor, 2);//画元件外框

		//下一步，在元件外框中寻找元件本身的矩形
		Rect roi_inner(result.Element1.X, result.Element1.Y + cppSetting.OffSetdown, result.Element1.Width, result.Element1.Height);
		Mat mat_inner = src.clone()(roi_inner);//在整张图上找
		Mat jpg_inner = jpg(roi_inner);//在整张图上找

		//图像处理
		threshold(mat_inner, mat_inner, 0, 255, THRESH_BINARY_INV | THRESH_OTSU);//自动阈值二值化
		morphologyEx(mat_inner, mat_inner, MORPH_OPEN, getStructuringElement(MORPH_RECT, Size(3, 3)));//开运算，去除斑点
		rectangle(mat_inner, Rect(0, 0, roi_inner.width, roi_inner.height), blackColor, 3);//画黑色外框
		imwrite("_find_empty_rect_inner.bmp", mat_inner);
		imwrite("_find_empty_rect_inner.jpg", jpg_inner);
		findContours(mat_inner, contours, hierachy, RETR_LIST, CHAIN_APPROX_SIMPLE, Point(0, 0));

		//寻找最大轮廓
		int location = -1;
		int maxArea = 0;
		for (int i = 0; i < contours.size(); i++)
		{
			double temp = contourArea(contours[i]);
			if (temp > maxArea) {
				maxArea = temp;
				location = i;
			}
		}

		if (location >= 0)
		{
			vector<Point> convext_inner;//凸包
			convexHull(contours[location], convext_inner, false, true);
			Rect innerBox = boundingRect(convext_inner);//元件框 
			rectangle(jpg_inner, innerBox, redColor, 2);//画元件框
			Point center(innerBox.x + innerBox.width / 2, innerBox.y + innerBox.height / 2);
			circle(jpg_inner, center, 1, redColor, -1);//画中心点
			result.InnerBox.X = innerBox.x + roi_inner.x;
			result.InnerBox.Y = innerBox.y + roi_inner.y;
			result.InnerBox.Width = innerBox.width;
			result.InnerBox.Height = innerBox.height;
			result.Result = 1;
		}

		//第2个元件外框位置
		index -= 1;
		if (index >= 0) {
			vector<Point> convex;//凸包
			convexHull(dest_contours[index], convex, false, true);
			Rect outerBox = boundingRect(convex);//元件外框 
			result.Element2.X = outerBox.x + param.element.X;
			result.Element2.Y = outerBox.y;
			result.Element2.Width = outerBox.width;
			result.Element2.Height = outerBox.height;
		}

	}

	imwrite("_find_empty_rect_end.jpg", jpg_small);
	memcpy(jpg_image.IntPtr, jpg.data, jpg.total() * jpg.elemSize());//将jpg复制到jpg_image，可以显示到UI上

	return result;

}
/// <summary>
/// 裁剪8位图像
/// </summary>
/// <param name="src_image"></param>
/// <param name="jpg_image"></param>
/// <param name="cppRect"></param>
/// <returns></returns>
int Crop(const ImageU8C1 src_image, ImageU8C3 jpg_image, CppRectangle cppRect) {
	Mat src = ImageU8C1ToMat(src_image).clone();
	if (cppRect.Width <= src_image.Width && cppRect.Height <= src_image.Height) {
		Rect roi(cppRect.X, cppRect.Y, cppRect.Width, cppRect.Height);    //定义ROI区域
		Mat dst = src(roi);//裁剪
		cvtColor(dst, dst, COLOR_GRAY2BGR);    //转为BGR图像
		memcpy(jpg_image.IntPtr, dst.data, dst.total() * dst.elemSize());//将jpg复制到jpg_image，可以显示到UI上
		return 0;
	}
	return -1;    //表示失败
}
/// <summary>
/// 保存3通道图
/// </summary>
/// <param name="jpg_image"></param>
/// <returns></returns>
int Save(const ImageU8C3& jpg_image, const char* fullname) {
	try {
		Mat src = ImageU8C3ToMat(jpg_image).clone();
		Mat dst;
		cvtColor(src, dst, COLOR_BGR2GRAY);        //转成灰度图放到dst中
		imwrite(fullname, dst);
		return 0;
	}
	catch (Exception ex) {

	}
	return -1;
}


/// <summary>
/// 根据一定角度旋转图像
/// </summary>
/// <param name="mat"></param>
/// <param name="angle"></param>
/// <param name="scale"></param>
void cpp_WarpAffine(Mat& mat, double angle, double scale = 1.0) {
	if (angle == 0)
		return;

	Point2f center(mat.cols / 2.0f, mat.rows / 2.0f);
	Mat matrix = getRotationMatrix2D(center, angle, scale);
	warpAffine(mat, mat, matrix, Size(center.x * 2, center.y * 2));
}


/// <summary>
/// 丝印检测
/// </summary>
/// <param name="src_image"></param>
/// <param name="jpg_image"></param>
/// <param name="setting"></param>
/// <param name="param"></param>
/// <param name="filename"></param>
/// <param name="threshold"></param>
/// <param name="direction"></param>
/// <returns>0表示成功</returns>

int Silk(ImageU8C1 src_image, ImageU8C3 jpg_image, CppSetting setting, CppParameter param, const char* filename, double threshold, int direction) {
	int cpp_result = -1;
	Scalar greenColor = Scalar(0, 255, 0);//绿色
	Scalar redColor = Scalar(0, 0, 255);//红色
	Scalar blueColor = Scalar(255, 0, 0);//蓝色
	Scalar whiteColor = Scalar(255, 255, 255);//白色 
	Scalar blackColor = Scalar(0, 0, 0);//黑色
	Scalar yellowColor = Scalar(0, 255, 255);//黄色
	Mat src = ImageU8C1ToMat(src_image).clone();//原图
	Mat jpg = ImageU8C1ToMat(src_image).clone();//彩图
	cvtColor(jpg, jpg, COLOR_GRAY2BGR);
	Mat silk = imread(filename, IMREAD_GRAYSCALE);//读本地模板图
	if (silk.empty())//容错
		return cpp_result;

	Rect roi(param.element.X, param.element.Y, param.element.Width, param.element.Height);//元件ROI
	Mat bmp = src(roi);          //单通道灰度图
	Mat jpg_ = jpg(roi);         //三通道彩色图

	//定义高斯滤波的核大小和标准差
	int kernelSize = 15;//核大小，必须是正数和奇数
	double sigma = 0;//标准差，0表示根据核大小自动计算
	//如果轨道宽度大于等于8
	if (param.TapeWidth >= 8) {
		GaussianBlur(bmp, bmp, Size(kernelSize, kernelSize), sigma);        //对原图进行高斯滤波
		GaussianBlur(silk, silk, Size(kernelSize, kernelSize), sigma);       //对模板图片进行高斯滤波
	}

	//获取模板的宽度和高度
	int w = silk.cols;
	int h = silk.rows;

	//模板匹配：从源图左上角开始，每次向右或向下滑动一个像素，每个位置计算一个相似度分数，存放在result中
	//创建结果矩阵，用于存储匹配结果
	Mat result;       //是用来存储源图上每个滑动位置的匹配分数
	int resultCols = bmp.cols - w + 1;         //列= 源图宽-模板图宽+1
	int resultRows = bmp.rows - h + 1;         //行
	result.create(resultRows, resultCols, CV_32FC1);   //匹配分数是浮点数，所以结果矩阵必须是单通道32位浮点数

	Point minLoc, maxLoc;
	double min = 0;
	double max = 0;
	double angle = 0;
	double times = 0;   //从0开始计数比较次数
	//匹配计算用单通道灰度图
	times++;
	//bmp：待检测的源图，silk：丝印模板图，result：匹配结果矩阵，TM_CCOEFF_NORMED：归一化相关系数匹配法，把模板和源图区域都减去各自均值再算相关系数，归一化到[-1, 1], 值越接近 1 越相似
	matchTemplate(bmp, silk, result, TM_CCOEFF_NORMED);//模板匹配
	minMaxLoc(result, &min, &max, &minLoc, &maxLoc);//获取结果，获取匹配相似度最大值以及最大值位置
	Mat temp;    //旋转用的临时矩阵 

	//如果第一次匹配失败后，进入循环比较
	//第一种用的是小角度微调(0.5°)
	while (max < threshold && times < 9) {
		angle += 0.5;

		temp = bmp.clone();        //将待检测的源图复制到旋转用的临时矩阵中   
		cpp_WarpAffine(temp, angle);//旋转图像
		times++;
		matchTemplate(temp, silk, result, TM_CCOEFF_NORMED);//模板匹配
		minMaxLoc(result, &min, &max, &minLoc, &maxLoc);//获取结果
		if (max >= threshold)
			break;

		temp = bmp.clone();
		cpp_WarpAffine(temp, -angle);//反方向旋转图像
		times++;
		matchTemplate(temp, silk, result, TM_CCOEFF_NORMED);//模板匹配
		minMaxLoc(result, &min, &max, &minLoc, &maxLoc);//获取结果
		if (max >= threshold)
			break;
	}
	//图片方向不一致，有可能是反过来的
	//垂直翻转,第2种比较
	if (max < threshold) {
		angle = 180;
		temp = bmp.clone();
		cpp_WarpAffine(temp, angle);//旋转图像
		times++;    //这里匹配次数一直在增加
		matchTemplate(temp, silk, result, TM_CCOEFF_NORMED);//模板匹配
		minMaxLoc(result, &min, &max, &minLoc, &maxLoc);//获取结果
	}

	//第3种比较，大范围兜底，他们用的是一个times计数，所以如果到达第三种时应该times已经累积了10次
	while (max < threshold && times < 20) {
		angle += 0.5;

		temp = bmp.clone();
		cpp_WarpAffine(temp, angle);//旋转图像
		times++;
		matchTemplate(temp, silk, result, TM_CCOEFF_NORMED);//模板匹配
		minMaxLoc(result, &min, &max, &minLoc, &maxLoc);//获取结果
		if (max >= threshold)
			break;

		temp = bmp.clone();
		cpp_WarpAffine(temp, -angle);//反方向旋转图像
		times++;
		matchTemplate(temp, silk, result, TM_CCOEFF_NORMED);//模板匹配
		minMaxLoc(result, &min, &max, &minLoc, &maxLoc);//获取结果
		if (max >= threshold)
			break;
	}
	//绘制显示用三通道彩色图
	cpp_WarpAffine(jpg_, angle);//旋转3通道图像，为了画框角度对齐
	rectangle(jpg_, maxLoc, Point(maxLoc.x + w, maxLoc.y + h), redColor, 2);   //匹配分数最高的位置，这里绘制的是一个矩形，maxLoc是左上角点，后面的point是右下角
	rectangle(jpg_, minLoc, Point(minLoc.x + w, minLoc.y + h), greenColor, 2); //匹配分数最低的位置
	cpp_WarpAffine(jpg_, 0 - angle);//旋转3通道图像，还原显示图
	//匹配通过
	if (max >= threshold) {
		cpp_result = 0;
		Write(jpg, Point(jpg.cols / 2, jpg.rows / 2), "OK", 5, Scalar(0, 255, 0));
	}
	//匹配失败
	else {
		Write(jpg, Point(jpg.cols / 2, jpg.rows / 2), "NG", 5);   //默认红色
	}

	//打印模板图
	Mat silk_ = silk.clone();
	//把复制的模板图转成三通道BGR，每个像素从一个灰度值变成三个相同的值，视觉上还是一样的，只是格式变成三通道，为了贴进三通道
	cvtColor(silk_, silk_, COLOR_GRAY2BGR);
	Rect roi_(0, 0, silk_.cols, silk_.rows);//默认为右相机，写左上角
	//0为左相机，写在右上角
	if (direction == 0) {
		roi_.x = jpg.cols - silk_.cols;//写右上角
	}

	//防呆
	if (roi_.x + silk_.cols <= jpg.cols && roi_.y + silk_.rows <= jpg.rows) {
		silk_.copyTo(jpg(roi_));
	}

	memcpy(jpg_image.IntPtr, jpg.data, jpg.total() * jpg.elemSize());//将jpg复制到jpg_image，可以显示到UI上


	return cpp_result;
}
/// <summary>
/// 输出单通道图像
/// </summary>
/// <param name="src_image"></param>
/// <param name="filename"></param>
/// <param name="cppRect"></param>
/// <param name="channel"></param>
void OutImageU8C1(const ImageU8C1& src_image,const char* filename,CppRectangle cppRect,int channel = 1)
{
	Mat src = ImageU8C1ToMat(src_image);
	Mat dst;
	if(cppRect.Width <= src_image.Width &&cppRect.Height <= src_image.Height && cppRect.Width > 0 && cppRect.Height >0)
	{
		Rect roi(cppRect.X, cppRect.Y, cppRect.Width, cppRect.Height);
		dst = src(roi);//裁剪
	}
	else
	{

		dst = src;
	}
	imwrite(filename, dst);
}
/// <summary>
/// 输出三通道图像
/// </summary>
/// <param name="src_image"></param>
/// <param name="filename"></param>
/// <param name="cppRect"></param>
/// <param name="channel"></param>
void OutImageU8C3(const ImageU8C3& src_image, const char* filename, CppRectangle cppRect, int channel = 3)
{
	Mat src = ImageU8C3ToMat(src_image);
	Mat dst;
	if (cppRect.Width <= src_image.Width && cppRect.Height <= src_image.Height && cppRect.Width > 0 && cppRect.Height > 0)
	{
		Rect roi(cppRect.X, cppRect.Y, cppRect.Width, cppRect.Height);
		dst = src(roi);//裁剪
	}
	else
	{

		dst = src;
	}
	imwrite(filename, dst);
}