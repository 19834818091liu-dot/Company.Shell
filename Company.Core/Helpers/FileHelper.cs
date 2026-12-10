using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Core.Helpers
{
    /// <summary>
    /// 文件帮助类，读取文件
    /// </summary>
    public static class FileHelper
    {
        public static byte[] Load(string path)
        {
            if(File.Exists(path))
            {
                return File.ReadAllBytes(path);
            }
            return null;
        }
        /// <summary>
        /// 判断模板是否存在
        /// </summary>
        /// <param name="filename"></param>
        /// <returns></returns>

        public static bool TemplateExists(string filename)
        {
            string dir = $"{Environment.CurrentDirectory}\\template\\"; 
            if(!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string fullname = GetTemplateFullName(filename);
            return File.Exists(fullname);
        }
        /// <summary>
        /// 获取模板完整名称
        /// </summary>
        /// <param name="filename"></param>
        /// <returns></returns>
        public static string GetTemplateFullName(string filename)
        {
            string fullname = $"{Environment.CurrentDirectory}\\template\\{filename}.bmp";
            return fullname;
        }
        /// <summary>
        /// 保存文件对话框
        /// </summary>
        /// <param name="defaultExt"></param>
        /// <returns></returns>
        public static string SaveDialog(string defaultExt = "*.bmp")
        {
            Microsoft.Win32.SaveFileDialog d = new Microsoft.Win32.SaveFileDialog();
            d.DefaultExt = defaultExt;
            d.Filter = $"保存文件({defaultExt})|{defaultExt}|jpg files(*.jpg)|*.jpg|all files(*.*)|(*.*)";
            bool? result = d.ShowDialog();   //模态化显示 
            if (result == true)
            {
                string filename = d.FileName;
                return filename;
            }
            return string.Empty;
        }
    }
}
