using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Mensch.Id.API.Workflow.Signing;

public class SignatureRequestDataCleanupService : BackgroundService
{
    public static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(15);
    private readonly IServiceScopeFactory serviceScopeFactory;
    private readonly ILogger<SignatureRequestDataCleanupService> logger;

    public SignatureRequestDataCleanupService(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<SignatureRequestDataCleanupService> logger)
    {
        this.serviceScopeFactory = serviceScopeFactory;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CleanupInterval);
        do
        {
            try
            {
                await RunCleanup(DateTime.UtcNow);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not clean up data of signature requests");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task RunCleanup(DateTime now)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var requestStore = scope.ServiceProvider.GetRequiredService<ISignatureRequestStore>();
        var filesStore = scope.ServiceProvider.GetRequiredService<IFilesStore>();
        await DeleteExpiredData(
            requestStore,
            filesStore,
            now);
        await DeleteOrphanedData(
            requestStore,
            filesStore,
            now);
    }

    private static async Task DeleteExpiredData(
        ISignatureRequestStore requestStore,
        IFilesStore filesStore,
        DateTime now)
    {
        var expiredRequests = await requestStore
            .SearchAsync(x => x.IsDataStored && x.ExpiresAt <= now)
            .ToListAsync();
        foreach (var request in expiredRequests)
        {
            var dataId = SignatureRequestFactory.GetDataId(request.Id);
            filesStore.Delete(dataId);
            await requestStore.MarkDataAsDeleted(request.Id);
        }
    }

    private static async Task DeleteOrphanedData(
        ISignatureRequestStore requestStore,
        IFilesStore filesStore,
        DateTime now)
    {
        var dataIdPrefix = SignatureRequestFactory.GetDataIdPrefix();
        var dataIds = filesStore.ListIds(dataIdPrefix);
        foreach (var dataId in dataIds)
        {
            var isOrphaned = await IsOrphaned(
                dataId,
                requestStore,
                filesStore,
                now);
            if (isOrphaned)
                filesStore.Delete(dataId);
        }
    }

    private static async Task<bool> IsOrphaned(
        string dataId,
        ISignatureRequestStore requestStore,
        IFilesStore filesStore,
        DateTime now)
    {
        var lastWriteTime = filesStore.GetLastWriteTimeUtc(dataId);
        if (now - lastWriteTime < SignatureRequestFactory.Lifetime)
            return false;
        var requestId = SignatureRequestFactory.ParseDataId(dataId);
        if (requestId == null)
            return true;
        var request = await requestStore.GetByIdAsync(requestId.Value);
        return request is not { IsDataStored: true };
    }
}
