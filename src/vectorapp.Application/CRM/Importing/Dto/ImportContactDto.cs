using vectorapp.Authorization.Users;

using System;
using Abp.AutoMapper;
using vectorapp.DataImporting.Excel;
using vectorapp.crm.Dtos;

namespace vectorapp.crm.Importing.Dto;

[AutoMapTo(typeof(Contact))]
public class ImportContactDto : ImportFromExcelDto
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Address1 { get; set; }
    public string Address2 { get; set; }
    public string Country { get; set; }
    public string City { get; set; }
    public string State { get; set; }
    public string PostalCode { get; set; }
    public bool IsProvisional { get; set; }
    public string Source { get; set; }
    public DateTime ProvisionDate { get; set; }
    public string UserName { get; set; }

    public long? ProvisionUserId { get; set; }
}