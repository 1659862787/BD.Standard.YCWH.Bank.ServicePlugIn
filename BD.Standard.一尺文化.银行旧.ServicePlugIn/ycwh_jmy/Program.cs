using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using HttpClient;
using Newtonsoft.Json.Linq;

namespace ycwh_jmy
{
    class Program
    {
        #region configuration information

        //企业微信url
        public static String url = ConfigurationManager.AppSettings["url"];
        //企业微信部门url
        public static String depturl = ConfigurationManager.AppSettings["depturl"];
        //企业id
        public static String corpid = ConfigurationManager.AppSettings["corpid"];
        //应用密钥
        public static String corpsecret = ConfigurationManager.AppSettings["corpsecret"];

        //费用报销
        public static String fy = ConfigurationManager.AppSettings["fy"];
        //报销
        public static String bx = ConfigurationManager.AppSettings["bx"];
        //借款
        public static String jk = ConfigurationManager.AppSettings["jk"];
        //银行系统地址
        public static String yhurl = ConfigurationManager.AppSettings["yhurl"];
        //银行系统接口请求用户名
        public static String yhusername = ConfigurationManager.AppSettings["yhusername"];

       /* #endregion
        static void Main(string[] args)
        {
            #region OPEN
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
            #endregion

            #region 获取企微token，部门信息，连接云星空数据库
            try
            {
                GetHTTP getHttp = new GetHTTP();
                ReadKdData readqw = new ReadKdData(ConfigurationManager.AppSettings["con"]);
                readqw.Open();
                string tokenurl = url + "gettoken";
                Dictionary<string, string> dic = new Dictionary<string, string>();
                dic.Add("corpid", corpid);
                dic.Add("corpsecret", corpsecret);
                string access_token = JObject.Parse(getHttp.get(tokenurl, dic))["access_token"].ToString();
                dic.Clear();
                string result = getHttp.get(depturl + "?access_token=" + access_token, dic);
                JArray departs = (JArray)JObject.Parse(result)["department"];
                for (int i = 0; departs.Count > 0; i++)
                {
                    string id = departs[i]["id"].ToString();
                    string name = departs[i]["name"].ToString();
                    if (name.Contains("一尺花园"))
                    {
                        name = name.Substring(0, name.IndexOf("）") + 1);
                        DataSet db = readqw.getDataSet(" select 星空id,企微编码,企微名称 from 组织机构 where name='" + name + "'");
                        if (db.Tables[0].Rows.Count > 0)
                        {
                            string 星空id = db.Tables[0].Rows[0].ItemArray[0].ToString();
                            string 企微编码 = db.Tables[0].Rows[0].ItemArray[1].ToString();
                            string 企微名称 = db.Tables[0].Rows[0].ItemArray[2].ToString();
                            if (!企微编码.Equals(id) && !企微名称.Equals(name))
                            {
                                DataSet update = readqw.getDataSet(string.Format(" update from 组织机构 set 企微编码='{0}', 企微名称='{1}'where fid='{2}'", id, name, 星空id));
                                if (db.Tables[0].Rows[0].ItemArray[0].ToString().Equals("0")) LogMethod.Log1("失败信息==>星空id:" + 星空id + " 更新数据：名称、id" + name + "、" + id);
                            }
                        }
                    }

                }
                readqw.Dispose();
                Console.WriteLine(result);
            }
            catch (Exception e) { LogMethod.Log("请联系管理员!", e.Message, ""); }


        }*/






        //#endregion 获取企微token，部门信息，连接云星空数据库




        public static string SetJson(string fbillno, string fdate, string wllx, string wldw, string zz, string FCOSTID, string qwfkrq, string fksqje, string yhzh, string yhm, string khh, string beizhu)
        {
            string json = "{\"Model\": {" +
                "\"FID\": 0,\"FBILLTYPEID\": {\"FNUMBER\": \"FKSQ002_SYS\"}," +
                "\"FBillNo\": \"" + fbillno + "\"," +
                "\"FDATE\": \"" + fdate + "\"," +
                "\"FCONTACTUNITTYPE\": \"" + wllx + "\"," +
                "\"FCONTACTUNIT\": {\"FNumber\": \"" + wldw + "\"}," +
                "\"FRECTUNITTYPE\": \"" + wllx + "\"," +
                "\"FRECTUNIT\": {\"FNumber\": \"" + wldw + "\"}," +
                "\"FCURRENCYID\": {\"FNumber\": \"PRE001\"}," +
                "\"FPAYORGID\": {\"FNumber\": \"" + zz + "\"}," +
                "\"FSETTLEORGID\": {\"FNumber\": \"" + zz + "\"}," +
                //"\"FDOCUMENTSTATUS\": \"Z\"," +
                //"\"FCANCELSTATUS\": \"A\"," +
                //"\"FIsCredit\": false," +
                "\"FAPPLYORGID\": {\"FNumber\": \"" + zz + "\"}," +
                "\"FSETTLECUR\": {\"FNUMBER\": \"PRE001\"}," +
                //"\"FISCARRYRATE\": false," +
                //"\"FMoreReceive\": false," +
                "\"FPAYAPPLYENTRY\": [{" +
                    "\"FCOSTID\": {\"FNUMBER\": \"" + FCOSTID + "\"}," +
                    //"\"FEXPENSEDEPTID\": {\"FNUMBER\": \"63\"}," +
                    "\"FSETTLETYPEID\": {\"FNumber\": \"JSFS04_SYS\"}," +
                    "\"FPAYPURPOSEID\": {\"FNumber\": \"SFKYT12_SYS\"}," +
                    "\"FENDDATE\": \"" + qwfkrq + "\"," +
                    "\"FEXPECTPAYDATE\": \"" + qwfkrq + "\"," +
                    "\"FAPPLYAMOUNTFOR\": " + fksqje + "," +
                    "\"FEACHBANKACCOUNT\": \"" + yhzh + "\"," +
                    "\"FEACHCCOUNTNAME\": \"" + yhm + "\"," +
                    "\"FEACHBANKNAME\": \"" + khh + "\"," +
                    "\"FDescription\": \"" + beizhu + "\"" +
                    "}]" +
               "}}";
            return json;
        }
        static void Main(string[] args)
        {
            #region OPEN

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

            #endregion

            #region Enterprise WeChat timing task

            QYWXhttp qywx = new QYWXhttp();

           // ReadKdData readqw = new ReadKdData(ConfigurationManager.AppSettings["con"]);

            //打开连接
            //readqw.Open();

            #region 获取token

            string tokenurl = url + "gettoken";
            Dictionary<string, string> dic = new Dictionary<string, string>();
            dic.Add("corpid", corpid);
            dic.Add("corpsecret", corpsecret);
            qywx.access_token = JObject.Parse(qywx.GetToKen(tokenurl, dic))["access_token"].ToString();

            #endregion

            #region ALL

            //获取所有审批数据单号
            var starttime = (DateTime.Now.AddDays(-1).ToUniversalTime().Ticks - 621355968000000000) / 10000000;
            var endtime = (DateTime.Now.ToUniversalTime().Ticks - 621355968000000000) / 10000000;
            string allurl = url + "oa/getapprovalinfo";

            #endregion
            #region 费用
            if (command.Equals("fy"))
            {
                try
                {
                    int pagesize = 100;

                    string fyjson = "";
                    string fydata = "";
                    fyjson = qywx.GenerateJson(starttime.ToString(), endtime.ToString(), pagesize, fy);
                    fydata = qywx.PostApproval(allurl, qywx.access_token, fyjson);
                    string sqlallinsert = "";
                    //查询的数据不为0时   每天同步一次
             /*       if (JObject.Parse(fydata)["sp_no_list"].Count() > 0)
                    {
                        foreach (var item in JObject.Parse(fydata)["sp_no_list"])
                        {
                            DataSet ds = readqw.getDataSet("select count(sp_no) from allnumbers where sp_no = '" + item + "' ");
                            if (int.Parse(ds.Tables[0].Rows[0][0].ToString()) == 0)
                            {
                                sqlallinsert += string.Format("insert into allnumbers values('{0}','0','{1}','0','','')", item.ToString(), "费用");
                            }
                        }
                        //readqw.exeSql(sqlallinsert);
                        //判断数据是否有超过100条
                        while (fydata.Contains("next_cursor"))
                        {
                            pagesize = pagesize + 100;
                            fyjson = qywx.GenerateJson(starttime.ToString(), endtime.ToString(), pagesize, fy);
                            fydata = qywx.PostApproval(allurl, qywx.access_token, fyjson);
                            return;
                        }
                    }
                    else
                    {
                        throw new Exception("未查询到明细数据! 查询时间：" + DateTime.Now.ToString());
                    }*/
                    //查询明细

                    string fydetailurl = url + "oa/getapprovaldetail";
                    string fydetailjson = "{\"sp_no\":\"" + "202407030029" + "\"}";
                    string jj = qywx.PostApproval(fydetailurl, qywx.access_token, fydetailjson);

                    string zuzhi = "";//组织
                    string fylx = "";//费用类型
                    string FAPPLYAMOUNTFOR = "";//付款金额
                    string FENDDATE = "";//期望付款日期
                    string fkrname = "";//收款人姓名
                    string wllx = "";//往来类型
                    string FCONTACTUNIT = "";//往来类型
                    string fkrzh = "";//收款人账号
                    string khh = "";//开户行
                    string beizhu = "";//备注
                    string fylxnb = "";//费用类型类别
                    string kdzznb = "";

                    JArray js = (JArray)JObject.Parse(jj)["info"]["apply_data"]["contents"];
                    //发起人id
                    string userid = JObject.Parse(jj)["info"]["applyer"]["userid"].ToString();
                    string urluser = url + "user/get";
                    string user = qywx.GetUser(urluser + "?access_token=" + qywx.access_token + "&userid=" + userid);
                    string fnumber = string.Empty;
                    JArray message = (JArray)JObject.Parse(user)["extattr"]["attrs"];
                    for (int i = 0; i < message.Count;i++)
                    {
                        JObject ordata1 = (JObject)message[i];
                        if (ordata1["name"].ToString().Equals("工号"))
                        {
                            fnumber = ordata1["value"].ToString();
                        }
                    }
                    for (int i = 0; i < js.Count;)
                    {
                        JObject contents = (JObject)js[i];
                        switch (contents["title"][0]["text"].ToString())
                        {

                            case "报销类型":
                                fylx = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                fylx = fylx.Equals("其他") ? "其它" : fylx;
                                string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                break;

                            case "部门":
                                zuzhi = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                string zzsql = "select FNUMBER from T_ORG_ORGANIZATIONS where fbmname = '" + zuzhi + "'";
                                break;

                            case "报销事由":
                                beizhu = contents["value"]["text"].ToString();
                                break;

                            //获取总金额
                            case "明细说明":
                                FAPPLYAMOUNTFOR = contents["value"]["stat_field"][0]["value"].ToString();
                                break;
                        }
                    }




/*
                    #region test one
                    //审批单号：
                    string fbillno = JObject.Parse(jj)["info"]["sp_no"].ToString();

                    //审批名称：
                    string fname = JObject.Parse(jj)["info"]["sp_name"].ToString();

                    //审批时间：
                    DateTime startTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));//当地时区
                    var time = startTime.AddSeconds(double.Parse(JObject.Parse(jj)["info"]["apply_time"].ToString()));

                    //申请组织（部门id）：（新增数据同步程序）   (匹配云星空 部门辅助字段（企业微信部门id）)
                    //string zuzhi = JObject.Parse(jj)["info"]["applyer"]["partyid"].ToString();
                    string zuzhi = JObject.Parse(jj)["info"]["apply_data"]["contents"][1]["value"]["selector"]["options"][0]["value"][0]["text"].ToString();

                    //费用类型==非原材料供应商？ 来往单位=09.005：来往单位=01.018）   判定来往单位，明细数据中费用项目
                    string fylx = JObject.Parse(jj)["info"]["apply_data"]["contents"][0]["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                    string FCONTACTUNIT = fylx.Equals("非原材料供应商") ? "09.005" : "01.018";//来往单位

                    //付款用途：其他支出 SFKYT12_SYS

                    //付款金额
                    string FAPPLYAMOUNTFOR = JObject.Parse(jj)["info"]["apply_data"]["contents"][3]["value"]["new_money"].ToString();

                    //期望付款日期
                    var FENDDATE = startTime.AddSeconds(double.Parse(JObject.Parse(jj)["info"]["apply_data"]["contents"][4]["value"]["date"]["s_timestamp"].ToString()));

                    //收款人姓名
                    string fkrname = JObject.Parse(jj)["info"]["apply_data"]["contents"][5]["value"]["text"].ToString();
                    //收款人账号
                    string fkrzh = JObject.Parse(jj)["info"]["apply_data"]["contents"][6]["value"]["new_number"].ToString();
                    //开户行
                    string khh = JObject.Parse(jj)["info"]["apply_data"]["contents"][7]["value"]["text"].ToString();
                    //备注
                    string beizhu = JObject.Parse(jj)["info"]["apply_data"]["contents"][12]["value"]["text"].ToString();

                    #endregion






                    //付款申请单保存json
                    string savejson = SetJson(fbillno, time.ToString(), "往来类型", FCONTACTUNIT, zuzhi, "明细费用项目", FENDDATE.ToString(), FAPPLYAMOUNTFOR, fkrzh, fkrname, khh, beizhu);*/
                    #endregion
                    string updateall = "";
                    //更新中间表企业微信审批状态  如果已审批 则生成erp单据
                    foreach (var item in JObject.Parse(fydata)["sp_no_list"])
                    {
                        ////获取单号明细
                        //string fydetailurl = url + "oa/getapprovaldetail";
                        //string fydetailjson = "{\"sp_no\":\"" + item + "\"}";
                        //string jj = qywx.PostApproval(fydetailurl, qywx.access_token, fydetailjson);
                        ////保存至金蝶云星空
                        //updateall += "udpate allnumbers set ";
                        //string savejson = "";
                        //SaveToKingdee.Save(savejson, "CN_PAYAPPLY", item.ToString());
                    }


                }
                catch (Exception e)
                {
                    LogMethod.Log("请联系管理员!", e.Message, "");
                }
            }
            #endregion

            #region 报销
            if (command.Equals("bx"))
            {
                string bxjson = qywx.GenerateJson(starttime.ToString(), endtime.ToString(), 100, bx);
                //单号
                string bxdata = qywx.PostApproval(allurl, qywx.access_token, bxjson);
                foreach (var item in JObject.Parse(bxdata)["sp_no_list"])
                {
                    //明细
                    string bxdetailurl = url + "oa/getapprovaldetail";
                    string bxdetailjson = "{\"sp_no\":\"202508250142\"}";
                    qywx.PostApproval(bxdetailurl, qywx.access_token, bxdetailjson);
                    //保存至金蝶云星空
                    string savejson = "";
                    SaveToKingdee.Save(savejson, "CN_PAYAPPLY", item.ToString());
                }
            }

            #endregion

            #region 借款
            if (command.Equals("jk"))
            {
                string jkjson = qywx.GenerateJson(starttime.ToString(), endtime.ToString(), 100, jk);
                string jkdata = qywx.PostApproval(allurl, qywx.access_token, jkjson);
                foreach (var item in JObject.Parse(jkdata)["sp_no_list"])
                {
                    string jkdetailurl = url + "oa/getapprovaldetail";
                    string jkdetailjson = "{\"sp_no\":\"202508250142\"}";
                    string v = qywx.PostApproval(jkdetailurl, qywx.access_token, jkdetailjson);
                    //保存至金蝶云星空
                    string savejson = "";
                    SaveToKingdee.Save(savejson, "CN_PAYAPPLY", item.ToString());

                }
            }
            #endregion

            //关闭连接释放资源
            //readqw.Dispose();



            #region Regular tasks of China CITIC Bank

            ZXYHhttp zxyh = new ZXYHhttp();
            ReadKdData read = new ReadKdData(ConfigurationManager.AppSettings["con"]);


            //付款单自动同步  未手动点击查询状态的付款单
            if (command.Equals("zxyhtb"))
            {
                //1、获取erp所有付款单中银行付款状态未成功的所有付款单单据编号(查询所有未完成转账付款单)
                DataSet fkds = read.getDataSet("exec proc_NoCompleteBill_JMY");
                foreach (DataRow item in fkds.Tables[0].Rows)
                {
                    //2、根据单据编号循环请求接口查询  每单付款的状态
                    XmlDocument billstatusxml = zxyh.GetXml("MBINTSTT", yhusername, item["FLSH"].ToString());
                    //查询付款状态 更新erp付款单   付款状态
                    string data = zxyh.HttpPost(yhurl + "MBINTSTT", billstatusxml.InnerXml);
                    XmlDocument xmlData = new XmlDocument();
                    xmlData.LoadXml(data);
                    XmlNode xmlNode = xmlData.DocumentElement;
                    //2.1、将获取的状态直接修改erp付款单该单据的   银行付款状态
                    string status = xmlNode.SelectSingleNode("status").InnerText;
                    string statustext = xmlNode.SelectSingleNode("statusText").InnerText;
                    if (!status.Equals("AAAAAAA"))
                    {
                        //可以修改   可  不修改
                        string sql = "UPDATE T_AP_PAYBILL SET  fyhstatustext = '" + statustext + "' WHERE FID = '" + item["FID"].ToString() + "'";
                        read.exeSql(sql);
                        LogMethod.Log(item["FBILLNO"].ToString(), "已更新，" + statustext + "！", xmlData.InnerXml);
                    }
                    else
                    {
                        //修改成银行付款成功
                        string sql = "UPDATE T_AP_PAYBILL SET  fyhstatustext = '" + statustext + "' WHERE FID = '" + item["FID"].ToString() + "'";
                        read.exeSql(sql);
                        LogMethod.Log(item["FBILLNO"].ToString(), "已更新，交易成功！", xmlData.InnerXml);
                    }
                }
            }

            //银行账号流水同步  当天23.00同步当天数据
            if (command.Equals("zxyhls"))
            {
                #region 账号流水同步生成到  ，  ERP 银行账号的 账号流水中
                //查询erp所有银行账号
                DataSet fkds = read.getDataSet("SELECT FBANKACNTID,FNUMBER FROM T_CN_BANKACNT WHERE FUSEORGID = 1");
                if (fkds.Tables[0].Rows.Count > 0)
                {
                    foreach (DataRow item in fkds.Tables[0].Rows)
                    {
                        int startnumber = 1;
                        int pagenumber = 20;
                        //请求代码，用户名，银行账号，交易类型（01 all,02 支出，03 收入），起始记录号，page（最大20条）
                        XmlDocument detailedxml = zxyh.GetBillXml("MBTRNCOL", yhusername, item["FNUMBER"].ToString(), "01", startnumber, pagenumber);
                        //请求 多银行账户当交易明细查询
                        string data = zxyh.HttpPost(yhurl + "MBTRNCOL", detailedxml.InnerXml);
                        //
                        XmlDocument xmlData = new XmlDocument();
                        xmlData.LoadXml(data);

                        XmlNode xmlNode = xmlData.DocumentElement;
                        //获取请求状态
                        string status = xmlNode.SelectSingleNode("status").InnerText;
                        //获取请求状态文本
                        string statustext = xmlNode.SelectSingleNode("statusText").InnerText;

                        if (status.Equals("AAAAAAA"))
                        {
                            //数据 插入至 中间表
                            string sql = "";

                            //


                        }
                        else
                        {
                            LogMethod.Log(item["FNUMBER"].ToString(), "该账号流水查询失败！", xmlData.InnerXml);
                        }
                    }
                }
                #endregion
            }
            #endregion
        }
    }
}
#endregion