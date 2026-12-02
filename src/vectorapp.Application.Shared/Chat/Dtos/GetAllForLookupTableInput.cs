using Abp.Application.Services.Dto;

namespace vectorapp.Chat.Dtos;

public class GetAllForLookupTableInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }
}