using FluentFTP;
using OSEL.BackgroundServices.Models;

namespace OSEL.BackgroundServices.Helper
{
    public class FtpClientHelper
    {
    }

    public class SqlFtpClient
    {
        public FtpClient Client { get; }

        public SqlFtpClient(IConfiguration config)
        {
            var sqlFtpSetting = config.GetSection("SqlFtpSetting").Get<SqlFtpSetting>()!;

            if (!string.IsNullOrEmpty(sqlFtpSetting.ServerUrl))
            {
                try
                {
                    Client = new FtpClient(EncryptionHelper.Decrypt(sqlFtpSetting.ServerUrl))
                    {
                        Port = sqlFtpSetting.Port,
                        Credentials = new System.Net.NetworkCredential(EncryptionHelper.Decrypt(sqlFtpSetting.Username), EncryptionHelper.Decrypt(sqlFtpSetting.Password)),
                        EncryptionMode = FtpEncryptionMode.Explicit,
                        DataConnectionType = FtpDataConnectionType.AutoPassive
                    };
                    Client.ValidateCertificate += (control, e) =>
                    {
                        e.Accept = true;
                    };
                    Client.Connect();
                }
                catch { }
            }
        }
    }

    public class PostgreFtpClient
    {
        public FtpClient Client { get; }

        public PostgreFtpClient(IConfiguration config)
        {
            var postGreFtpSetting = config.GetSection("PostGreFtpSetting").Get<PostGreFtpSetting>()!;
            if(!string.IsNullOrEmpty(postGreFtpSetting.ServerUrl))
            {
                try
                {
                    Client = new FtpClient(EncryptionHelper.Decrypt(postGreFtpSetting.ServerUrl))
                    {
                        Port = postGreFtpSetting.Port,
                        Credentials = new System.Net.NetworkCredential(EncryptionHelper.Decrypt(postGreFtpSetting.Username), EncryptionHelper.Decrypt(postGreFtpSetting.Password)),
                        EncryptionMode = FtpEncryptionMode.Explicit,
                        DataConnectionType = FtpDataConnectionType.AutoPassive
                    };

                    Client.ValidateCertificate += (control, e) =>
                    {
                        e.Accept = true;
                    };
                    Client.Connect();
                }
                catch { }
            }
        }
    }
}
