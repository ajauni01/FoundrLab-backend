namespace StartupBuilder.API.DTOs
{
    public class HealthStatusDto
    {
        public string Status { get; set; } = string.Empty;
        public string Backend { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string Version { get; set; } = string.Empty;
        public string Environment { get; set; } = string.Empty;
        public DatabaseHealthDto? Database { get; set; }
        public SystemHealthDto? System { get; set; }
    }

    public class DatabaseHealthDto
    {
        public string Status { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public double? ResponseTime { get; set; }
        public string? Error { get; set; }
    }

    public class SystemHealthDto
    {
        public long MemoryUsage { get; set; }
        public double CpuTime { get; set; }
        public TimeSpan Uptime { get; set; }
    }
}