// Thêm mới: Tiến trình nền tự động đồng bộ máy chấm công theo chu kỳ SyncIntervalMinutes cho các thiết bị bật AutoSyncEnabled.
using BLL.Interfaces.HRM;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Contellation.API.HRM.Services
{
    public sealed class AttendanceDeviceAutoSyncWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AttendanceDeviceAutoSyncWorker> _logger;

        public AttendanceDeviceAutoSyncWorker(IServiceScopeFactory scopeFactory, ILogger<AttendanceDeviceAutoSyncWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Chờ 15 giây sau khi API khởi động rồi mới quét lịch đồng bộ định kỳ mỗi 60 giây.
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using IServiceScope scope = _scopeFactory.CreateScope();
                    In_AttendanceDeviceService? service = scope.ServiceProvider.GetService<In_AttendanceDeviceService>();
                    if (service is not null)
                        await service.RunScheduledAutoSyncAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Lỗi trong tiến trình nền tự động đồng bộ máy chấm công.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
