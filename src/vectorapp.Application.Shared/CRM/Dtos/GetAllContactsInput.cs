using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllContactsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string FirstNameFilter { get; set; }

    public string LastNameFilter { get; set; }

    public string Address1Filter { get; set; }

    public string Address2Filter { get; set; }

    public string CountryFilter { get; set; }

    public string CityFilter { get; set; }

    public string StateFilter { get; set; }

    public string PostalCodeFilter { get; set; }

    public int? IsProvisionalFilter { get; set; }

    public string SourceFilter { get; set; }

    public DateTime? MaxProvisionDateFilter { get; set; }
    public DateTime? MinProvisionDateFilter { get; set; }

    public string UserNameFilter { get; set; }

}