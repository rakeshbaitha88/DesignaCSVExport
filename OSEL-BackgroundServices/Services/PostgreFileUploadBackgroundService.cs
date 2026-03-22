using Microsoft.Extensions.Options;
using OSEL.BackgroundServices.Helper;
using OSEL.BackgroundServices.Models;

namespace OSEL.BackgroundServices.Services
{
    public class PostgreFileUploadBackgroundService : BackgroundService
    {
        private readonly ILogger<PostgreFileUploadBackgroundService> _logger;
        private readonly IBaseBackgroundService _baseBackgroundService;
        private readonly PostGreFtpSetting _postGreFtpSetting;
        private readonly PostgreFtpClient _postgreFtpClient;
        private readonly IConfiguration _configuration;
        private bool _isAudit = false;

        public PostgreFileUploadBackgroundService(IOptions<PostGreFtpSetting> postGreFtpSetting, 
            ILogger<PostgreFileUploadBackgroundService> logger,
            IBaseBackgroundService baseBackgroundService,
            PostgreFtpClient postgreFtpClient,
            IConfiguration configuration)
        {
            _configuration = configuration;
            _postGreFtpSetting = postGreFtpSetting.Value;
            _logger = logger;
            _baseBackgroundService = baseBackgroundService;
            _postgreFtpClient = postgreFtpClient;
            _isAudit = Convert.ToBoolean(_configuration["IsAudit"]);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Postgre csv file upload service started!");
            if (_isAudit)
                _baseBackgroundService.AuditLog("PostgreFileUploadBackgroundService", "file upload started!");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay = _baseBackgroundService.GetDelayTime(_postGreFtpSetting.FileUploadInterval);
                    await Task.Delay(delay, stoppingToken);

                    string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _postGreFtpSetting.StoreName);                    
                    string destinationFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"Backup_{_postGreFtpSetting.StoreName}");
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
                                _baseBackgroundService.AuditLog("PostgreFileUploadBackgroundService", $"file: {file}");

                            await _baseBackgroundService.UploadFileToFTP(file, _postGreFtpSetting.FtpFolderName, _postgreFtpClient.Client, stoppingToken);

                            if (_isAudit)
                                _baseBackgroundService.AuditLog("PostgreFileUploadBackgroundService", $"successfully file uploaded. file: {file}");

                            string fileName = Path.GetFileName(file);
                            File.Copy(file, $"{destinationFolder}/{fileName}", true);
                            File.Delete(file);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"PostgreFileUploadBackgroundService: Error {ex.Message}");
                }
            }
        }
    }
}
