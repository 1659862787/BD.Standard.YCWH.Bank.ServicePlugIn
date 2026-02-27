using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace ycwh_zzb
{
    /// <summary>
    /// 中信银行
    /// </summary>
    public class ZXYHhttp
    {
        /// <summary>
        /// 多银行单笔支付发起
        /// </summary>
        /// <param name="act">请求代码标识</param>
        /// <param name="use">登录名</param>
        /// <param name="cli">请求流水号</param>
        /// <returns></returns>
        public XmlDocument GetXml(string act, string use, string cli,string acc,string start,string end)
        {
            XmlDocument doc = new XmlDocument();
            XmlDeclaration dec = doc.CreateXmlDeclaration("1.0", "GBK", null);
            doc.AppendChild(dec);

            XmlElement stream = doc.CreateElement("stream");
            doc.AppendChild(stream);

            XmlElement action = doc.CreateElement("action");
            action.InnerText = act;
            stream.AppendChild(action);

            XmlElement userName = doc.CreateElement("userName");
            userName.InnerText = use;
            stream.AppendChild(userName);

            XmlElement clientID = doc.CreateElement("clientId");
            clientID.InnerText = cli;
            stream.AppendChild(clientID);

            XmlElement accountNo = doc.CreateElement("accountNo");
            accountNo.InnerText = acc;
            stream.AppendChild(accountNo);

            XmlElement startDate = doc.CreateElement("startDate");
            startDate.InnerText = start;
            stream.AppendChild(startDate);

            XmlElement endDate = doc.CreateElement("endDate");
            endDate.InnerText = end;
            stream.AppendChild(endDate);

            return doc;
        }

        public XmlDocument GetXml(string act, string use, string cli, string start, string end, string type,string sta,string page)
        {
            XmlDocument doc = new XmlDocument();
            XmlDeclaration dec = doc.CreateXmlDeclaration("1.0", "GBK", null);
            doc.AppendChild(dec);

            XmlElement stream = doc.CreateElement("stream");
            doc.AppendChild(stream);

            XmlElement action = doc.CreateElement("action");
            action.InnerText = act;
            stream.AppendChild(action);

            XmlElement userName = doc.CreateElement("userName");
            userName.InnerText = use;
            stream.AppendChild(userName);

            XmlElement clientID = doc.CreateElement("clientId");
            clientID.InnerText = cli;
            stream.AppendChild(clientID);

            XmlElement startDate = doc.CreateElement("startDate");
            startDate.InnerText = start;
            stream.AppendChild(startDate);

            XmlElement endDate = doc.CreateElement("endDate");
            endDate.InnerText = end;
            stream.AppendChild(endDate);

            XmlElement tranType = doc.CreateElement("tranType");
            tranType.InnerText = type;
            stream.AppendChild(tranType);

            XmlElement startRecord = doc.CreateElement("startRecord");
            startRecord.InnerText = sta;
            stream.AppendChild(startRecord);

            XmlElement pageNumber = doc.CreateElement("pageNumber");
            pageNumber.InnerText = page;
            stream.AppendChild(pageNumber);

            return doc;
        }

        public XmlDocument GetXml(string act, string use, string cli)
        {
            XmlDocument doc = new XmlDocument();
            XmlDeclaration dec = doc.CreateXmlDeclaration("1.0", "GBK", null);
            doc.AppendChild(dec);

            XmlElement stream = doc.CreateElement("stream");
            doc.AppendChild(stream);

            XmlElement action = doc.CreateElement("action");
            action.InnerText = act;
            stream.AppendChild(action);

            XmlElement userName = doc.CreateElement("userName");
            userName.InnerText = use;
            stream.AppendChild(userName);

            XmlElement clientID = doc.CreateElement("externalNum");
            clientID.InnerText = cli;
            stream.AppendChild(clientID);

            return doc;
        }




        /// <summary>
        ///
        /// <param name="url"></param>
        /// <param name="data"></param>
        /// <returns></returns>
        public String HttpPost(string url, string data)
        {

            var request = WebRequest.Create(url);
            request.Method = "post";
            request.ContentType = "text/xml";
            request.Headers.Add("charset:GBK");
            var encoding = Encoding.GetEncoding("GBK");
            byte[] buffer = encoding.GetBytes(data);
            request.ContentLength = buffer.Length;
            request.GetRequestStream().Write(buffer, 0, buffer.Length);
            using (HttpWebResponse wr = request.GetResponse() as HttpWebResponse)
            {
                using (StreamReader reader = new StreamReader(wr.GetResponseStream(), encoding))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
