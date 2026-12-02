using vectorapp.Configuration;
using vectorapp.crm;
using vectorapp.crm;

using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.crm.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.crm;

public class InvalidCommunicationThreadExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportCommunicationThreadDto>
{
    public async Task<FileDto> ExportToFile(List<ImportCommunicationThreadDto> communicationThreadList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var communicationThread in communicationThreadList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", communicationThread.Exception},
                    {"ContactPhoneNumber", communicationThread.ContactPhoneNumber},
                    {"LastMessageDtm", communicationThread.LastMessageDtm},
                    {"MessageTemplateId", communicationThread.MessageTemplateId},
                    {"MessageTemplateName", communicationThread.MessageTemplateName},
                    {"ContactId", communicationThread.ContactId},
                    {"ContactFirstName", communicationThread.ContactFirstName},
                    {"ContactInformationId", communicationThread.ContactInformationId},
                    {"ContactInformationDisplayProperty", communicationThread.ContactInformationDisplayProperty}
            });
        }

        return await CreateExcelPackageAsync("InvalidCommunicationThreadImportList.xlsx", items);
    }
}