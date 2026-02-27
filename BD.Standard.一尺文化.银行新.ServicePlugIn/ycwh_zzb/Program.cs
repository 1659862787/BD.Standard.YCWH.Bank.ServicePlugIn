
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace ycwh_zzb
{
    internal class Program
    {
        #region configuration information

        //数据库地址
        public static String con = ConfigurationManager.AppSettings["con"];
       
        #endregion
        static void Main(string[] args)
        {
            string command = "";
            if (args.Count() > 0)
            {
                command = args[0];
            }
            else
            {
                Console.WriteLine("输入同步内容！");
                command = Console.ReadLine();
            }

            //凌晨查询银行账号前一天流水，结果生成getSerial_zzb表数据。
            if (command.Equals("1"))
            {
                ReadKdData read = new ReadKdData(con);
                try
                {
                    string url = string.Empty;
                    string action = string.Empty;
                    string userName = string.Empty;
                    ZXYHhttp zxyh = new ZXYHhttp();
                    read.Open();
                    //获取银行信息，url、请求代码、登录用户
                    DataSet db = read.getDataSet("exec proc_getSelBankacnt_JMY 'SKTRNHCL'");
                    if (db.Tables[0].Rows.Count > 0)
                    {
                        url = db.Tables[0].Rows[0].ItemArray[0].ToString();
                        action = db.Tables[0].Rows[0].ItemArray[1].ToString();
                        userName = db.Tables[0].Rows[0].ItemArray[2].ToString();
                    }
                    DataSet banknumber = read.getDataSet("select fnumber from T_CN_BANKACNT where FUSEORGID='1'");
                    if (banknumber.Tables[0].Rows.Count == 0) return;
                    //循环银行账号发送请求(多银行账户历史明细信息请求)
                    foreach (DataRow number in banknumber.Tables[0].Rows)
                    {
                        //创建时间戳为请求流水号
                        string clientID = Convert.ToInt64((DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0)).TotalMilliseconds).ToString();
                        //获取银行账号
                        string banknum = number["fnumber"].ToString();
                        //获取前一天时间
                        string time = (DateTime.Now.AddDays(-1).Date).ToString("yyyyMMdd");
                        XmlDocument billstatusxml = zxyh.GetXml(action, userName, clientID, banknum, time, time);
                        string data = zxyh.HttpPost(url , billstatusxml.InnerXml);
                        XmlDocument xmlData = new XmlDocument();
                        xmlData.LoadXml(data);
                        XmlNode xmlNode = xmlData.DocumentElement;
                        string status = xmlNode.SelectSingleNode("status").InnerText;
                        string statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                        if (status.Equals("AAAAAAA"))
                        {
                            read.getDataSet("insert into getSerial_zzb(SerialNum, account, date,errmessage) values ('" + clientID + "', '" + banknum + "', '" + time + "','" + statustext + "')");
                        }
                        else read.getDataSet("insert into getSerial_zzb(SerialNum, account, date,flag,errmessage) values ('" + clientID + "', '" + banknum + "', '" + time + "',2,'" + statustext + "')");
                    }
                }
                catch (Exception e)
                {
                    LogMethod.Log1(e.Message);
                }

            }

            //根据getSerial_zzb表中前一天的数据，获取查询结果，并生成收款单、转账单
            if (command.Equals("2"))
            {
                ReadKdData read = new ReadKdData(con);
                try
                {
                    string url = string.Empty;
                    string action = string.Empty;
                    string userName = string.Empty;
                    ZXYHhttp zxyh = new ZXYHhttp();
                    read.Open();
                    //获取银行信息，url、请求代码、登录用户
                    DataSet db = read.getDataSet("exec proc_getSelBankacnt_JMY 'SKTRNHCT'");
                    if (db.Tables[0].Rows.Count > 0)
                    {
                        url = db.Tables[0].Rows[0].ItemArray[0].ToString();
                        action = db.Tables[0].Rows[0].ItemArray[1].ToString();
                        userName = db.Tables[0].Rows[0].ItemArray[2].ToString();
                    }
                    string time = (DateTime.Now.AddDays(-1).Date).ToString("yyyy-MM-dd");
                    //DataSet banknumber = read.getDataSet("select * from getSerial_zzb where flag=0 and date='20230416' and SerialNum='1681697948815'");
                    DataSet banknumber = read.getDataSet("select * from getSerial_zzb where flag=0 and date='"+time+"'");
                    if (banknumber.Tables[0].Rows.Count == 0) return;
                    //中间表账号发送请求(多银行账户历史明细信息结果查询)
                    
                    foreach (DataRow number in banknumber.Tables[0].Rows)
                    {
                        //多银行账户历史明细信息请求成功的流水号
                        string SerialNum = number["SerialNum"].ToString();
                        //获取银行账号
                        string banknum = number["account"].ToString();
                        //获取前一天时间
                        string date = Convert.ToDateTime(number["date"]).ToString("yyyyMMdd");
                        int sta = 1;
                        string page = "20";

                        XmlDocument billstatusxml = zxyh.GetXml("MBTRNHCT", userName, SerialNum, date, date, "01", sta.ToString(), page);
                        string data = zxyh.HttpPost(url , billstatusxml.InnerXml);
                        XmlDocument xmlData = new XmlDocument();
                        xmlData.LoadXml(data);
                        XmlNode xmlNode = xmlData.DocumentElement;
                        string status = xmlNode.SelectSingleNode("status").InnerText;
                        string statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                        if (!status.Equals("AAAAAAA"))
                        {
                            read.getDataSet("update getSerial_zzb set errmessage="+ statustext+ " where SerialNum='" + SerialNum + "'");
                            continue;
                        }
                        string contin=xml(read, xmlNode, xmlData, SerialNum, banknum, time, data);
                        if (contin.Equals("continus")) continue;
                        //获取交易条数
                        int total = Convert.ToInt32(xmlNode.SelectSingleNode("totalRecords").InnerText);

                        decimal a3 = Math.Ceiling(Convert.ToDecimal((double)total / 20));
                        for (int i = 1; i < total; i++) {
                            sta=sta + 20;
                            billstatusxml = zxyh.GetXml("MBTRNHCT", userName, SerialNum, date, date, "01", sta.ToString(), page);
                            data = zxyh.HttpPost(url + "MBTRNHCT", billstatusxml.InnerXml);
                            xmlData = new XmlDocument();
                            xmlData.LoadXml(data);
                            xmlNode = xmlData.DocumentElement;
                            status = xmlNode.SelectSingleNode("status").InnerText;
                            statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                            xml(read, xmlNode, xmlData, SerialNum, banknum, time, data);
                        }
                    }
                }
                catch (Exception e)
                {
                    LogMethod.Log1(e.Message);
                }
            }

            //获取付款单银行支付状态
            if (command.Equals("3"))
            {
                ReadKdData read = new ReadKdData(con);
                try
                {
                    string url = string.Empty;
                    string action = string.Empty;
                    string userName = string.Empty;
                    string clientID = string.Empty;
                    ZXYHhttp zxyh = new ZXYHhttp();
                    read.Open();
                    DataSet ds=read.getDataSet("select fid from T_AP_PAYBILL where FLSH<>'' and (FYHSTATUSTEXT='已提交至银行'  or FYHSTATUSTEXT='交易处理中')");
                    if (ds.Tables[0].Rows.Count > 0)
                    {
                        foreach (DataRow fids in ds.Tables[0].Rows)
                        {
                            string fid = fids["fid"].ToString();
                            DataSet datas = read.getDataSet( "exec proc_getPaymentResult_JMY '" + fid + "'");
                            if (datas.Tables[0].Rows.Count > 0)
                            {
                                url = datas.Tables[0].Rows[0].ItemArray[0].ToString();
                                action = datas.Tables[0].Rows[0].ItemArray[1].ToString();
                                userName = datas.Tables[0].Rows[0].ItemArray[2].ToString();
                                clientID = datas.Tables[0].Rows[0].ItemArray[3].ToString();
                            }

                            XmlDocument xml = zxyh.GetXml(action, userName, clientID);
                            //调用单笔支付接口
                            string data = zxyh.HttpPost(url , xml.InnerXml);
                            XmlDocument xmlData = new XmlDocument();
                            xmlData.LoadXml(data);
                            XmlNode xmlNode = xmlData.DocumentElement;
                            string status = xmlNode.SelectSingleNode("status").InnerText;
                            string statustext = xmlNode.SelectSingleNode("statusText").InnerText;

                            string pyStat = xmlNode.SelectSingleNode("pyStat").InnerText;
                            pyStat = pyStat.Replace("\r\n", "").Replace("    ", "");

                            string pyStats = "";
                            switch (pyStat)
                            {
                                case "01":
                                    pyStats = "待提交";
                                    break;
                                case "02":
                                    pyStats = "待付款";
                                    break;
                                case "03":
                                    pyStats = "处理中";
                                    break;
                                case "04":
                                    pyStats = "付款成功";
                                    break;
                                case "05":
                                    pyStats = "付款失败";
                                    break;
                                case "06":
                                    pyStats = "已拒绝,审批不同意";
                                    break;
                            }
                            //提示银行付款发起失败！
                            string sql = "update T_AP_PAYBILL set FYHSTATUSTEXT = '" + pyStats + "' WHERE FID = '" + fid + "'";
                            read.getDataSet(sql);
                        }
                    }
                }
                catch (Exception e)
                {
                    LogMethod.Log1(e.Message);
                }


            }

            //获取转账单银行支付状态
            if (command.Equals("4"))
            {
                ReadKdData read = new ReadKdData(con);
                try
                {
                    string url = string.Empty;
                    string action = string.Empty;
                    string userName = string.Empty;
                    string clientID = string.Empty;
                    ZXYHhttp zxyh = new ZXYHhttp();
                    read.Open();
                    DataSet ds = read.getDataSet("select fid from T_CN_BANKTRANSBILL where FSeriaNum<>'' and FSubResult='交易成功'");
                    if (ds.Tables[0].Rows.Count > 0)
                    {
                        foreach (DataRow fids in ds.Tables[0].Rows)
                        {
                            string fid = fids["fid"].ToString();
                            DataSet datas = read.getDataSet("exec proc_getBanktransResult_jmy '" + fid + "'");
                            if (datas.Tables[0].Rows.Count > 0)
                            {
                                url = datas.Tables[0].Rows[0].ItemArray[0].ToString();
                                action = datas.Tables[0].Rows[0].ItemArray[1].ToString();
                                userName = datas.Tables[0].Rows[0].ItemArray[2].ToString();
                                clientID = datas.Tables[0].Rows[0].ItemArray[3].ToString();
                            }

                            XmlDocument xml = zxyh.GetXml(action, userName, clientID);
                            //调用单笔支付接口
                            string data = zxyh.HttpPost(url + action, xml.InnerXml);
                            XmlDocument xmlData = new XmlDocument();
                            xmlData.LoadXml(data);
                            XmlNode xmlNode = xmlData.DocumentElement;
                            string status = xmlNode.SelectSingleNode("status").InnerText;
                            string statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                            //提示银行付款发起失败！
                            string sql = "update T_CN_BANKTRANSBILL set FSubResult = '" + statustext + "' WHERE FID = '" + fid + "'";
                            read.getDataSet(sql);
                        }
                    }
                }
                catch (Exception e)
                {
                    LogMethod.Log1(e.Message);
                }


            }
            LogMethod.Log("aa","a","a");
            //本地测试
            
            
            if (command.Equals("aa"))
            {
                
                ZXYHhttp zxyh = new ZXYHhttp();
                //ReadKdData read = new ReadKdData(con);
                try
                {

                    //DataSet datas = read.getDataSet("exec proc_getSelBankacnt_JMY  '8110701012201269281'");
                    //LogMethod.Log("b", "b", "b");
                    //string url = datas.Tables[0].Rows[0].ItemArray[0].ToString();
                    //string action = datas.Tables[0].Rows[0].ItemArray[1].ToString();
                    //string userName = datas.Tables[0].Rows[0].ItemArray[2].ToString();
                    //string accountNo = datas.Tables[0].Rows[0].ItemArray[3].ToString();


                    string url = "http://192.168.110.203:6789/";
                    string action = "SKBALQRY";
                    string userName = "YCZJ003_ZL";
                    string accountNo = "8110701012201269281";






                    XmlDocument xml = zxyh.GetXml(action, userName, accountNo);

                    string data = zxyh.HttpPost(url , "<?xml version=\"1.0\" encoding=\"GBK\"?><stream><action>SKBALQRY</action><userName>YCZJ003_ZL</userName><list name=\"userDataList\"><row><accountNo>8110701012201269281</accountNo></row></list></stream>");
                    LogMethod.Log1(data);

                    XmlDocument xmlData = new XmlDocument();
                    xmlData.LoadXml(data);

                    XmlNode xmlNode = xmlData.DocumentElement;

                    string status = xmlNode.SelectSingleNode("status").InnerText;
                    string statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                    LogMethod.Log1(status+":"+ statustext);
                    //2、根据银行账号 接口查询 中信银行 该银行账号余额
                    if (!status.Equals("AAAAAAA"))
                    {

                    }
                    else
                    {
                        LogMethod.Log1("AAAA");
                        //3、获取余额信息
                        //账号余额
                        string balance = ((XmlNode)xmlData.GetElementsByTagName("row")[0]).SelectSingleNode("balance").InnerText;
                        //可用余额
                        string usableBalance = ((XmlNode)xmlData.GetElementsByTagName("row")[0]).SelectSingleNode("usableBalance").InnerText;

                        string fcxdate = DateTime.Now.ToString();
                    }
                }
                catch (Exception e)
                {
                    LogMethod.Log1(e.Message);
                }

            }

        }
        static string xml(ReadKdData read, XmlNode xmlNode, XmlDocument xmlData,string SerialNum,string banknum,string time,string data)
        {

            //获取组织编码
            string accountName = xmlNode.SelectSingleNode("accountName").InnerText;
            DataSet ds = read.getDataSet("select fnumber,a.FORGID forgid from  T_ORG_Organizations a inner join  T_ORG_Organizations_L b on a.FORGID=b.FORGID and b.fname<>'' where b.fname='" + accountName + "'");
            string accfid;
            string accfnumber;
            if (ds.Tables[0].Rows.Count > 0)
            {
                accfnumber = ds.Tables[0].Rows[0].ItemArray[0].ToString();
                accfid = ds.Tables[0].Rows[0].ItemArray[1].ToString();
            }
            else
            {
                LogMethod.Log1("date:" + time + "，流水号：" + SerialNum + ",查询组织：" + accountName + " 时，未查询到编码");
                read.getDataSet("update getSerial_zzb set flag=2 where SerialNum='" + SerialNum + "'");
                return "continue";
            }
            //账号
            string accountNo = xmlNode.SelectSingleNode("accountNo").InnerText;
            //开户行
            string openBankName = xmlNode.SelectSingleNode("openBankName").InnerText;
            //返回记录数
            string returnRecords = xmlNode.SelectSingleNode("returnRecords").InnerText;
            XmlNodeList list = xmlData.GetElementsByTagName("list");
            //获取webapi信息
            DataSet configs = read.getDataSet("exec proc_getConfid_JMY");
            string kdurl = configs.Tables[0].Rows[0].ItemArray[3].ToString();
            string dbid = configs.Tables[0].Rows[0].ItemArray[4].ToString();
            string uid = configs.Tables[0].Rows[0].ItemArray[5].ToString();
            string pwd = configs.Tables[0].Rows[0].ItemArray[6].ToString();
            SaveToKingdee client = new SaveToKingdee(kdurl, dbid, uid, pwd);

            Boolean flag = true;
            StringBuilder sb = new StringBuilder();
            if (list.Count > 0)
            {

                string MessageReturned ;
                decimal tranAmount;
                string tranDate ;
                string fnumber = string.Empty;
                string oppAccountNo;
                string oppAccountName;
                string fflag=string.Empty;
                XmlNodeList row = list[0].SelectNodes("row");
                foreach (XmlNode item in row)
                {
                    Boolean flag1 = false;
                    oppAccountName = item.SelectSingleNode("oppAccountName").InnerText;
                    DataSet ds1 = read.getDataSet("exec proc_getSupOrEmp_jmy '" + oppAccountName + "'");
                    if (ds1.Tables[0].Rows.Count > 0)
                    {
                        fflag = ds1.Tables[0].Rows[0].ItemArray[0].ToString();
                        fnumber = ds1.Tables[0].Rows[0].ItemArray[1].ToString();
                    }
                    else
                    {
                        LogMethod.Log1("date:"+time+"，流水号：" + SerialNum + ",查询往来单位：" + oppAccountName + " 时，未查询到编码");
                        flag1 = true;
                    }
                    oppAccountNo = item.SelectSingleNode("oppAccountNo").InnerText;
                    tranAmount = Convert.ToDecimal(item.SelectSingleNode("tranAmount").InnerText);
                    tranDate = item.SelectSingleNode("tranDate").InnerText;
                    string oppOpenBankName = item.SelectSingleNode("oppOpenBankName").InnerText;
                    string purpose = item.SelectSingleNode("purpose").InnerText;
                    //string sumTranNo = item.SelectSingleNode("sumTranNo").InnerText;

                    //交易类型 char(2)  02：账户支出；03：账户收入
                    //生成对账单数据。当交易状态为02时，生成对账单明细，跳出循环不生成收款单
                    if (item.SelectSingleNode("tranType").InnerText.Equals("02"))
                    {
                        sb.Append("{\"FEntryID\":0, \"FTRANSDATE\":\"" + time + "\",\"FDEBITAMOUNT \":\"" + tranAmount + "\", \"FOPPOSITEBANKACNTNO\": \"" + oppAccountNo + "\",\"FOPPOSITECCOUNTNAME\": \"" + oppAccountName + "\",\"FACCOUNTINGSERIALNO\": \"" + oppOpenBankName + "\",\"FEXPLANATION \": \"" + purpose + "\"},");
                        continue;
                    }
                    else
                    {
                        sb.Append("{\"FEntryID\":0, \"FTRANSDATE\":\"" + time + "\",\"FCREDITAMOUNT \":\"" + tranAmount + "\", \"FOPPOSITEBANKACNTNO\": \"" + oppAccountNo + "\",\"FOPPOSITECCOUNTNAME\": \"" + oppAccountName + "\",\"FACCOUNTINGSERIALNO\": \"" + oppOpenBankName + "\",\"FEXPLANATION \": \"" + purpose + "\"},");
                    }

                    #region 收款单保存数据
                    if (flag1) continue;
                    string json = jsons(accfnumber, time, fnumber, tranAmount, accountNo, oppAccountNo, oppAccountName, fflag);
                    MessageReturned = client.Save("AR_RECEIVEBILL", json);
                    if (!MessageReturned.Equals("false"))
                    {
                        if (JObject.Parse(MessageReturned)["Result"]["ResponseStatus"]["IsSuccess"].ToString().Equals("True"))
                        {
                            LogMethod.Log1("流水号：" + SerialNum + " 收款单保存成功! " + MessageReturned);
                        }
                        else
                        {
                            flag = false;
                            LogMethod.Log1("流水号：" + SerialNum + " 收款单保存失败! " + MessageReturned);
                            LogMethod.Log1(json);
                        }
                    }
                    else
                    {
                        flag = false;
                        LogMethod.Log1("云星空登录验证失败，查看配置！");
                    }
                    #endregion 收款单保存数据
                }
                #region 银行对账单保存数据
                string json2 = jsons2("", banknum, time, sb.Remove(sb.Length - 1, 1).ToString());
                MessageReturned = client.Save("CN_BANKACNTSTATE", json2);
                if (!MessageReturned.Equals("false"))
                {
                    if (JObject.Parse(MessageReturned)["Result"]["ResponseStatus"]["IsSuccess"].ToString().Equals("True"))
                    {
                        LogMethod.Log1("流水号：" + SerialNum + " 对账单保存成功! " + MessageReturned);
                        string id=JObject.Parse(MessageReturned)["Result"]["ResponseStatus"]["SuccessEntitys"][0]["Id"].ToString();
                        read.getDataSet("update T_CN_BANKACNTSTATE set FCREATEORGID='"+ accfid + "'  where  fid='" + id + "'");
                    }
                    else
                    {
                        flag = false;
                        LogMethod.Log1("流水号：" + SerialNum + " 对账单保存失败! " + MessageReturned);
                        LogMethod.Log1(json2);
                    }
                }
                else
                {
                    flag = false;
                    LogMethod.Log1("云星空登录验证失败，查看配置！");
                }
                #endregion 银行对账单保存数据

            }
            if (flag)
            {
                read.getDataSet("update getSerial_zzb set flag=1 where SerialNum='" + SerialNum + "'");
            }
            read.getDataSet("update getSerial_zzb set result='" + data + "' where SerialNum='" + SerialNum + "'");
            return "break";
        }

        /// <summary>
        /// 生成收款单json
        /// </summary>
        /// <param name="org">组织编码</param>
        /// <param name="tranDate">交易日期</param>
        /// <param name="customer">客户编码</param>
        /// <param name="tranAmount">交易金额</param>
        /// <param name="banknum">我方账户</param>
        /// <param name="acc">对方账户</param>
        /// <param name="accname">对方账户名称</param>
        /// <param name="fflag">标识1.供应商,2.员工,3其他.客户</param>
        /// <returns></returns>
        static string jsons(string org,string tranDate,string customer,decimal tranAmount,string banknum,string acc,string accname,string fflag)
        {
            string json = string.Empty;
            string type = string.Empty;
            //
            if (fflag.Equals("1"))
            {
                type = "\"FCONTACTUNITTYPE\": \"BD_Supplier\",\"FPAYUNITTYPE\": \"BD_Supplier\",";
            }
            else if(fflag.Equals("2"))
            {
                type = "\"FCONTACTUNITTYPE\": \"BD_Empinfo\",\"FPAYUNITTYPE\": \"BD_Empinfo\",";
            }
            else
            {
                type = "\"FCONTACTUNITTYPE\": \"BD_Customer\",\"FPAYUNITTYPE\": \"BD_Customer\",";
            }

            return json = " { \"IsAutoSubmitAndAudit\":true," +
            "\"ValidateFlag\":false," +
            "\"Model\": {" +
            " \"FID\": 0,\"FBillTypeID\": {\"FNUMBER\": \"SKDLX02_SYS\"}," +
            "\"FPAYORGID\": {\"FNumber\": \"" + org + "\"},\"FSETTLEORGID\": {\"FNumber\": \"" + org + "\"},\"FSALEORGID\": {\"FNumber\": \"" + org + "\"}," +
            "\"FDATE\":\"" + tranDate + "\"," +
            type+
            "\"FCONTACTUNIT\": {\"FNumber\": \"" + customer + "\"},\"FPAYUNIT\": {\"FNumber\": \"" + customer + "\"}," +
            "\"FCURRENCYID\": {\"FNumber\": \"PRE001\"},\"FSETTLECUR\": {\"FNUMBER\": \"PRE001\"},\"FSETTLEMAINBOOKID\": {\"FNUMBER\": \"PRE001\"}," +
            "\"FRECEIVEBILLENTRY\": [" +
            "{\"FSETTLETYPEID\": {\"FNumber\": \"JSFS04_SYS\"}," +
            "\"FPURPOSEID\": {\"FNumber\": \"SFKYT01_SYS\"}," +
            "\"FRECTOTALAMOUNTFOR\": " + tranAmount + ",\"FRECAMOUNTFOR_E\": " + tranAmount + "," +
            "\"FACCOUNTID\": {\"FNumber\": \"" + banknum + "\"}," +
            "\"FOPPOSITEBANKACCOUNT\": \"" + acc + "\"," +
            "\"FOPPOSITECCOUNTNAME\": \"" + accname + "\"" +
            "}]}}";
            
        }

        /// <summary>
        /// 生成对账单json
        /// </summary>
        /// <param name="bankid">银行id</param>
        /// <param name="bankantid">银行账号id</param>
        /// <param name="time">时间</param>
        /// <param name="entry">明细</param>
        /// <returns></returns>
        static string jsons2(string org, string bankantid, string time,string entry)
        {

            string json = " { \"IsAutoSubmitAndAudit\":true," +
                "\"ValidateFlag\":false," +
                "\"Model\": {" +
                " \"FID\": 0," +
                "\"FBANKACNTID\": {\"FNumber\": \"" + bankantid + "\"}," +
                "\"FCURRENCYID\": {\"FNumber\": \"PRE001\"},"+
                "\"FBEGINDATE\":\"" + time+ "\"," +
                "\"FENDDATE\":\"" + time+ "\"," +
                "\"FEntity\": ["+entry+"]}}";
            return json;
        }



        
    }
}
