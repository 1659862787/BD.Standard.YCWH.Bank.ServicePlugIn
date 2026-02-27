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

namespace Kingdee_FenPeiStock_news
{
    [Description("物料分配后的组织下的仓库设成该物料的默认仓库")]
    public class FenPeiStock : AbstractOperationServicePlugIn
    {
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            string sql = "";

            try
            {
                foreach (DynamicObject entity in e.DataEntitys)
                {
                    String fnumber = entity["FNUMBER"].ToString();
                    sql =
                        "update t_BD_MaterialStock set FStockId = ck.FStockId from T_BD_MATERIAL wl join t_BD_MaterialStock kc on wl.FMATERIALID = kc.FMATERIALID join t_BD_Stock ck on wl.FUseOrgId = ck.FUseOrgId where wl.FUseOrgId <> 1 and kc.FStockId = 0 and wl.FNUMBER = '"+fnumber+"'";
                    DBUtils.ExecuteDynamicObject(this.Context, sql);
                }
            }
            catch (Exception mes)
            {
                throw new KDException("修改仓库失败！"+sql, mes.Message);
            }
        }
    }
}
