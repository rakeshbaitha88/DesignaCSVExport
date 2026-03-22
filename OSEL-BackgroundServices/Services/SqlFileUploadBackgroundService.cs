using Microsoft.Extensions.Options;
using OSEL.BackgroundServices.Helper;
using OSEL.BackgroundServices.Models;

namespace OSEL.BackgroundServices.Services
{
    public class SqlFileUploadBackgroundService : BackgroundService
    {
        private readonly ILogger<SqlFileUploadBackgroundService> _logger;
        private readonly IBaseBackgroundService _baseBackgroundService;
        private readonly SqlFtpSetting _sqlFtpSetting;
        private readonly SqlFtpClient _sqlFtpClient;
        private readonly IConfiguration _configuration;
        private bool _isAudit = false;

        public SqlFileUploadBackgroundService(IOptions<SqlFtpSetting> sqlFtpSetting, 
            ILogger<SqlFileUploadBackgroundService> logger,
            IBaseBackgroundService baseBackgroundService,
            SqlFtpClient sqlFtpClient,
            IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
            _baseBackgroundService = baseBackgroundService;
            _sqlFtpSetting = sqlFtpSetting.Value;
            _sqlFtpClient = sqlFtpClient;
            _isAudit = Convert.ToBoolean(_configuration["IsAudit"]);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Sql csv file upload service started!");
            if (_isAudit)
                _baseBackgroundService.AuditLog("SqlFileUploadBackgroundService", "file upload started!");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay = _baseBackgroundService.GetDelayTime(_sqlFtpSetting.FileUploadInterval);
                    await Task.Delay(delay, stoppingToken);

                    string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _sqlFtpSetting.StoreName);
                    string destinationFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"Backup_{_sqlFtpSetting.StoreName}");
                    if (!Directory.Exists(destinationFolder))
                    {
                        Directory.CreateDirectory(destinationFolder);
                    }
                    if (Directory.Exists(folderPath))
                    {
                        var files = Directory.GetFiles(folderPath);

                        foreach (var file in files)
                        {
                            if (_isAudit)
                                _baseBackgroundService.AuditLog("SqlFileUploadBackgroundService", $"file: {file}");

                            await _baseBackgroundService.UploadFileToFTP(file, _sqlFtpSetting.FtpFolderName, _sqlFtpClient.Client, stoppingToken);

                            if (_isAudit)
                                _baseBackgroundService.AuditLog("SqlFileUploadBackgroundService", $"successfully file uploaded. file: {file}");

                            string fileName = Path.GetFileName(file);
                            File.Copy(file, $"{destinationFolder}/{fileName}", true);
                            File.Delete(file);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"SqlFileUploadBackgroundService: Error {ex.Message}");
                }
            }
        }
    }
}
