namespace InvoiceApi.Settings
{
    public class RedisSettings
    {
        public string ConnectionString { get; set; }
        public int CacheExpirationMinutes { get; set; } = 5;
    }
}