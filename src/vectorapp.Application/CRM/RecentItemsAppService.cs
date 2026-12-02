using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Runtime.Session;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using vectorapp.crm.Dtos;

namespace vectorapp.crm;

[AbpAuthorize]
public class RecentItemsAppService(
    IRepository<RecentItem, Guid> recentItemRepository)
    : vectorappAppServiceBase, IRecentItemsAppService
{
    public const string ContactEntityType = "Contact";
    public const string OpportunityEntityType = "Opportunity";
    public const string AppointmentEntityType = "Appointment";

    private const int MaxRecentItemsPerEntity = 10;

    private readonly IRepository<RecentItem, Guid> _recentItemRepository = recentItemRepository;

    public async Task<List<RecentItemDto>> GetAllRecentItems()
    {
        var userId = AbpSession.GetUserId();
        var tenantId = AbpSession.TenantId;

        var items = await _recentItemRepository.GetAll()
            .Where(x => x.UserId == userId && x.TenantId == tenantId)
            .OrderByDescending(x => x.LastOpenedUtc)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => new RecentItemDto
            {
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Label = x.Label,
                RelatedEntityId = x.RelatedEntityId,
                LastOpenedUtc = x.LastOpenedUtc
            })
            .ToListAsync();

        return items;
    }

    [RemoteService(false)]
    public virtual async Task RecordContactRecentItem(Guid contactId, string label)
    {
        await RecordRecentItem(
            ContactEntityType,
            contactId,
            label,
            null);
    }

    [RemoteService(false)]
    public virtual async Task RecordOpportunityRecentItem(Guid opportunityId, string label, Guid? contactId)
    {
        await RecordRecentItem(
            OpportunityEntityType,
            opportunityId,
            label,
            contactId);
    }
    [RemoteService(false)]
    public virtual async Task RecordAppointmentRecentItem(Guid appointmentId, string label, Guid? contactId)
    {
        await RecordRecentItem(
            AppointmentEntityType,
            appointmentId,
            label,
            contactId);
    }

    private async Task RecordRecentItem(string entityType, Guid entityId, string label, Guid? relatedEntityId)
    {
        if (!AbpSession.UserId.HasValue)
        {
            return;
        }

        var userId = AbpSession.GetUserId();
        var tenantId = AbpSession.TenantId;
        var lastOpenedUtc = Clock.Now.ToUniversalTime();

        var existing = await _recentItemRepository.FirstOrDefaultAsync(x =>
            x.UserId == userId &&
            x.TenantId == tenantId &&
            x.EntityType == entityType &&
            x.EntityId == entityId);

        var normalizedLabel = NormalizeLabel(label);

        if (existing == null)
        {
            await _recentItemRepository.InsertAsync(new RecentItem
            {
                TenantId = tenantId,
                UserId = userId,
                EntityType = entityType,
                EntityId = entityId,
                Label = normalizedLabel,
                RelatedEntityId = relatedEntityId,
                LastOpenedUtc = lastOpenedUtc
            });
        }
        else
        {
            existing.Label = normalizedLabel;
            existing.RelatedEntityId = relatedEntityId;
            existing.LastOpenedUtc = lastOpenedUtc;
        }

        await TrimOverflowItems(tenantId, userId, entityType);
    }

    private async Task TrimOverflowItems(int? tenantId, long userId, string entityType)
    {
        var overflowItems = await _recentItemRepository.GetAll()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.EntityType == entityType)
            .OrderByDescending(x => x.LastOpenedUtc)
            .ThenByDescending(x => x.CreationTime)
            .Skip(MaxRecentItemsPerEntity)
            .ToListAsync();

        foreach (var overflowItem in overflowItems)
        {
            await _recentItemRepository.DeleteAsync(overflowItem);
        }
    }

    private static string NormalizeLabel(string label)
    {
        var value = string.IsNullOrWhiteSpace(label) ? string.Empty : label.Trim();

        if (value.Length <= RecentItemConsts.MaxLabelLength)
        {
            return value;
        }

        return value.Substring(0, RecentItemConsts.MaxLabelLength);
    }
}
