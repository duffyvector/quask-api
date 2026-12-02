using vectorapp.crm;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;

using System.Collections.Generic;
using Abp.Collections.Extensions;
using System.Threading.Tasks;
using vectorapp.crm.Importing.Dto;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.Dto;
using vectorapp.Storage;

namespace vectorapp.crm;

public class InvalidTextMessageExporter(ITempFileCacheManager tempFileCacheManager)
    : MiniExcelExcelExporterBase(tempFileCacheManager), IExcelInvalidEntityExporter<ImportTextMessageDto>
{
    public async Task<FileDto> ExportToFile(List<ImportTextMessageDto> textMessageList)
    {
        var items = new List<Dictionary<string, object>>();

        foreach (var textMessage in textMessageList)
        {
            items.Add(new Dictionary<string, object>()
            {
                {"Refuse Reason", textMessage.Exception},
                    {"AuthorType", textMessage.AuthorType},
                    {"Purpose", textMessage.Purpose},
                    {"ClientRequestId", textMessage.ClientRequestId},
                    {"DispatchStatus", textMessage.DispatchStatus},
                    {"ScheduleForDtm", textMessage.ScheduleForDtm},
                    {"OccurredAtDtm", textMessage.OccurredAtDtm},
                    {"DeliveredAtDtm", textMessage.DeliveredAtDtm},
                    {"AttachmentsJson", textMessage.AttachmentsJson},
                    {"DispatchError", textMessage.DispatchError},
                    {"Sid", textMessage.Sid},
                    {"AccountSid", textMessage.AccountSid},
                    {"MessagingServiceSid", textMessage.MessagingServiceSid},
                    {"FromNumber", textMessage.FromNumber},
                    {"ToNumber", textMessage.ToNumber},
                    {"Body", textMessage.Body},
                    {"Direction", textMessage.Direction},
                    {"Status", textMessage.Status},
                    {"NumSegments", textMessage.NumSegments},
                    {"NumMedia", textMessage.NumMedia},
                    {"SentDtm", textMessage.SentDtm},
                    {"ErrorCode", textMessage.ErrorCode},
                    {"ErrorMessage", textMessage.ErrorMessage},
                    {"Price", textMessage.Price},
                    {"PriceUnit", textMessage.PriceUnit},
                    {"CommunicationThreadId", textMessage.CommunicationThreadId},
                    {"CommunicationThreadContactPhoneNumber", textMessage.CommunicationThreadContactPhoneNumber},
                    {"SenderUserId", textMessage.SenderUserId},
                    {"UserName", textMessage.UserName},
                    {"MessageTemplateId", textMessage.MessageTemplateId},
                    {"MessageTemplateName", textMessage.MessageTemplateName}
            });
        }

        return await CreateExcelPackageAsync("InvalidTextMessageImportList.xlsx", items);
    }
}