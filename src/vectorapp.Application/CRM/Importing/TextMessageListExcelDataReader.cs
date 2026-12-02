using vectorapp.crm;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Text;
using Abp.Localization;
using Abp.Localization.Sources;
using System.Linq;
using System.Threading.Tasks;
using Abp.Collections.Extensions;
using vectorapp.DataExporting.Excel.MiniExcel;
using vectorapp.DataImporting.Excel;
using vectorapp.crm.Importing.Dto;

namespace vectorapp.crm;

public class TextMessageListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportTextMessageDto>(localizationManager), IExcelDataReader<ImportTextMessageDto>
{

    public async Task<List<ImportTextMessageDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportTextMessageDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var textMessage = new ImportTextMessageDto();

        try
        {
            textMessage.AuthorType = GetRequiredValueFromRowOrNull(row, nameof(textMessage.AuthorType));
            textMessage.Purpose = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.Purpose));
            textMessage.DispatchStatus = GetRequiredValueFromRowOrNull(row, nameof(textMessage.DispatchStatus));
            textMessage.ScheduleForDtm = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(textMessage.ScheduleForDtm)));
            textMessage.OccurredAtDtm = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(textMessage.OccurredAtDtm)));
            textMessage.DeliveredAtDtm = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(textMessage.DeliveredAtDtm)));
            textMessage.AttachmentsJson = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.AttachmentsJson));
            textMessage.DispatchError = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.DispatchError));
            textMessage.Sid = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.Sid));
            textMessage.AccountSid = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.AccountSid));
            textMessage.MessagingServiceSid = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.MessagingServiceSid));
            textMessage.FromNumber = GetRequiredValueFromRowOrNull(row, nameof(textMessage.FromNumber));
            textMessage.ToNumber = GetRequiredValueFromRowOrNull(row, nameof(textMessage.ToNumber));
            textMessage.Body = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.Body));
            textMessage.Direction = GetRequiredValueFromRowOrNull(row, nameof(textMessage.Direction));
            textMessage.Status = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.Status));
            textMessage.NumSegments = Convert.ToInt32(GetOptionalValueFromRowOrNull<int>(row, nameof(textMessage.NumSegments)));
            textMessage.NumMedia = Convert.ToInt32(GetOptionalValueFromRowOrNull<int>(row, nameof(textMessage.NumMedia)));
            textMessage.SentDtm = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(textMessage.SentDtm)));
            textMessage.ErrorCode = Convert.ToInt32(GetOptionalValueFromRowOrNull<int>(row, nameof(textMessage.ErrorCode)));
            textMessage.ErrorMessage = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.ErrorMessage));
            textMessage.Price = Convert.ToDecimal(GetOptionalValueFromRowOrNull<decimal>(row, nameof(textMessage.Price)));
            textMessage.PriceUnit = GetOptionalValueFromRowOrNull<string>(row, nameof(textMessage.PriceUnit));

            textMessage.CommunicationThreadId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(textMessage.CommunicationThreadId)));
            textMessage.SenderUserId = ConvertToRequiredPrimaryKey<long>(GetRequiredValueFromRowOrNull(row, nameof(textMessage.SenderUserId)));
            textMessage.MessageTemplateId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(textMessage.MessageTemplateId)));

        }
        catch (Exception exception)
        {
            textMessage.Exception = exception.Message;
        }

        return textMessage;
    }

}