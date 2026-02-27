using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace HttpClient
{
    /// <summary>
    /// 企业微信
    /// </summary>
    public class QYWXhttp
    {

        /// <summary>
        /// token
        /// </summary>
        public string access_token { get; set; }

        /// <summary>
        /// 获取一尺之间文化传媒企业微信接口调用ToKen值
        /// </summary>
        /// <param name="url"></param>
        /// <param name="dic"></param>
        /// <returns></returns>
        public string GetToKen(string url, Dictionary<string, string> dic)
        {
            url = "https://qyapi.weixin.qq.com/cgi-bin/gettoken";

            string result = "";
            StringBuilder builder = new StringBuilder();
            builder.Append(url);
            if (dic.Count > 0)
            {
                builder.Append("?");
                int i = 0;
                foreach (var item in dic)
                {
                    if (i > 0)
                        builder.Append("&");
                    builder.AppendFormat("{0}={1}", item.Key, item.Value);
                    i++;
                }
            }
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(builder.ToString());
            req.Method = "GET";
            HttpWebResponse resp = (HttpWebResponse)req.GetResponse();
            Stream stream = resp.GetResponseStream();
            try
            {
                using (StreamReader reader = new StreamReader(stream))
                {
                    result = reader.ReadToEnd();
                }
            }
            finally
            {
                stream.Close();
            }
            return result;
        }

        /// <summary>
        /// 获取 一尺之间文化传媒企业微信 审批数据  
        /// 1、第一次调用查询所有审批数据
        /// 2、第二次用单号查询详情数据
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public string PostApproval(string url, string token, string sendData)
        {
            string reslut = "";
            try
            {
                byte[] data = System.Text.Encoding.UTF8.GetBytes(sendData);
                HttpWebRequest wbRequest = (HttpWebRequest)WebRequest.Create(url + "?access_token="+token); 
                wbRequest.Method = "POST";
                wbRequest.ContentType = "application/json";
                wbRequest.ContentLength = data.Length;
                using (Stream wStream = wbRequest.GetRequestStream())        
                {
                    wStream.Write(data, 0, data.Length);
                }
                HttpWebResponse wbResponse = (HttpWebResponse)wbRequest.GetResponse();
                using (Stream responseStream = wbResponse.GetResponseStream())
                {
                    using (StreamReader sReader = new StreamReader(responseStream, Encoding.UTF8))
                    {
                        reslut = sReader.ReadToEnd();
                    }
                }
            }
            catch (Exception e)
            {
                reslut = e.Message;     
                return reslut;              
            }
            return reslut;
        }
        /// <summary>
        /// json拼接
        /// </summary>
        /// <param name="head"></param>
        /// <param name="body"></param>
        /// <returns></returns>
        public string GenerateJson(string starttime,string endtime,int size,string template_id)
        {
            string alljson = "{" +
               "\"starttime\":\"" + starttime + "\"," +
               "\"endtime\":\"" + endtime + "\"," +
               "\"cursor\":0 ," +
               "\"size\":"+ size + "," +
               "\"filters\":[" +
               //"{\"key\":\"sp_status\",\"value\":\"" + sp_status + "\"}," +
               "{\"key\":\"template_id\",\"value\":\"" + template_id + "\"}" +
               "]" +
               "}";
            return alljson;
        }

        /// <summary>
        /// 获取用户id
        /// </summary>
        /// <param name="Url"></param>
        /// <returns></returns>
        public string GetUser(string Url)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Url);
            request.Method = "GET";
            request.ContentType = "application/json;charset=UTF-8";
            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            Stream myResponseStream = response.GetResponseStream();
            StreamReader myStreamReader = new StreamReader(myResponseStream, Encoding.UTF8);
            string retString = myStreamReader.ReadToEnd();
            myStreamReader.Close();
            myResponseStream.Close();
            return retString;
        }
    }
}