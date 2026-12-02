using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Configuration;

public interface IConnectionsAppService : IApplicationService
{
    Task<PagedResultDto<GetConnectionForViewDto>> GetAll(GetAllConnectionsInput input);

    Task<GetConnectionForViewDto> GetConnectionForView(EntityDto<Guid> input);

    Task<GetConnectionForEditOutput> GetConnectionForEdit(EntityDto<Guid> input);

    Task<List<string>> GetConnectionExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditConnectionDto input);

    Task Delete(EntityDto<Guid> input);

    Task<FileDto> GetConnectionsToExcel(GetAllConnectionsForExcelInput input);

    /// <summary>
    /// Tests if a database connection is valid and accessible.
    /// Verifies that the connection configuration can successfully open a connection.
    /// </summary>
    /// <param name="input">Entity DTO containing the connection ID to test</param>
    /// <returns>True if connection is valid and accessible, false otherwise</returns>
    Task<TestConnectionResultDto> TestConnectionAsync(EntityDto<Guid> input);

    /// <summary>
    /// Tests if a Twilio SMS connection is valid and can send messages.
    /// Sends a test SMS to the specified phone number to verify configuration.
    /// </summary>
    /// <param name="input">DTO containing connection ID and test phone number</param>
    /// <returns>TestTwilioSmsResultDto with success status, message SID, and optional error message</returns>
    Task<TestTwilioSmsResultDto> TestTwilioSmsConnectionAsync(TestTwilioSmsInput input);

}