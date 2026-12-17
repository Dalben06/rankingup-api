using Microsoft.Extensions.Hosting;
using System.Diagnostics;

namespace RankingUp.Infrastructure.Messaging
{
    public sealed class QueueHostedTaskService : BackgroundService
    {
        private readonly QueueTaskEvent _queue;
        private readonly IRunEventTaskService _runEventTaskService;
        private const int MaxQueueMillisegundsSecundsToRead = 100;

        public QueueHostedTaskService(QueueTaskEvent queue, IRunEventTaskService runEventTaskService)
        {
            _queue = queue;
            _runEventTaskService = runEventTaskService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await ProcessTaskQueueAsync(stoppingToken);
        }

        private async Task ProcessTaskQueueAsync(CancellationToken stoppingToken)
        {
            Debug.WriteLine($"Start to read the queue to execute");
            while (!stoppingToken.IsCancellationRequested)
            {
                if (!_queue.TryDequeue(out var eventExecution))
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(MaxQueueMillisegundsSecundsToRead), stoppingToken);
                    continue;
                }

                try
                {
                    await _runEventTaskService.RunAsync(eventExecution);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex, "Error occurred executing task work item.");
                    _queue.Enqueue(eventExecution);
                    await Task.Delay(TimeSpan.FromMilliseconds(MaxQueueMillisegundsSecundsToRead), stoppingToken);
                }
            }
        }
    }
}
