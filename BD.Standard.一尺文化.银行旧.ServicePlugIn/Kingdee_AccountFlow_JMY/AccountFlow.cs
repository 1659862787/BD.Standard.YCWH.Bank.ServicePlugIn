using System;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Text;
using System.Xml;
using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;


namespace Kingdee_AccountFlow_JMY1
{
    [Description("多银行单笔支付转账结果查询")]
    public class AccountFlow : AbstractOperationServicePlugIn
    {


        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            try
            {
                IOperationResult operationResult = new OperationResult();
                foreach (DynamicObject entity in e.DataEntitys)
                {
                    String fid = entity[0].ToString();
                    String fbillno = entity["billno"].ToString();
                    DynamicObjectCollection datas = DBUtils.ExecuteDynamicObject(this.Context, "exec proc_getPaymentResult_JMY '" + fid + "'");

                    string url = datas[0]["url"].ToString();//地址
                    string action = datas[0]["action"].ToString();//请求代码
                    string userName = datas[0]["userName"].ToString();//登录名
                    string clientID = datas[0]["clientID"].ToString();//流水号

                    XmlDocument xml = GetXml(action, userName,clientID);

                    string data = HttpPost(url + action, xml.InnerXml);

                    XmlDocument xmlData = new XmlDocument();
                    xmlData.LoadXml(data);

                    XmlNode xmlNode = xmlData.DocumentElement;

                    string status = xmlNode.SelectSingleNode("status").InnerText;

                    string statustext = xmlNode.SelectSingleNode("statusText").InnerText;

                    if (!status.Equals("AAAAAAA"))
                    {
                        //修改当前
                        string sql = "update T_AP_PAYBILL set FYHSTATUSTEXT = '"+ statustext + "' WHERE FID = '"+fid+"'";
                        DBUtils.ExecuteDynamicObject(this.Context, sql);
                        operationResult.OperateResult.Add(new OperateResult()
                        {
                            SuccessStatus = false,
                            Name = "插件消息",
                            Message = string.Format("单据编号：" + fbillno + "," + statustext + ",结果查询失败!"),
                            MessageType = MessageType.Normal,
                            PKValue = 0,
                        });
                    }
                    else
                    {
                        //修改单据状态查询状态
                        string sql = "update T_AP_PAYBILL set FYHSTATUSTEXT = '" + statustext + "' WHERE FID = '" + fid + "'";
                        DBUtils.ExecuteDynamicObject(this.Context, sql);

                        operationResult.OperateResult.Add(new OperateResult()
                        {
                            SuccessStatus = true,
                            Name = "插件消息",
                            Message = string.Format("单据编号：" + fbillno + ", 结果查询成功!"),
                            MessageType = MessageType.Normal,
                            PKValue = 0,
                        });
                    }
                }
                this.OperationResult.MergeResult(operationResult);
            }
            catch (Exception mes)
            {
                throw new KDException("", mes.Message);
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
