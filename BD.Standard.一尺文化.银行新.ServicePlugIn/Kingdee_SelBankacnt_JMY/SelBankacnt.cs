using System;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Text;
using System.Xml;
using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;


namespace Kingdee_SelBankacnt_news1
{
    [Description("测试当前银行账户余额查询")]
    public class SelBankacnt : AbstractOperationServicePlugIn
    {
        /// <summary>
        /// 5、当前银行账户余额查询
        /// </summary>
        /// <param name="e"></param>
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            string mes = string.Empty;
            string mes1 = string.Empty;
            string mes2 = string.Empty;
            try
            {

                foreach (DynamicObject entity in e.DataEntitys)
                {

                    //1、获取当前银行账号FNUMBER
                    String fid = entity["number"].ToString();

                    DynamicObjectCollection datas = DBUtils.ExecuteDynamicObject(this.Context, "exec proc_getSelBankacnt_JMY '" + fid + "'");
                    string url = datas[0]["url"].ToString();//地址
                    string action = datas[0]["action"].ToString();//请求代码
                    string userName = datas[0]["userName"].ToString();//登录名
                    string accountNo = datas[0]["accountNo"].ToString();//银行账号
                    string FBANKACNTID = datas[0]["FBANKACNTID"].ToString();//银行账号

                    mes1 = fid+","+url+","+action+","+userName+","+accountNo;

                    XmlDocument xml = GetXml(action, userName, accountNo);

                    string data = HttpPost(url , xml.InnerXml);
                    mes=data;
                    XmlDocument xmlData = new XmlDocument();
                    xmlData.LoadXml(data);

                    XmlNode xmlNode = xmlData.DocumentElement;

                    string status = xmlNode.SelectSingleNode("status").InnerText;
                    string statustext = xmlNode.SelectSingleNode("statusText").InnerText;

                    //2、根据银行账号 接口查询 中信银行 该银行账号余额
                    if (!status.Equals("AAAAAAA"))
                    {
                        //throw new KDException(xmlNode.InnerText, statustext+",查询失败！");
                        this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("查询失败,返回状态：" + statustext+" \r\n请求数据："+ xml.InnerXml+"。响应数据:"+data, 2052);
                    }
                    else
                    {
                        //3、获取余额信息
                        //账号余额
                        string balance = ((XmlNode)xmlData.GetElementsByTagName("row")[0]).SelectSingleNode("balance").InnerText;
                        //可用余额
                        string usableBalance = ((XmlNode)xmlData.GetElementsByTagName("row")[0]).SelectSingleNode("usableBalance").InnerText;

                        string fcxdate = DateTime.Now.ToString();

                        //4、更新至erp银行账号指定字段显示当前银行账号余额
                        if (!string.IsNullOrEmpty(balance) && !string.IsNullOrEmpty(usableBalance))
                        {
                            string sql = "update T_CN_BANKACNT set FusableAmount='" + Convert.ToDouble(usableBalance) + "',FAmount='" + Convert.ToDouble(balance) + "',Fcxdate = '" + fcxdate + "' where FBANKACNTID = '" + FBANKACNTID + "'";
                            DBUtils.ExecuteDynamicObject(this.Context, sql);
                            this.OperationResult.IsShowMessage = true;
                            this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("查询成功 \r\n请求数据：" + xml.InnerXml + "。响应数据:" + data, 2052);
                        }
                        else
                        {
                            this.OperationResult.IsShowMessage = true;
                            this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("查询余额为空，可用余额：" + usableBalance + ",账号余额：" + balance + "。", 2052);
                        }

                        this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue("查询成功,可用余额：" + usableBalance + ",账号余额：" + balance, 2052);


                       
                    }
                }
            }
            catch (Exception ex)
            {
                throw new KDException("异常信息：", ex.Message+"\r\n 接收xml："+mes+ "\r\n datas："+mes1 + "\r\n  异常明细：" + ex.StackTrace+"\r\n"+ex.TargetSite);
            }
        }


        /// <summary>
        /// 多银行单笔支付发起
        /// </summary>
        /// <param name="act">请求代码标识</param>
        /// <param name="use">登录名</param>
        /// <param name="acno">银行账号</param>
        /// <returns></returns>
        public static XmlDocument GetXml(string act, string use, string acno)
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

            #region accountNo
            XmlElement accountNo = doc.CreateElement("accountNo");
            accountNo.InnerText = acno;
            #endregion

            #region row
            XmlElement row = doc.CreateElement("row");
            row.AppendChild(accountNo);
            #endregion

            XmlElement lists = doc.CreateElement("list");
            lists.SetAttribute("name", "userDataList");
            lists.AppendChild(row);

            stream.AppendChild(lists);



            return doc;
        }

        static string responseFromServer = "";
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

            // 异步获取响应
            IAsyncResult asyncResult = request.BeginGetResponse(new AsyncCallback(ResponseCallback), request);
            // 可以选择在这里等待异步操作完成，例如：asyncResult.AsyncWaitHandle.WaitOne();
            return responseFromServer;

            //using (HttpWebResponse wr = request.GetResponse() as HttpWebResponse)
            //{
            //    using (StreamReader reader = new StreamReader(wr.GetResponseStream(), encoding))
            //    {
            //        return reader.ReadToEnd();
            //    }
            //}
        }
        static void ResponseCallback(IAsyncResult asynchronousResult)
        {
            HttpWebRequest request = (HttpWebRequest)asynchronousResult.AsyncState;
            HttpWebResponse response = (HttpWebResponse)request.EndGetResponse(asynchronousResult);

            // 处理响应流...
            using (Stream responseStream = response.GetResponseStream())
            {
                using (StreamReader reader = new StreamReader(responseStream))
                {
                     responseFromServer = reader.ReadToEnd();
                }
            }
        }
    }
}
