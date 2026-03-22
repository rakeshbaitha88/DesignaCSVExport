using FluentFTP;
using OSEL.BackgroundServices.Models;

namespace OSEL.BackgroundServices.Services
{
    public interface IBaseBackgroundService
    {
        void ExportToCsv(IEnumerable<DataModel> data, string storeName, string fileName);
        Task UploadFileToFTP(string filePath, string folderName, FtpClient ftpClient, CancellationToken stoppingToken);
        (DateTime, DateTime) GetExecutionDateRange(DateTime executionDate);
        TimeSpan GetDelayTime(string interval);
       void AuditLog(string source, object message);
    }
    public class BaseBackgroundService : IBaseBackgroundService
    {
        private readonly ILogger<BaseBackgroundService> _logger;
        public BaseBackgroundService(
            ILogger<BaseBackgroundService> logger)
        {
            _logger = logger;
        }
        public void ExportToCsv(IEnumerable<DataModel> data, string storeName, string fileName)
        {
            // Define the directory where the CSV will be saved
            string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, storeName);

            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string filePath = FileNameCheck(folderPath, fileName);

            // Define the custom header string
            string customHeader = "H," +
                                  "STORE_NAME," +
                                  "POS_TILL," +
                                  "RECEIPT_NO," +
                                  "RECEIPT_DATETIME," +
                                  "INV_AMT," +
                                  "TAX_AMT,NET_SALES," +
                                  "DISCOUNT," +
                                  "TRANS_STATUS," +
                                  "OPERATION_CURRENCY," +
                                  "CUST_GENDER," +
                                  "CUST_NATION," +
                                  "CUST_EMAIL," +
                                  "CUST_CONT," +
                                  "CUST_PP_NO," +
                                  "CUST_BP_NO," +
                                  "CUST_FL_NO," +
                                  "CUST_FL_CLASS," +
                                  "CUST_PNR_NO," +
                                  "CUST_ORIGIN," +
                                  "CUST_DESTINATION," +
                                  "ORDER_NO," +
                                  "TENDER," +
                                  "CUST_NAME," +
                                  "ITEM_CODE," +
                                  "ITEM_NAME," +
                                  "ITEM_QTY," +
                                  "ITEM_PRICE," +
                                  "ITEM_TAX_1," +
                                  "ITEM_TAX_TYPE_1," +
                                  "ITEM_TAX_2," +
                                  "ITEM_TAX_TYPE_2," +
                                  "ITEM_TAX_3," +
                                  "ITEM_TAX_TYPE_3," +
                                  "ITEM_NET_AMT," +
                                  "OP_CUR," +
                                  "ITEM_STATUS," +
                                  "ITEM_DISCOUNT";

            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine(customHeader);

                foreach (var item in data)
                {
                    var date = item.date == null ? null : Convert.ToDateTime(item.date).ToString("dd-MM-yyyy HH:MM:ss");
                    var tax = Math.Round(((item.amount * 18) / 118), 2);
                    string csvRow = $"H," +
                                    $"{storeName}," +
                                    $"{item.pos_no}," +
                                    $"{item.receipt_no}," +
                                    $"{date}," +
                                    $"{Math.Round(item.amount, 0)}," +
                                    $"{tax}," +
                                    $"{Math.Round((item.amount - tax), 2)}," +
                                    $"{0}," +
                                    $"SALES," +
                                    $"INR," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{string.Empty}," +
                                    $"{item.payment_mode}," +
                                    $"{string.Empty}," +
                                    $"{item.order_no}," +
                                    $"{item.ticket_type}," +
                                    $"{string.Empty}," +
                                    $"{Math.Round(item.amount, 0)}," +
                                    $"{tax}," +
                                    $"GST," +
                                    $"{0}," +
                                    $"{0}," +
                                    $"{0}," +
                                    $"{0}," +
                                    $"{Math.Round((item.amount - tax), 2)}," +
                                    $"INR," +
                                    $"SALES," +
                                    $"{0},";

                    writer.WriteLine(csvRow);
                }
            }
        }

        private string FileNameCheck(string folderPath, string fileName)
        {
            int counter = 1;
            string filePath = Path.Combine(folderPath, String.Format(fileName, $"{DateTime.Now.AddDays(-1):ddMMyyyy}"));
            while (File.Exists(filePath))
            {
                filePath = Path.Combine(folderPath, String.Format(fileName, $"{DateTime.Now.AddDays(-1):ddMMyyyy}_{counter}"));
                counter++;
            }
            return filePath;
        }

        public async Task UploadFileToFTP(string filePath, string folderName, FtpClient ftpClient, CancellationToken stoppingToken)
        {
            try
            {
                var fileName = Path.GetFileName(filePath);
                using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    await Task.Run(() => ftpClient.UploadStream(fileStream, $"{folderName}/{fileName}", FtpRemoteExists.Overwrite), stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while uploading the file {filePath} to the server.", filePath);
            }
        }

        public (DateTime, DateTime) GetExecutionDateRange(DateTime executionDate)
        {
            DateTime fromDate = executionDate;
            DateTime toDate = executionDate.AddDays(1).Date.AddTicks(-1);
            return (fromDate, toDate);
        }

        public TimeSpan GetDelayTime(string interval)
        {
            var intervalSplit = interval.Split(':');
            int hour = Convert.ToInt32(intervalSplit[0]);
            int min = Convert.ToInt32(intervalSplit[1]);
            var now = DateTime.Now;
            var nextRunTime = new DateTime(now.Year, now.Month, now.Day, hour, min, 0).AddDays(now.TimeOfDay > new TimeSpan(0, hour, min, 0) ? 1 : 0);

            // Wait until the next run time
            var delay = nextRunTime - now;
            return delay;
        }

        public void AuditLog(string source, object message)
        {
            _logger.LogInformation($"{source} : {message}");
        }
    }
}
