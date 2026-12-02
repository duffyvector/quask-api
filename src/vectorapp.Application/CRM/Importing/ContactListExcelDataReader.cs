using vectorapp.Authorization.Users;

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

public class ContactListExcelDataReader(ILocalizationManager localizationManager)
    : MiniExcelExcelImporterBase<ImportContactDto>(localizationManager), IExcelDataReader<ImportContactDto>
{

    public async Task<List<ImportContactDto>> GetEntitiesFromExcel(byte[] fileBytes)
    {
        return await ProcessExcelFile(fileBytes, ProcessExcelRow);
    }

    private ImportContactDto ProcessExcelRow(dynamic row)
    {

        var exceptionMessage = new StringBuilder();
        var contact = new ImportContactDto();

        try
        {
            contact.FirstName = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.FirstName));
            contact.LastName = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.LastName));
            contact.Address1 = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.Address1));
            contact.Address2 = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.Address2));
            contact.Country = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.Country));
            contact.City = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.City));
            contact.State = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.State));
            contact.PostalCode = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.PostalCode));
            contact.IsProvisional = Convert.ToBoolean(GetOptionalValueFromRowOrNull<bool>(row, nameof(contact.IsProvisional)));
            contact.Source = GetOptionalValueFromRowOrNull<string>(row, nameof(contact.Source));
            contact.ProvisionDate = Convert.ToDateTime(GetOptionalValueFromRowOrNull<DateTime>(row, nameof(contact.ProvisionDate)));

            contact.ProvisionUserId = ConvertToRequiredPrimaryKey<long>(GetRequiredValueFromRowOrNull(row, nameof(contact.ProvisionUserId)));

        }
        catch (Exception exception)
        {
            contact.Exception = exception.Message;
        }

        return contact;
    }

}