using vectorapp.Authorization.Users;

using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.crm.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.crm;

public class InvalidContactExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportContactDto>
{
    public async Task<FileDto> ExportToFile(List<ImportContactDto> contactList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var contact in contactList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", contact.Exception},
                    {"FirstName", contact.FirstName},
                    {"LastName", contact.LastName},
                    {"Address1", contact.Address1},
                    {"Address2", contact.Address2},
                    {"Country", contact.Country},
                    {"City", contact.City},
                    {"State", contact.State},
                    {"PostalCode", contact.PostalCode},
                    {"IsProvisional", contact.IsProvisional},
                    {"Source", contact.Source},
                    {"ProvisionDate", contact.ProvisionDate},
                    {"ProvisionUserId", contact.ProvisionUserId},
                    {"UserName", contact.UserName}
            });
        }

        return await CreateExcelPackageAsync("InvalidContactImportList.xlsx", items);
    }
}