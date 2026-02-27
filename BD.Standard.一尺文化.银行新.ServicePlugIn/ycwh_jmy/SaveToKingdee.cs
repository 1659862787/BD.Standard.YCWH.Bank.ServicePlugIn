using Kingdee.BOS.WebApi.Client;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;

namespace ycwh_jmy
{
    public class SaveToKingdee
    {
        public static String url = ConfigurationManager.AppSettings["kingdeeurl"];
        public static String db = ConfigurationManager.AppSettings["kingdeedb"];
        public static String uid = ConfigurationManager.AppSettings["kingdeeuid"];
        public static String pwd = ConfigurationManager.AppSettings["kingdeepwd"];
        /// <summary>
        /// 保存接口
        /// </summary>
        /// <param name="json"></param>
        /// <param name="formid"></param>
        /// <param name="dh"></param>
        public static void Save(String json, String formid, String dh)
        {
            K3CloudApiClient client = new K3CloudApiClient(url);
            var loginResult = client.ValidateLogin(db, uid, pwd, 2052);
            var resultType = JObject.Parse(loginResult)["LoginResultType"].Value<int>();
            if (resultType == 1)
            {
                String MessageReturned = client.Save(formid, json);
                if (JObject.Parse(MessageReturned)["Result"]["ResponseStatus"]["IsSuccess"].ToString().Equals("True"))
                {
                    LogMethod.Log(dh,"保存成功！", MessageReturned);
                }
                else
                {
                    LogMethod.Log(dh,"保存失败！", MessageReturned);
                }
            }
            else
            {
                //输出结果日志文件
                LogMethod.Log("","登录失败", "云星空登录验证失败，查看配置！");
            }
        }
    }
}
