using System;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;

namespace Kingdee_Paybill_news2
{
    [Description("多银行单笔支付转账")]
    public class PayBill : AbstractOperationServicePlugIn
    {
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            try
            {
                StringBuilder tishi = new StringBuilder();
                IOperationResult operationResult = new OperationResult();
                foreach (DynamicObject entity in e.DataEntitys)
                {
                    String fid = entity[0].ToString();
                    String fbillno = entity["billno"].ToString();

                    DynamicObjectCollection FLSH = DBUtils.ExecuteDynamicObject(this.Context, "SELECT LTRIM(rtrim(FLSH)) FLSH FROM T_AP_PAYBILL WHERE FID = '" + fid + "'");
                    //发起过了就不用发起了
                    if (FLSH[0]["FLSH"].ToString().Trim().Equals(""))
                    {
                        DynamicObjectCollection datas = DBUtils.ExecuteDynamicObject(this.Context, "exec proc_getPayment_JMY '" + fid + "'");

                        string url = datas[0]["url"].ToString();//地址
                        string action = datas[0]["action"].ToString();//请求代码
                        string userName = datas[0]["userName"].ToString();//登录名
                        string clientID = DateTime.Now.ToString("yyyyMMddHHmmssff");
                        //string clientID = datas[0]["clientID"].ToString();//流水号
                        string payAccountNo = datas[0]["payAccountNo"].ToString();//付款账号
                        string recAccountNo = datas[0]["recAccountNo"].ToString();//收款账号
                        string recAccountName = datas[0]["recAccountName"].ToString();//收款人姓名
                        string recOpenBankName = datas[0]["recOpenBankName"].ToString();//收款账号开户行
                        string recOpenBankCode = datas[0]["recOpenBankCode"].ToString();//收款账号网点号
                        string payType = datas[0]["payType"].ToString();//付款类型    对公or对私
                        string tranAmount = datas[0]["tranAmount"].ToString();//付款金额
                        string purpose = datas[0]["purpose"].ToString();//用途
                        string memo = datas[0]["memo"].ToString();//备注
                        string flowNo = datas[0]["flowNo"].ToString();//流程编号
                        string linkPay = datas[0]["linkPay"].ToString();//联动支付

                        

                        XmlDocument xml = GetXml(action, userName, clientID, payAccountNo, recAccountNo, recAccountName, recOpenBankName, recOpenBankCode, payType, tranAmount, purpose, memo, flowNo, linkPay);



                        //调用单笔支付接口
                        string data = HttpPost(url, xml.InnerXml);

                        XmlDocument xmlData = new XmlDocument();
                        xmlData.LoadXml(data);

                        XmlNode xmlNode = xmlData.DocumentElement;

                        string status = xmlNode.SelectSingleNode("status").InnerText;

                        string statustext = xmlNode.SelectSingleNode("statusText").InnerText;

                        //提示银行付款发起失败！
                        if (!status.Equals("AAAAAAA"))
                        {
                            //throw new KDException("", statustext + "多银行单笔支付发起失败！");
                            //字符串拼接单据编号、
                       
                            //tishi.Append("单据编号："+ fbillno +","+ statustext + "多银行单笔支付发起失败!\r\n");
                            operationResult.OperateResult.Add(new OperateResult()
                            {
                                SuccessStatus = false,
                                Name= "插件消息",
                                Message = string.Format("单据编号：" + fbillno + "," + statustext + "多银行单笔支付发起失败! \r\n请求数据："+ xml.InnerXml+"。响应数据:"+data),
                                MessageType = MessageType.Normal,
                                PKValue = 0,
                            });
                        }
                        else
                        {
                            string sql = "update T_AP_PAYBILL set FYHSTATUSTEXT = '已提交至银行',FLSH = '" + clientID + "' WHERE FID = '" + fid + "'";
                            DBUtils.ExecuteDynamicObject(this.Context, sql);
                            //this.OperationResult.IsShowMessage = true;
                            //this.FormOperation.AfterOpAlterInfo = new Kingdee.BOS.LocaleValue(tishi.ToString(), 2052);
                            //tishi.Append("单据编号：" + fbillno + ", 多银行单笔支付发起成功!\r\n");

                            operationResult.OperateResult.Add(new OperateResult()
                            {
                                SuccessStatus = true,
                                Name = "插件消息",
                                Message = string.Format("单据编号：" + fbillno + ", 多银行单笔支付发起成功! \r\n请求数据：" + xml.InnerXml + "。响应数据:" + data),
                                MessageType = MessageType.Normal,
                                PKValue = 0,
                            });
                        }
                    }
                    else
                    {
                        //throw new KDException("", "本笔付款已提交至银行付款。请勿重复提交！");
                        //tishi.Append("单据编号：" + fbillno + ", 本笔付款已提交至银行付款。请勿重复提交！\r\n");
                        operationResult.OperateResult.Add(new OperateResult()
                        {
                            SuccessStatus = false,
                            Name = "插件消息",
                            Message = string.Format("单据编号：" + fbillno + ", 本笔付款已提交至银行付款。请勿重复提交！"),
                            MessageType = MessageType.Normal,
                            PKValue = 0,
                        });
                    }
                }
                this.OperationResult.MergeResult(operationResult);
            }
            catch (Exception mes)
            {
                throw new KDException("异常信息：", mes.Message);
            }
        }
        /// <summary>
        /// 多银行单笔支付发起
        /// </summary>
        /// <param name="act">请求代码标识</param>
        /// <param name="use">登录名</param>
        /// <param name="cli">请求流水号</param>
        /// <param name="payno">付款账号</param>
        /// <param name="recno">收款账号</param>
        /// <param name="recaname">收款账号名称</param>
        /// <param name="recobn">收款账号开户行</param>
        /// <param name="recobc">收款账号开户行联行网点号</param>
        /// <param name="pt">付款种类</param>
        /// <param name="tamount">金额</param>
        /// <param name="purp">用途</param>
        /// <param name="mem">备注</param>
        /// <param name="fno">流程编号</param>
        /// <returns></returns>
        public XmlDocument GetXml(string act, string use, string cli, string payno, string recno, string recaname, string recobn, string recobc, string pt, string tamount, string purp, string mem, string fno,string linkPay)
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

            XmlElement clientID = doc.CreateElement("externalNum");
            clientID.InnerText = cli;
            stream.AppendChild(clientID);

            XmlElement linkPayFlag = doc.CreateElement("linkPayFlag");
            linkPayFlag.InnerText = linkPay;
            stream.AppendChild(linkPayFlag);


            XmlElement payAccountNo = doc.CreateElement("pypartyAccnum");
            payAccountNo.InnerText = payno;
            stream.AppendChild(payAccountNo);

            XmlElement recAccountNo = doc.CreateElement("rcvpyAccnum");
            recAccountNo.InnerText = recno;
            stream.AppendChild(recAccountNo);

            XmlElement recAccountName = doc.CreateElement("rcvpyAccnm");
            recAccountName.InnerText = recaname;
            stream.AppendChild(recAccountName);

            XmlElement recOpenBankName = doc.CreateElement("rcvpartyDepbnkId");
            recOpenBankName.InnerText = recobn;
            stream.AppendChild(recOpenBankName);

            XmlElement recOpenBankCode = doc.CreateElement("rcvpartyBnkgId");
            recOpenBankCode.InnerText = recobc;
            stream.AppendChild(recOpenBankCode);

            XmlElement payType = doc.CreateElement("pyAccTp");
            payType.InnerText = pt;
            stream.AppendChild(payType);

            XmlElement tranAmount = doc.CreateElement("amt");
            tranAmount.InnerText = tamount;
            stream.AppendChild(tranAmount);

            XmlElement purpose = doc.CreateElement("pscpt");
            purpose.InnerText = purp;
            stream.AppendChild(purpose);

            XmlElement memo = doc.CreateElement("rmrk");
            memo.InnerText = mem;
            stream.AppendChild(memo);

            XmlElement flowNo = doc.CreateElement("currencyID");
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
