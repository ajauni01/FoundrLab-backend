using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Data;
using StartupBuilder.API.DTOs;

namespace StartupBuilder.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HealthController> _logger;

        public HealthController(ApplicationDbContext context, ILogger<HealthController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                var healthStatus = new HealthStatusDto
                {
                    Status = "healthy",
                    Backend = "dotnet",
                    Timestamp = DateTime.UtcNow,
                    Version = "1.0.0",
                    Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
                };

                // Test database connectivity
                try
                {
                    await _context.Database.CanConnectAsync();
                    healthStatus.Database = new DatabaseHealthDto
                    {
                        Status = "connected",
                        Provider = "PostgreSQL",
                        ResponseTime = await MeasureDatabaseResponseTime()
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Database connectivity check failed");
                    healthStatus.Database = new DatabaseHealthDto
                    {
                        Status = "disconnected",
                        Provider = "PostgreSQL",
                        Error = ex.Message
                    };
                    healthStatus.Status = "degraded";
                }

                // System metrics
                var process = System.Diagnostics.Process.GetCurrentProcess();
                healthStatus.System = new SystemHealthDto
                {
                    MemoryUsage = process.WorkingSet64,
                    CpuTime = process.TotalProcessorTime.TotalMilliseconds,
                    Uptime = DateTime.UtcNow - process.StartTime.ToUniversalTime()
                };

                return Ok(healthStatus);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Health check failed");
                return StatusCode(500, new
                {
                    status = "unhealthy",
                    backend = "dotnet",
                    timestamp = DateTime.UtcNow,
                    error = ex.Message
                });
            }
        }

        private async Task<double> MeasureDatabaseResponseTime()
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            await _context.Database.ExecuteSqlRawAsync("SELECT 1");
            stopwatch.Stop();
            return stopwatch.Elapsed.TotalMilliseconds;
        }
    }
}