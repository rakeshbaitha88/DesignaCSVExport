namespace OSEL.BackgroundServices.Models
{
    public class ConfigModel
    {
        public string Connection { get; set; } = string.Empty;
        public string ServerUrl { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int Port { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public string FtpFolderName { get; set; } = string.Empty;
        public string ExecutionInterval { get; set; } = string.Empty;
        public string FileUploadInterval { get; set; } = string.Empty;
    }

    public class SqlFtpSetting: ConfigModel
    { }
    public class PostGreFtpSetting : ConfigModel
    { }
}
