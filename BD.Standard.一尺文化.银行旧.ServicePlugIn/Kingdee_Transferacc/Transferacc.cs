using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Bill.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Kingdee_Transferacc1
{
    [Description("银行转账单")]
    public class Transferacc : AbstractOperationServicePlugIn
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
                    DynamicObjectCollection FSerialNum = DBUtils.ExecuteDynamicObject(this.Context, "SELECT FSeriaNum  from  T_CN_BANKTRANSBILL WHERE FID = '" + fid + "'");
                    if (FSerialNum.Count == 0) {
                        this.OperationResult.IsShowMessage = true;
                        this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("单据已经提交至银行", 2052);
                        continue;
                    }
                    DynamicObjectCollection datas = DBUtils.ExecuteDynamicObject(this.Context, "exec proc_getBanktrans_jmy'" + fid + "'");
                    string url = datas[0]["url"].ToString();//地址
                    string action = datas[0]["action"].ToString();//请求代码
                    string userName = datas[0]["userName"].ToString();//登录名
                    string clientID = DateTime.Now.ToString("yyyyMMddHHmmssff");
                    string payAccountNo = datas[0]["payAccountNo"].ToString();//付款账号
                    string recAccountNo = datas[0]["recAccountNo"].ToString();//收款账号
                    string recAccountName = datas[0]["recAccountName"].ToString();//收款人姓名
                    string payType = datas[0]["payType"].ToString();//付款类型    对公or对私
                    string tranAmount = datas[0]["tranAmount"].ToString();//付款金额
                    string flowNo = datas[0]["flowNo"].ToString();//流程编号
                    XmlDocument xml = GetXml(action, userName, clientID, payAccountNo, recAccountNo, recAccountName,  payType, tranAmount, flowNo);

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
                        string sql = "update T_CN_BANKTRANSBILL set FSubStatus = '" + statustext + "',FSeriaNum = '" + clientID + "' WHERE FID = '" + fid + "'";
                        DBUtils.ExecuteDynamicObject(this.Context, sql);
                        this.OperationResult.IsShowMessage = true;
                        this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("发起成功", 2052);
                    }

                    StringWriter stringWriter = new StringWriter();
                    XmlTextWriter xmlTextWriter = new XmlTextWriter(stringWriter);
                    xml.WriteTo(xmlTextWriter);
                    this.OperationResult.IsShowMessage = true;
                    this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue(stringWriter.ToString(), 2052);
                }
            }catch (Exception ex)
            {
                throw new KDException("", ex.Message);
            }
        }

        public XmlDocument GetXml(string act, string use, string cli, string payno, string recno, string recaname, string pt, string tamount, string fno)
        {
            XmlDocument doc = new XmlDocument();
            XmlDeclaration dec = doc.CreateXmlDeclaration("1.0", "GBK", null);
            doc.AppendChild(dec);

            //根节点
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

            XmlElement payAccountNo = doc.CreateElement("payAccountNo");
            payAccountNo.InnerText = payno;
            stream.AppendChild(payAccountNo);

            XmlElement recAccountNo = doc.CreateElement("recAccountNo");
            recAccountNo.InnerText = recno;
            stream.AppendChild(recAccountNo);

            XmlElement recAccountName = doc.CreateElement("recAccountName");
            recAccountName.InnerText = recaname;
            stream.AppendChild(recAccountName);

            XmlElement payType = doc.CreateElement("payType");
            payType.InnerText = pt;
            stream.AppendChild(payType);

            XmlElement tranAmount = doc.CreateElement("tranAmount");
            tranAmount.InnerText = tamount;
            stream.AppendChild(tranAmount);

            XmlElement flowNo = doc.CreateElement("flowNo");
            flowNo.InnerText = fno;
            stream.AppendChild(flowNo);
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
