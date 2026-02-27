using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;

namespace Kingdee_TransferResult
{
    [Description("银行转账单结果查询")]
    public class TransferResult: AbstractOperationServicePlugIn
    {
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            try
            {
                foreach (DynamicObject entity in e.DataEntitys)
                {
                    //1、获取当前银行账号FNUMBER
                    String fid = entity[0].ToString();
                    DynamicObjectCollection datas = DBUtils.ExecuteDynamicObject(this.Context, "exec proc_getBanktransResult_jmy '" + fid + "'");

                    string url = datas[0]["url"].ToString();//地址
                    string action = datas[0]["action"].ToString();//请求代码
                    string userName = datas[0]["userName"].ToString();//登录名
                    string clientID = datas[0]["clientID"].ToString();//流水号

                    XmlDocument xml = GetXml(action, userName, clientID);

                    //调用单笔支付接口
                    string data = HttpPost(url + action, xml.InnerXml);

                    XmlDocument xmlData = new XmlDocument();
                    xmlData.LoadXml(data);
                    XmlNode xmlNode = xmlData.DocumentElement;
                    string status = xmlNode.SelectSingleNode("status").InnerText;
                    string statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                    //提示银行付款发起失败！
                    if (!status.Equals("AAAAAAA"))
                    {
                        throw new KDException("", statustext + "多银行单笔支付发起失败！");
                    }
                    else
                    {
                        string sql = "update T_CN_BANKTRANSBILL set FSubResult = '" + statustext + "' WHERE FID = '" + fid + "'";
                        DBUtils.ExecuteDynamicObject(this.Context, sql);
                        this.OperationResult.IsShowMessage = true;
                        this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("查询成功", 2052);
                    }

                    StringWriter stringWriter = new StringWriter();
                    XmlTextWriter xmlTextWriter = new XmlTextWriter(stringWriter);
                    xml.WriteTo(xmlTextWriter);
                    this.OperationResult.IsShowMessage = true;
                    this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue(stringWriter.ToString(), 2052);
                }
            }
            catch (Exception ex)
            {
                throw new KDException("", ex.Message);
            }
        }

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
        /// 单笔付款
        /// </summary>
        /// <param name="url"></param>
        /// <param name="data"></param>
        /// <returns></returns>
        public String HttpPost(string url, string data)//发送方法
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
