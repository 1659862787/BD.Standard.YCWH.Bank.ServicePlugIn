using Kingdee.BOS.WebApi.Client;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;

namespace Kingdee_GetApprovalDetails_news1
{
    public class SaveToKingdee
    {
        public SaveToKingdee(string url, string db, string uid, string pwd)
        {
            this.url = url;
            this.db = db;
            this.uid = uid;
            this.pwd = pwd;
        }

        public string url { get; set; }
        public string db { get; set; }
        public string uid { get; set; }
        public string pwd { get; set; }
      
        /// <summary>
        /// 保存接口
        /// </summary>
        /// <param name="json"></param>
        /// <param name="formid"></param>
        public string Save(String json, String formid)
        {
            K3CloudApiClient client = new K3CloudApiClient(url);
            var loginResult = client.ValidateLogin(db, uid, pwd, 2052);
            var resultType = JObject.Parse(loginResult)["LoginResultType"].Value<int>();
            if (resultType == 1)
            {
                return  client.Save(formid, json);
            }
            else
            {
                return "false";
            }
        }
    }
}
