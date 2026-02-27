using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Net;
using System.Security.Policy;
using System.Text;
using System.Xml;
using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Bill.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Msg;
using Kingdee.BOS.Log;
using Kingdee.BOS.Orm.DataEntity;
using Newtonsoft.Json.Linq;
using static System.Net.WebRequestMethods;

namespace Kingdee_GetApprovalDetails_news1
{
    [Description("企业微信审批详情，生成付款申请单")]
    public class ApprovalDetails : AbstractBillPlugIn
    {
        public override void BarItemClick(BarItemClickEventArgs e)
        {
            base.BarItemClick(e);
            if (e.BarItemKey == "QQJU_tbButton_2")//按钮标识
            {

                try
                {
                    //获取明细行数
                    DynamicObjectCollection s = this.View.Model.GetEntityDataObject(this.View.BusinessInfo.GetEntryEntity("F_QQJU_Entity"));
                    //参数配置
                    DynamicObjectCollection config = DBUtils.ExecuteDynamicObject(this.Context, "exec proc_getConfid_JMY");
                    if (s.Count > 0)
                    {
                        string url = config[0]["url"].ToString();//"https://qyapi.weixin.qq.com/cgi-bin/";//存储查询 固定值
                        string corpid = config[0]["corpid"].ToString();//"wwa86bb4cbd9cb76f6";
                        string corpsecret = config[0]["corpsecret"].ToString();//"wZlX3Efe9UMfLdQ-nyd8ZpXOimlwrgNvgq9wAGiArBE";
                        QYWXhttp qywx = new QYWXhttp();//企业微信 请求 类

                        #region GetToken
                        string tokenurl = url + "gettoken";
                        Dictionary<string, string> dic = new Dictionary<string, string>();
                        dic.Add("corpid", corpid);
                        dic.Add("corpsecret", corpsecret);
                        qywx.access_token = JObject.Parse(qywx.GetToKen(tokenurl, dic))["access_token"].ToString();

                        #endregion
                        StringBuilder tishi = new StringBuilder();
                        //SaveToKingdee tokd = new SaveToKingdee("http://222.71.236.98/k3cloud/", "636907f4632339", "administrator", "kingdee@123");
                        SaveToKingdee tokd = new SaveToKingdee(config[0]["kdurl"].ToString(), config[0]["dbid"].ToString(), config[0]["uid"].ToString(), config[0]["pwd"].ToString());
                        foreach (var item in s)
                        {
                            string fydetailurl = url + "oa/getapprovaldetail";
                            string fydetailjson = "{\"sp_no\":\"" + item["F_QQJU_Text"].ToString() + "\"}";//填写的编号
                            string jj = qywx.PostApproval(fydetailurl, qywx.access_token, fydetailjson);

                            #region 获取企业微信json中信息

                            //审批单号：
                            string fbillno = JObject.Parse(jj)["info"]["sp_no"].ToString();

                            //审批名称：
                            string fname = JObject.Parse(jj)["info"]["sp_name"].ToString();

                            //审批时间：
                            DateTime startTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));//当地时区
                            var time = startTime.AddSeconds(double.Parse(JObject.Parse(jj)["info"]["apply_time"].ToString()));

                            JArray js = (JArray)JObject.Parse(jj)["info"]["apply_data"]["contents"];


                            /*//申请组织（部门id）：（新增数据同步程序）   (匹配云星空 部门辅助字段（企业微信部门id）)
                            //string zuzhi = JObject.Parse(jj)["info"]["applyer"]["partyid"].ToString();
                            string zuzhi = js[2]["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                            string zzsql = "select FNUMBER from T_ORG_ORGANIZATIONS where fbmname = '" + zuzhi + "'";
                            DynamicObjectCollection kdz = DBUtils.ExecuteDynamicObject(this.Context, zzsql);
                            string kdzznb = "";
                            if (kdz.Count > 0)
                            {
                                kdzznb=kdz[0]["FNUMBER"].ToString();
                            }
                            else
                            {
                                this.View.ShowErrMessage("未查询到该审批单据申请部门，请配置该组织的企业微信部门ID");
                            }*/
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
                            string Fpay = "";
                            Boolean flag=false;
                            if (fname.Equals("费用付款"))
                            {
                                /*//费用类型==非原材料供应商？ 来往单位=09.005：来往单位=01.018）   判定来往单位，明细数据中费用项目
                                fylx = js[0]["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                fylx = fylx.Equals("其他") ? "其它" : fylx;
                                string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                DynamicObjectCollection fyxms = DBUtils.ExecuteDynamicObject(this.Context, fyxmsql);
                                fylxnb = fyxms[0]["FNUMBER"].ToString();
                                FAPPLYAMOUNTFOR = js[3]["value"]["new_money"].ToString();
                                FENDDATE = startTime.AddSeconds(double.Parse(js[4]["value"]["date"]["s_timestamp"].ToString())).ToString();
                                fkrname = js[5]["value"]["text"].ToString();
                                DataSet ds = DBUtils.ExecuteDataSet(this.Context, "exec proc_getfromid_JMY '" + fkrname + "','" + fylx + "'");
                                if (ds.Tables[0].Rows.Count > 0)
                                {
                                    wllx = ds.Tables[0].Rows[0]["fromid"].ToString();
                                    FCONTACTUNIT = ds.Tables[0].Rows[0]["FNUMBER"].ToString();
                                }
                                if (ds.Tables[1].Rows.Count > 0)
                                {
                                    wllx = ds.Tables[1].Rows[0]["fromid"].ToString();
                                    FCONTACTUNIT = ds.Tables[1].Rows[0]["FNUMBER"].ToString();
                                }
                                if (ds.Tables[2].Rows.Count > 0)
                                {
                                    wllx = ds.Tables[2].Rows[0]["fromid"].ToString();
                                    FCONTACTUNIT = ds.Tables[2].Rows[0]["FNUMBER"].ToString();
                                }
                                DataSet ds1 = DBUtils.ExecuteDataSet(this.Context, "exec proc_getbank_jmy '" + fkrname + "'");
                                if(ds1.Tables[0].Rows.Count > 0)
                                {
                                    fkrzh = ds1.Tables[0].Rows[0]["code"].ToString();
                                    khh = ds1.Tables[0].Rows[0]["bankname"].ToString();
                                }
                                beizhu = js[12]["value"]["text"].ToString();
*/

                                for (int i = 0; i < js.Count; i++)
                                {
                                    JObject contents = (JObject)js[i];
                                    switch (contents["title"][0]["text"].ToString())
                                    {

                                        case "费用类型":
                                            fylx = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                            fylx = fylx.Equals("其他") ? "其它" : fylx;
                                            string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                            DynamicObjectCollection fyxms = DBUtils.ExecuteDynamicObject(this.Context, fyxmsql);
                                            if (fyxms.Count > 0) fylxnb = fyxms[0]["FNUMBER"].ToString();
                                            else
                                            {
                                                //this.View.ShowErrMessage("请在erp维护费用类型！");
                                                tishi.Append("编号："+ item["F_QQJU_Text"].ToString()+ "生成失败，请在erp维护费用类型!\r\n");
                                                flag =true;
                                            }
                                            break;

                                        case "部门":
                                            if (contents["value"]["selector"]["options"][0]["value"][0]["lang"].ToString().Equals("en"))
                                            {
                                                zuzhi = contents["value"]["selector"]["options"][0]["value"][1]["text"].ToString();
                                            }
                                            else
                                            {
                                                zuzhi = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                            }
                                            string zzsql = "select FNUMBER from T_ORG_ORGANIZATIONS where fbmname = '" + zuzhi + "' AND FFORBIDSTATUS='A'";
                                            DynamicObjectCollection kdz = DBUtils.ExecuteDynamicObject(this.Context, zzsql);
                                            if (kdz.Count > 0) kdzznb = kdz[0]["FNUMBER"].ToString();
                                            else {
                                                //this.View.ShowErrMessage("未查询到该审批单据申请部门，请配置该组织的企业微信部门ID");
                                                tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "生成失败，未查询到该审批单据申请部门，请配置该组织的企业微信部门ID！\r\n");
                                                flag = true;
                                            }
                                            break;

                                        case "付款事由":
                                            beizhu = contents["value"]["text"].ToString();
                                            break;

                                        case "付款金额":
                                            FAPPLYAMOUNTFOR = contents["value"]["new_money"].ToString();
                                            break;

                                        case "付款日期":
                                            FENDDATE = startTime.AddSeconds(double.Parse(contents["value"]["date"]["s_timestamp"].ToString())).ToString();
                                            break;

                                        case "收款人名称":
                                            fkrname = contents["value"]["text"].ToString();
                                            DataSet ds = DBUtils.ExecuteDataSet(this.Context, "exec proc_getfromid_JMY '" + fkrname + "','" + fylx + "'");
                                            if (ds.Tables[0].Rows.Count > 0)
                                            {
                                                wllx = ds.Tables[0].Rows[0]["fromid"].ToString();
                                                FCONTACTUNIT = ds.Tables[0].Rows[0]["FNUMBER"].ToString();
                                            }
                                            if (ds.Tables[1].Rows.Count > 0)
                                            {
                                                wllx = ds.Tables[1].Rows[0]["fromid"].ToString();
                                                FCONTACTUNIT = ds.Tables[1].Rows[0]["FNUMBER"].ToString();
                                            }
                                            if (ds.Tables[2].Rows.Count > 0)
                                            {
                                                wllx = ds.Tables[2].Rows[0]["fromid"].ToString();
                                                FCONTACTUNIT = ds.Tables[2].Rows[0]["FNUMBER"].ToString();
                                            }
                                            DataSet ds1 = DBUtils.ExecuteDataSet(this.Context, "exec proc_getbank_jmy '" + fkrname + "'");
                                            if (ds1.Tables[0].Rows.Count > 0)
                                            {
                                                fkrzh = ds1.Tables[0].Rows[0]["code"].ToString();
                                                khh = ds1.Tables[0].Rows[0]["bankname"].ToString();
                                            }
                                            break;
                                    }
                                }
                                Fpay = "SFKYT12_SYS";
                            }
                            else if (fname.Equals("报销"))
                            {

                                /* //费用类型==非原材料供应商？ 来往单位=09.005：来往单位=01.018）   判定来往单位，明细数据中费用项目
                                 fylx = js[0]["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                 fylx = fylx.Equals("其他") ? "其它" : fylx;
                                 string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                 DynamicObjectCollection fyxms = DBUtils.ExecuteDynamicObject(this.Context, fyxmsql);
                                 fylxnb = fyxms[0]["FNUMBER"].ToString();
                                 FAPPLYAMOUNTFOR = js[3]["value"]["stat_field"][0]["value"].ToString(); //付款金额
                                 FENDDATE = time.ToString();//期望付款日期

                                 //发起人id
                                 string userid = JObject.Parse(jj)["info"]["applyer"]["userid"].ToString();
                                 string urluser = url + "user/get";
                                 string user = qywx.GetUser(urluser + "?access_token=" + qywx.access_token + "&userid=" + userid);
                                 string fnumber = string.Empty;
                                 JArray message = (JArray)JObject.Parse(user)["extattr"]["attrs"];
                                 for (int i = 0; i < message.Count;)
                                 {
                                     JObject ordata1 = (JObject)message[i];
                                     if (ordata1["name"].ToString().Equals("工号"))
                                     {
                                         fnumber = ordata1["value"].ToString();
                                     }
                                 }
                                 if (!String.IsNullOrEmpty(fnumber)) { 
                                     DataSet ds = DBUtils.ExecuteDataSet(this.Context, "exec proc_getfromid_JMY '" + fnumber + "','" + fylx + "'");//查询  往来类型
                                     if (ds.Tables[0].Rows.Count > 0)
                                     {
                                         wllx = ds.Tables[0].Rows[0]["fromid"].ToString();
                                         FCONTACTUNIT = ds.Tables[0].Rows[0]["FNUMBER"].ToString();
                                     }
                                     if (ds.Tables[1].Rows.Count > 0)
                                     {
                                         wllx = ds.Tables[1].Rows[0]["fromid"].ToString();
                                         FCONTACTUNIT = ds.Tables[1].Rows[0]["FNUMBER"].ToString();
                                     }
                                     if (ds.Tables[2].Rows.Count > 0)
                                     {
                                         wllx = ds.Tables[2].Rows[0]["fromid"].ToString();
                                         FCONTACTUNIT = ds.Tables[2].Rows[0]["FNUMBER"].ToString();
                                     }
                                     DataSet ds1 = DBUtils.ExecuteDataSet(this.Context, "exec proc_getbank_jmy '" + fnumber + "'");
                                     if (ds1.Tables[0].Rows.Count > 0)
                                     {
                                         fkrzh = ds1.Tables[0].Rows[0]["code"].ToString();
                                         khh = ds1.Tables[0].Rows[0]["bankname"].ToString();
                                         fkrname = ds1.Tables[0].Rows[0]["name"].ToString(); 
                                     }
                                 }
                                 else
                                 {
                                     this.View.ShowErrMessage("未查询到申请人员的erp编码");
                                 }
                                 beizhu = js[2]["value"]["text"].ToString();//备注*/

                                for (int i = 0; i < js.Count; i++)
                                {
                                    JObject contents = (JObject)js[i];
                                    switch (contents["title"][0]["text"].ToString())
                                    {

                                        case "报销类型":
                                            fylx = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                            fylx = fylx.Equals("其他") ? "其它" : fylx;
                                            string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                            DynamicObjectCollection fyxms = DBUtils.ExecuteDynamicObject(this.Context, fyxmsql);
                                            if (fyxms.Count > 0) fylxnb = fyxms[0]["FNUMBER"].ToString();
                                            else
                                            {
                                                //this.View.ShowErrMessage("请在erp维护报销类型！");
                                                tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "生成失败，请在erp维护报销类型！\r\n");
                                                flag = true;
                                            }
                                            break;

                                        case "部门":
                                            zuzhi = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                            string zzsql = "select FNUMBER from T_ORG_ORGANIZATIONS where fbmname = '" + zuzhi + "'";
                                            DynamicObjectCollection kdz = DBUtils.ExecuteDynamicObject(this.Context, zzsql);
                                            if (kdz.Count > 0) kdzznb = kdz[0]["FNUMBER"].ToString();
                                            else {
                                                //this.View.ShowErrMessage("未查询到该审批单据申请部门，请配置该组织的企业微信部门ID");
                                                tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "生成失败，未查询到该审批单据申请部门，请配置该组织的企业微信部门ID！\r\n");
                                                flag = true;
                                            }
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
                                FENDDATE = time.ToString();//期望付款日期
                                //发起人id
                                string userid = JObject.Parse(jj)["info"]["applyer"]["userid"].ToString();
                                string urluser = url + "user/get";
                                string user = qywx.GetUser(urluser + "?access_token=" + qywx.access_token + "&userid=" + userid);
                                string fnumber = string.Empty;
                                JArray message = (JArray)JObject.Parse(user)["extattr"]["attrs"];
                                for (int i = 0; i < message.Count; i++)
                                {
                                    JObject ordata1 = (JObject)message[i];
                                    if (ordata1["name"].ToString().Equals("工号"))
                                    {
                                        fnumber = ordata1["value"].ToString();
                                    }
                                }
                                if (!String.IsNullOrEmpty(fnumber))
                                {
                                    DataSet ds = DBUtils.ExecuteDataSet(this.Context, "exec proc_getfromid_JMY '" + fnumber + "','" + fylx + "'");//查询  往来类型
                                    if (ds.Tables[0].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[0].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[0].Rows[0]["FNUMBER"].ToString();
                                    }
                                    if (ds.Tables[1].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[1].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[1].Rows[0]["FNUMBER"].ToString();
                                    }
                                    if (ds.Tables[2].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[2].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[2].Rows[0]["FNUMBER"].ToString();
                                    }
                                    DataSet ds1 = DBUtils.ExecuteDataSet(this.Context, "exec proc_getbank_jmy '" + fnumber + "'");
                                    if (ds1.Tables[0].Rows.Count > 0)
                                    {
                                        fkrzh = ds1.Tables[0].Rows[0]["code"].ToString();
                                        khh = ds1.Tables[0].Rows[0]["bankname"].ToString();
                                        fkrname = ds1.Tables[0].Rows[0]["name"].ToString();
                                    }
                                }
                                else
                                {
                                    //this.View.ShowErrMessage("未查询到申请人员的erp编码");
                                    tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "未查询到申请人员的erp编码,请在企业微信维护!\r\n");
                                    flag = true;
                                }
                                Fpay = "SFKYT10_SYS";

                            }
                            else if (fname.Equals("借款"))
                            {

                                /*fylx = js[0]["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                fylx = fylx.Equals("其他") ? "其它" : fylx;
                                string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                DynamicObjectCollection fyxms = DBUtils.ExecuteDynamicObject(this.Context, fyxmsql);
                                fylxnb = fyxms[0]["FNUMBER"].ToString();
                                FAPPLYAMOUNTFOR = js[3]["value"]["new_money"].ToString();
                                FENDDATE = startTime.AddSeconds(double.Parse(js[4]["value"]["date"]["s_timestamp"].ToString())).ToString();//期望付款日期

                                //发起人id
                                string userid = JObject.Parse(jj)["info"]["applyer"]["userid"].ToString();
                                string urluser = url + "user/get";
                                string user = qywx.GetUser(urluser + "?access_token=" + qywx.access_token + "&userid=" + userid);
                                string fnumber = string.Empty;
                                JArray message = (JArray)JObject.Parse(user)["extattr"]["attrs"];
                                for (int i = 0; i < message.Count;)
                                {
                                    JObject ordata1 = (JObject)message[i];
                                    if (ordata1["name"].ToString().Equals("工号"))
                                    {
                                        fnumber = ordata1["value"].ToString();
                                    }
                                }
                                if (!String.IsNullOrEmpty(fnumber))
                                {
                                    DataSet ds = DBUtils.ExecuteDataSet(this.Context, "exec proc_getfromid_JMY '" + fnumber + "','" + fylx + "'");//查询  往来类型
                                    if (ds.Tables[0].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[0].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[0].Rows[0]["FNUMBER"].ToString();
                                    }
                                    if (ds.Tables[1].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[1].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[1].Rows[0]["FNUMBER"].ToString();
                                    }
                                    if (ds.Tables[2].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[2].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[2].Rows[0]["FNUMBER"].ToString();
                                    }
                                    DataSet ds1 = DBUtils.ExecuteDataSet(this.Context, "exec proc_getbank_jmy '" + fnumber + "'");
                                    if (ds1.Tables[0].Rows.Count > 0)
                                    {
                                        fkrzh = ds1.Tables[0].Rows[0]["code"].ToString();
                                        khh = ds1.Tables[0].Rows[0]["bankname"].ToString();
                                        fkrname = ds1.Tables[0].Rows[0]["name"].ToString();
                                    }
                                }
                                else
                                {
                                    this.View.ShowErrMessage("未查询到申请人员的erp编码");
                                }
                                beizhu = js[9]["value"]["text"].ToString();//备注*/

                                
                                for (int i = 0; i < js.Count; i++)
                                {
                                    JObject contents = (JObject)js[i];
                                    switch (contents["title"][0]["text"].ToString())
                                    {

                                        case "费用类型":
                                            fylx = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                            fylx = fylx.Equals("其他") ? "其它" : fylx;
                                            string fyxmsql = "select a.FNUMBER from T_BD_EXPENSE a inner join T_BD_EXPENSE_L b on a.FEXPID = b.FEXPID where b.FNAME = '" + fylx + "'";
                                            DynamicObjectCollection fyxms = DBUtils.ExecuteDynamicObject(this.Context, fyxmsql);
                                            if (fyxms.Count > 0) fylxnb = fyxms[0]["FNUMBER"].ToString();
                                            else {
                                                //this.View.ShowErrMessage("请在erp维护费用类型！");
                                                tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "生成失败，请在erp维护费用类型！\r\n");
                                                flag = true;
                                            }
                                            break;

                                        case "门店选择":
                                            zuzhi = contents["value"]["selector"]["options"][0]["value"][0]["text"].ToString();
                                            string zzsql = "select FNUMBER from T_ORG_ORGANIZATIONS where fbmname = '" + zuzhi + "'";
                                            DynamicObjectCollection kdz = DBUtils.ExecuteDynamicObject(this.Context, zzsql);
                                            if (kdz.Count > 0) kdzznb = kdz[0]["FNUMBER"].ToString();
                                            else {
                                                //this.View.ShowErrMessage("未查询到该审批单据申请部门，请配置该组织的企业微信部门ID");
                                                tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "生成失败，未查询到该审批单据申请部门，请配置该组织的企业微信部门ID！\r\n");
                                                flag = true;
                                            }
                                            break;

                                        case "申请事由":
                                            beizhu = contents["value"]["text"].ToString();
                                            break;

                                        case "费用金额":
                                            FAPPLYAMOUNTFOR = contents["value"]["new_money"].ToString();
                                            break;

                                        //期望付款日期
                                        case "发生日期":
                                            FENDDATE = startTime.AddSeconds(double.Parse(contents["value"]["date"]["s_timestamp"].ToString())).ToString();
                                            break;

                                        case "备注":
                                            beizhu = contents["value"]["text"].ToString();
                                            break;
                                    }
                                }
                                //发起人id
                                string userid = JObject.Parse(jj)["info"]["applyer"]["userid"].ToString();
                                string urluser = url + "user/get";
                                string user = qywx.GetUser(urluser + "?access_token=" + qywx.access_token + "&userid=" + userid);
                                string fnumber = string.Empty;
                                JArray message = (JArray)JObject.Parse(user)["extattr"]["attrs"];
                                for (int i = 0; i < message.Count; i++)
                                {
                                    JObject ordata1 = (JObject)message[i];
                                    if (ordata1["name"].ToString().Equals("工号"))
                                    {
                                        fnumber = ordata1["value"].ToString();
                                    }
                                }
                                if (!String.IsNullOrEmpty(fnumber))
                                {
                                    DataSet ds = DBUtils.ExecuteDataSet(this.Context, "exec proc_getfromid_JMY '" + fnumber + "','" + fylx + "'");//查询  往来类型
                                    if (ds.Tables[0].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[0].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[0].Rows[0]["FNUMBER"].ToString();
                                    }
                                    if (ds.Tables[1].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[1].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[1].Rows[0]["FNUMBER"].ToString();
                                    }
                                    if (ds.Tables[2].Rows.Count > 0)
                                    {
                                        wllx = ds.Tables[2].Rows[0]["fromid"].ToString();
                                        FCONTACTUNIT = ds.Tables[2].Rows[0]["FNUMBER"].ToString();
                                    }
                                    DataSet ds1 = DBUtils.ExecuteDataSet(this.Context, "exec proc_getbank_jmy '" + fnumber + "'");
                                    if (ds1.Tables[0].Rows.Count > 0)
                                    {
                                        fkrzh = ds1.Tables[0].Rows[0]["code"].ToString();
                                        khh = ds1.Tables[0].Rows[0]["bankname"].ToString();
                                        fkrname = ds1.Tables[0].Rows[0]["name"].ToString();
                                    }
                                }
                                else
                                {
                                    //this.View.ShowErrMessage("未查询到申请人员的erp编码");
                                    tishi.Append("编号：" + item["F_QQJU_Text"].ToString() + "未查询到申请人员的erp编码,请在企业微信维护!\r\n");
                                    flag = true;
                                }
                                Fpay = "SFKYT11_SYS";


                            }

                            #endregion
                            if (!flag) { 
                                //付款申请单保存json
                                string savejson = SetJson(fbillno, time.ToString(), wllx, FCONTACTUNIT, kdzznb, fylxnb, FENDDATE.ToString(), FAPPLYAMOUNTFOR, fkrzh, fkrname, khh, beizhu, Fpay);
                                //this.View.ShowMessage(savejson);
                                string MessageReturned = tokd.Save(savejson, "CN_PAYAPPLY");
                                if (!MessageReturned.Equals("false"))
                                {
                                    if (JObject.Parse(MessageReturned)["Result"]["ResponseStatus"]["IsSuccess"].ToString().Equals("True"))
                                    {
                                        this.View.ShowMessage("编号：" + item["F_QQJU_Text"].ToString() + "保存成功! " + MessageReturned);
                                    }
                                    else
                                    {
                                        this.View.ShowErrMessage("编号：" + item["F_QQJU_Text"].ToString()+"保存失败! " + MessageReturned+"\r\n"+savejson);
                                    }
                                }
                                else
                                {
                                    this.View.ShowErrMessage("云星空登录验证失败，查看配置！");
                                }
                            }
                        }
                        if (!string.IsNullOrEmpty(tishi.ToString()))
                        {
                            this.View.ShowErrMessage(tishi.ToString());
                        }
                    }
                    else
                    {
                        this.View.ShowErrMessage("请填写审批单号!");
                    }


                }
                catch (Exception ex)
                {
                    this.View.ShowErrMessage(ex.Message);
                }
            }
        }

        /// <summary>
        /// 保存接口
        /// </summary>
        /// <param name="fbillno">单据编号</param>
        /// <param name="fdate">申请时间</param>
        /// <param name="wllx">往来类型</param>
        /// <param name="wldw">往来单位</param>
        /// <param name="zz">组织</param>
        /// <param name="FCOSTID">费用项目</param>
        /// <param name="qwfkrq">期望付款日期</param>
        /// <param name="fksqje">付款申请金额</param>
        /// <param name="yhzh">银行账号</param>
        /// <param name="yhm">用户名</param>
        /// <param name="khh">开户行</param>
        /// <param name="Fpay">收付款用途</param>
        /// <returns></returns>
        public string SetJson(string fbillno, string fdate, string wllx, string wldw, string zz, string FCOSTID, string qwfkrq, string fksqje, string yhzh, string yhm, string khh, string beizhu,string Fpay)
        {
            string json = "{" +
                "\"IsAutoSubmitAndAudit\":\"true\"," +
                "\"Model\": {" +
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
                   "\"FPAYPURPOSEID\": {\"FNumber\": \""+ Fpay + "\"}," +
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


    }
}
