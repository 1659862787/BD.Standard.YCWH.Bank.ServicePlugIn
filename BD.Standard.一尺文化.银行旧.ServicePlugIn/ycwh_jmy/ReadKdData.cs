using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace ycwh_jmy
{
    public class ReadKdData : IDisposable
    {
        //public static String str = ConfigurationManager.AppSettings["con"];

        public String str { get; set; }

        static SqlConnection con;

        public ReadKdData(string str)
        {
            con = new SqlConnection(str);
        }

        public void Open() { con.Open(); }
        public DataSet getDataSet(string sql)
        {
            SqlDataAdapter sda = new SqlDataAdapter(sql, con);
            sda.SelectCommand.CommandTimeout = 300;
            DataSet ds = new DataSet();
            sda.Fill(ds);
            return ds;
        }
        public void exeSql(string sql)
        {
            SqlTransaction sqlTransaction = con.BeginTransaction();
            try
            {
                new SqlCommand(sql, con)
                {
                    CommandType = CommandType.Text,
                    Transaction = sqlTransaction
                }.ExecuteNonQuery();
                sqlTransaction.Commit();
            }
            catch (Exception ex)
            {
                sqlTransaction.Rollback();
                throw new Exception("error:事务执行失败 " + ex.Message);
            }
        }
        public void Dispose()
        {
            con.Close();
            con.Dispose();
        }
    }
}
