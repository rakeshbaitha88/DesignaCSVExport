namespace OSEL.BackgroundServices.Models
{
    public class DataModel
    {
        public decimal amount { get; set; }
        public string receipt_no { get; set; } = string.Empty;
        public string pos_no { get; set; } = string.Empty;
        public DateTime? date { get; set; }
        public string order_no { get; set; } = string.Empty;
        public string ticket_type { get; set; } = string.Empty;
        public string payment_mode { get; set; } = string.Empty;
    }
}
