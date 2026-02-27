using System;
using System.IO;
using System.Configuration;

namespace ycwh_zzb
{
    class LogMethod
    {
        static StreamWriter streamWriter = new StreamWriter(ConfigurationManager.AppSettings["logpath"] + DateTime.Now.ToString("yyyMMdd") + "log.txt", true);
        public static void Log(String dh,String message, String json)
        {
            streamWriter.Write("--------------------------单号"+ dh + "--------------------------\r\n" + "消息：" + message + "\r\n操作时间：" + DateTime.Now.ToString("yyy-MM-dd HH:mm:ss\r\n" + "详情信息：" + json + "\r\n"));
        }
        public static void Log1(String message)
        {
            streamWriter.Write(message+ "\r\n");
            streamWriter.Write("============================================\r\n");

        }
    }
}
