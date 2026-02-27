using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace HttpClient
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

            XmlElement clientID = doc.CreateElement("clientID");
            clientID.InnerText = cli;
            stream.AppendChild(clientID);

            return doc;
        }



        /// <summary>
        /// 查询银行账号当天流水
        /// </summary>
        /// <param name="act">请求代码</param>
        /// <param name="use">用户名</param>
        /// <param name="cli"></param>
        /// <param name="accno"></param>
        /// <param name="trant"></param>
        /// <param name="startrec"></param>
        /// <param name="pagenum"></param>
        /// <returns></returns>
        public XmlDocument GetBillXml(string act, string use, string accno,string trant, int startrec, int pagenum) 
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

            XmlElement accountNo = doc.CreateElement("accountNo");
            accountNo.InnerText = accno;
            stream.AppendChild(accountNo);

            XmlElement tranType = doc.CreateElement("tranType");
            tranType.InnerText = trant;
            stream.AppendChild(tranType);

            XmlElement startRecord = doc.CreateElement("startRecord");
            startRecord.InnerText = startrec.ToString();
            stream.AppendChild(startRecord);

            XmlElement pageNumber = doc.CreateElement("pageNumber");
            pageNumber.InnerText = pagenum.ToString();
            stream.AppendChild(pageNumber);

            return doc;

        }

        /// <summary>
        /// 单笔付款
        /// </summary>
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
