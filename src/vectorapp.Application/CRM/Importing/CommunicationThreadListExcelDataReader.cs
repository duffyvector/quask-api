using vectorapp.Configuration;
using vectorapp.crm;
using vectorapp.crm;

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

public class CommunicationThreadListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportCommunicationThreadDto>(localizationManager), IExcelDataReader<ImportCommunicationThreadDto>
{

    public async Task<List<ImportCommunicationThreadDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportCommunicationThreadDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var communicationThread = new ImportCommunicationThreadDto();

        try
        {
            communicationThread.ContactPhoneNumber = GetRequiredValueFromRowOrNull(row, nameof(communicationThread.ContactPhoneNumber));
            communicationThread.LastMessageDtm = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(communicationThread.LastMessageDtm)));

            communicationThread.MessageTemplateId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(communicationThread.MessageTemplateId)));
            communicationThread.ContactId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(communicationThread.ContactId)));
            communicationThread.ContactInformationId = ConvertToRequiredPrimaryKey<Guid>(GetRequiredValueFromRowOrNull(row, nameof(communicationThread.ContactInformationId)));

        }
        catch (Exception exception)
        {
            communicationThread.Exception = exception.Message;
        }

        return communicationThread;
    }

}