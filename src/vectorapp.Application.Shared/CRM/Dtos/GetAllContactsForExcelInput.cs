using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;

namespace vectorapp.crm.Dtos;

public class GetAllContactsForExcelInput : IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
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
    public long? ProvisionUserIdFilter { get; set; }

}