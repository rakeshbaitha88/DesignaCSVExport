using Dapper;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Npgsql;
using OSEL.BackgroundServices.Helper;
using OSEL.BackgroundServices.Models;
using System.Globalization;

namespace OSEL.BackgroundServices.Services
{
    public class PostgreDataExportBackgroundService : BackgroundService
    {
        private readonly ILogger<PostgreDataExportBackgroundService> _logger;
        private readonly PostGreFtpSetting _postGreFtpSetting;
        private readonly IBaseBackgroundService _baseBackgroundService;
        private readonly IConfiguration _configuration;
        private bool _isAudit = false;
        public PostgreDataExportBackgroundService(ILogger<PostgreDataExportBackgroundService> logger,
            IOptions<PostGreFtpSetting> postGreFtpSetting,
            IBaseBackgroundService baseBackgroundService,
            IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
            _postGreFtpSetting = postGreFtpSetting.Value;
            _baseBackgroundService = baseBackgroundService;
            _isAudit = Convert.ToBoolean(_configuration["IsAudit"]);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Postgre csv export service started!");
            if (_isAudit)
                _baseBackgroundService.AuditLog("PostgreDataExportBackgroundService", "Postgre data export started!");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay = _baseBackgroundService.GetDelayTime(_postGreFtpSetting.ExecutionInterval);
                    await Task.Delay(delay, stoppingToken);

                    (DateTime fromDate, DateTime toDate) = _baseBackgroundService.GetExecutionDateRange(DateTime.Now.AddDays(-1).Date);
                    var data = await FetchDataFromPostGreDatabase(fromDate, toDate);
                    if (_isAudit)
                        _baseBackgroundService.AuditLog("PostgreDataExportBackgroundService", JsonConvert.SerializeObject(data));

                    if (data.Count() > 0)
                    {
                        _baseBackgroundService.ExportToCsv(data, _postGreFtpSetting.StoreName, _postGreFtpSetting.FileName);
                        if (_isAudit)
                            _baseBackgroundService.AuditLog("PostgreDataExportBackgroundService", $"file created for date {fromDate}");
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("PostgreDataExportBackgroundService: Background service was cancelled.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"PostgreDataExportBackgroundService: Error {ex.Message}");
                }
                finally
                {
                    await ExportToCsvProcessFromInputSetting();
                }
            }
        }

        private Task<IEnumerable<DataModel>> FetchDataFromPostGreDatabase(DateTime fromDate, DateTime toDate)
        {
            using (var connection = new NpgsqlConnection(EncryptionHelper.Decrypt(_postGreFtpSetting.Connection)))
            {
                connection.Open();
                var query = "select date_time_of_exit as date, " +
                    "parking_fee_gross as amount, " +
                    "transaction_id as receipt_no, " +
                    "ticket_id as order_no, " +
                    "mode_of_payment as payment_mode, " +
                    "exit_device_name as pos_no, " +
                    "'HOURLY TICKET' as ticket_type " +
                    "from fastag_audit_report " +
                    $"where date_time_of_exit between '{fromDate}' and '{toDate}' and " +
                    "parking_fee_gross > 0";

                return Task.FromResult(connection.Query<DataModel>(query));
            }
        }

        private async Task ExportToCsvProcessFromInputSetting()
        {
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ManualInpurFile/PostgreManual.txt");
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return;
            }

            string[] fileContent;
            using (var reader = new StreamReader(filePath))
            {
                fileContent = (await reader.ReadToEndAsync())
                                    .Split(Environment.NewLine)
                                    .Where(line => !string.IsNullOrWhiteSpace(line))
                                    .ToArray();
            }


            if (fileContent.Length > 0)
            {
                foreach (var line in fileContent)
                {
                    try
                    {
                        string dateString = line.Trim();

                        if (DateTime.TryParseExact(dateString, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime validDate))
                        {
                            (DateTime fromDate, DateTime toDate) = _baseBackgroundService.GetExecutionDateRange(validDate);
                            var data = await FetchDataFromPostGreDatabase(fromDate, toDate);

                            if (_isAudit)
                                _baseBackgroundService.AuditLog("PostGreDataManualInputExport", JsonConvert.SerializeObject(data));

                            if (data.Count() > 0)
                            {
                                _baseBackgroundService.ExportToCsv(data, _postGreFtpSetting.StoreName, _postGreFtpSetting.FileName);
                                if (_isAudit)
                                    _baseBackgroundService.AuditLog("PostGreDataManualInputExport", $"file created for date {validDate}");
                            }
                        }
                        else
                        {
                            _logger.LogError($"PostGreDataManualInputExport: Invalid date format: {dateString}");
                        }
                    }
                    catch
                    { continue; }
                }
                await File.WriteAllTextAsync(filePath, string.Empty);
            }
        }
    }
}
