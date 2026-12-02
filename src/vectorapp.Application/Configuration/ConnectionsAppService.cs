using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.Runtime.Security;
using Abp.UI;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using vectorapp.Application.Configuration.Services;
using vectorapp.Authorization;
using vectorapp.Configuration.Connections;
using vectorapp.Configuration.Dtos;
using vectorapp.Configuration.Exporting;
using vectorapp.Configuration.Helpers;
using vectorapp.Dto;
using vectorapp.Exporting;
using vectorapp.Storage;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_Connections)]
public class ConnectionsAppService(

                IRepository<Connection, Guid> connectionRepository

                    , IConnectionsExcelExporter connectionsExcelExporter

                )
             : vectorappAppServiceBase, IConnectionsAppService
{

    private readonly IRepository<Connection, Guid> _connectionRepository = connectionRepository;

    private readonly IConnectionsExcelExporter _connectionsExcelExporter = connectionsExcelExporter;

    public virtual async Task<PagedResultDto<GetConnectionForViewDto>> GetAll(GetAllConnectionsInput input)
    {

        var filteredConnections = _connectionRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.ConnectionType.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionTypeFilter), e => e.ConnectionType.Contains(input.ConnectionTypeFilter));

        var pagedAndFilteredConnections = filteredConnections
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var connections = from o in pagedAndFilteredConnections
                          select new
                          {

                              o.Name,
                              o.Configuration,
                              o.ConnectionType,
                              o.IsActive,
                              Id = o.Id
                          };

        var totalCount = await filteredConnections.CountAsync();

        var dbList = await connections.ToListAsync();
        var results = new List<GetConnectionForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetConnectionForViewDto()
            {
                Connection = new ConnectionDto
                {

                    Name = o.Name,
                    Configuration = o.Configuration,
                    ConnectionType = o.ConnectionType,
                    IsActive = o.IsActive,
                    Id = o.Id,
                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetConnectionForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetConnectionForViewDto> GetConnectionForView(EntityDto<Guid> input)
    {
        var connection = await _connectionRepository.GetAsync(input.Id);

        var output = new GetConnectionForViewDto { Connection = ObjectMapper.Map<ConnectionDto>(connection) };

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_Connections_Edit)]
    public virtual async Task<GetConnectionForEditOutput> GetConnectionForEdit(EntityDto<Guid> input)
    {
        var connection = await _connectionRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetConnectionForEditOutput { Connection = ObjectMapper.Map<CreateOrEditConnectionDto>(connection) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditConnectionDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_Connections_Create)]
    protected virtual async Task Create(CreateOrEditConnectionDto input)
    {
        var connection = ObjectMapper.Map<Connection>(input);

        if (AbpSession.TenantId != null)
        {
            connection.TenantId = (int?)AbpSession.TenantId;
        }

        if(input.ConnectionType == "Twilio")
        {
            var config = ConnectionConfigurationFactory.CreateFromJson(input.Configuration, input.ConnectionType) as TwilioConnectionConfig;
            if (config != null)
            {
                // Do something with the config if needed
                connection.TwilioAccountSid = config.AccountSid;    
                connection.TwilioAuthToken = config.AuthToken;
                connection.TwilioFromNumber = config.FromPhoneNumber;
                connection.TwilioMessageService = config.MessagingServiceSid;
            }
        }

            await _connectionRepository.InsertAsync(connection);

    }

    [AbpAuthorize(AppPermissions.Pages_Connections_Edit)]
    protected virtual async Task Update(CreateOrEditConnectionDto input)
    {
        var connection = await _connectionRepository.FirstOrDefaultAsync((Guid)input.Id);
        if (input.ConnectionType == "Twilio")
        {

            ObjectMapper.Map(input, connection);
            var config = ConnectionConfigurationFactory.CreateFromJson(input.Configuration, input.ConnectionType) as TwilioConnectionConfig;
            if (config != null)
            {
                // Do something with the config if needed
                connection.TwilioAccountSid = config.AccountSid;
                connection.TwilioAuthToken = config.AuthToken;
                connection.TwilioFromNumber = config.FromPhoneNumber;
                connection.TwilioMessageService = config.MessagingServiceSid;
            }
        }


    }

    [AbpAuthorize(AppPermissions.Pages_Connections_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _connectionRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetConnectionsToExcel(GetAllConnectionsForExcelInput input)
    {

        var filteredConnections = (await _connectionRepository.GetAllReadonlyAsync())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.Configuration.Contains(input.Filter) || e.ConnectionType.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ConfigurationFilter), e => e.Configuration.Contains(input.ConfigurationFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionTypeFilter), e => e.ConnectionType.Contains(input.ConnectionTypeFilter));

        var query = (from o in filteredConnections
                     select new GetConnectionForViewDto()
                     {
                         Connection = new ConnectionDto
                         {
                             Name = o.Name,
                             Configuration = o.Configuration,
                             ConnectionType = o.ConnectionType,
                             Id = o.Id
                         }
                     });

        var connectionListDtos = await query.ToListAsync();

        return await _connectionsExcelExporter.ExportToFile(connectionListDtos, input.SelectedColumns);
    }

    public async Task<List<string>> GetConnectionExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ConnectionDto>());
    }

    /// <summary>
    /// Tests if a database connection is valid and accessible.
    /// Verifies that the connection configuration can successfully open a connection.
    /// </summary>
    /// <param name="input">Entity DTO containing the connection ID to test</param>
    /// <returns>TestConnectionResultDto with success status and optional error message</returns>
    [AbpAuthorize(AppPermissions.Pages_Connections)]
    public async Task<TestConnectionResultDto> TestConnectionAsync(EntityDto<Guid> input)
    {
        try
        {
            // Get the connection from database
            var connection = await _connectionRepository.GetAsync(input.Id);
            if (connection == null)
            {
                return new TestConnectionResultDto
                {
                    IsConnected = false,
                    ErrorMessage = "Connection not found."
                };
            }

            // Parse the connection configuration
            var connectionConfig = connection.GetParsedConfiguration();
            if (connectionConfig == null)
            {
                return new TestConnectionResultDto
                {
                    IsConnected = false,
                    ErrorMessage = "Unable to parse connection configuration. Please verify the configuration is valid."
                };
            }

            // Build the connection string from configuration
            string connectionString = BuildConnectionString(connectionConfig, connection.ConnectionType);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return new TestConnectionResultDto
                {
                    IsConnected = false,
                    ErrorMessage = "Unable to build connection string from configuration. Unsupported connection type or missing required properties."
                };
            }

            // Test the connection using DynamicConnectionExecutor
            var executor = new DynamicConnectionExecutor();
            var isConnected = await executor.TestConnectionAsync(connectionString);

            if (isConnected)
            {
                Logger.Info($"Connection test successful for: {connection.Name}");
                return new TestConnectionResultDto
                {
                    IsConnected = true,
                    ErrorMessage = null
                };
            }
            else
            {
                Logger.Warn($"Connection test failed for: {connection.Name}");
                return new TestConnectionResultDto
                {
                    IsConnected = false,
                    ErrorMessage = "Connection test failed. Unable to connect to the database. Please verify the connection string and database accessibility."
                };
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Error testing connection: {ex.Message}", ex);
            return new TestConnectionResultDto
            {
                IsConnected = false,
                ErrorMessage = $"Connection test error: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Tests if a Twilio SMS connection is valid and can send messages.
    /// Sends a test SMS to the specified phone number to verify configuration.
    /// </summary>
    /// <param name="input">DTO containing connection ID and test phone number</param>
    /// <returns>TestTwilioSmsResultDto with success status, message details, and optional error message</returns>
    [AbpAuthorize(AppPermissions.Pages_Connections)]
    public async Task<TestTwilioSmsResultDto> TestTwilioSmsConnectionAsync(TestTwilioSmsInput input)
    {
        try
        {
            // Step 1: Validate input
            if (input == null)
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = "Input cannot be null"
                };
            }

            if (input.ConnectionId == Guid.Empty)
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = "Connection ID is required"
                };
            }

            if (string.IsNullOrWhiteSpace(input.TestPhoneNumber))
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = "Test phone number is required (E.164 format: +1234567890)"
                };
            }

            // Step 2: Get the connection from database
            var connection = await _connectionRepository.GetAsync(input.ConnectionId);
            if (connection == null)
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = "Connection not found."
                };
            }

            // Step 3: Verify this is a Twilio connection
            if (connection.ConnectionType?.ToLower() != "twilio")
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = $"Connection type '{connection.ConnectionType}' is not a Twilio connection. Expected 'Twilio'."
                };
            }

            // Step 4: Parse the Twilio configuration
            var twilioConfig = connection.GetParsedConfiguration() as TwilioConnectionConfig;
            if (twilioConfig == null)
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = "Unable to parse Twilio configuration. Please verify the configuration is valid JSON."
                };
            }

            // Step 5: Validate Twilio configuration
            var validationErrors = twilioConfig.Validate();
            if (validationErrors.Count > 0)
            {
                return new TestTwilioSmsResultDto
                {
                    IsSuccessful = false,
                    ErrorMessage = $"Twilio configuration invalid: {string.Join("; ", validationErrors)}"
                };
            }

            // Step 6: Send test SMS
            Logger.Info($"[TestTwilioSms] Sending test SMS to {input.TestPhoneNumber}");
            Logger.Debug($"[TestTwilioSms] Connection: {connection.Name} (ID: {connection.Id})");
            Logger.Debug($"[TestTwilioSms] From: {twilioConfig.FromPhoneNumber}");

            // Initialize Twilio client
            TwilioClient.Init(twilioConfig.AccountSid, twilioConfig.AuthToken);

            // Build test message
            var testMessage = input.TestMessage ?? "Test message from vectorapp. If you received this, your Twilio connection is working correctly!";

            // Determine sender phone number
            var fromPhoneNumber = twilioConfig.FromPhoneNumber;
            if (string.IsNullOrWhiteSpace(fromPhoneNumber))
            {
                fromPhoneNumber = twilioConfig.MessagingServiceSid;
            }

            // Send the test SMS
            var messageSid = await MessageResource.CreateAsync(
                to: new Twilio.Types.PhoneNumber(input.TestPhoneNumber),
                from: new Twilio.Types.PhoneNumber(fromPhoneNumber),
                body: testMessage
            );

            Logger.Info($"[TestTwilioSms] ✓ Test SMS sent successfully");
            Logger.Info($"[TestTwilioSms] Message SID: {messageSid.Sid}");
            Logger.Info($"[TestTwilioSms] Status: {messageSid.Status}");

            return new TestTwilioSmsResultDto
            {
                IsSuccessful = true,
                MessageSid = messageSid.Sid,
                Status = messageSid.Status?.ToString(),
                ErrorMessage = null
            };
        }
        catch (Twilio.Exceptions.TwilioException ex)
        {
            Logger.Error($"[TestTwilioSms] Twilio API error: {ex.Message}", ex);
            return new TestTwilioSmsResultDto
            {
                IsSuccessful = false,
                ErrorMessage = $"Twilio API error: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"[TestTwilioSms] Error testing Twilio connection: {ex.Message}", ex);
            return new TestTwilioSmsResultDto
            {
                IsSuccessful = false,
                ErrorMessage = $"Error testing Twilio connection: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Builds a connection string from the IConnectionConfig object
    /// Handles different connection types (Sql, MySQL, PostgreSQL, etc.)
    /// </summary>
    /// <param name="config">The IConnectionConfig object</param>
    /// <param name="connectionType">The type of connection</param>
    /// <returns>A properly formatted connection string, or null if unable to build</returns>
    private string BuildConnectionString(vectorapp.Configuration.Connections.IConnectionConfig config, string connectionType)
    {
        if (config == null)
            return null;

        // Handle SQL Server connections
        if (connectionType?.ToLower() == "sql" && config is SqlConnectionConfig sqlConfig)
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = sqlConfig.Server,
                InitialCatalog = sqlConfig.Database,
                ConnectTimeout = sqlConfig.ConnectionTimeout,
                Encrypt = sqlConfig.Encrypt,
                TrustServerCertificate = sqlConfig.TrustServerCertificate
            };

            if (sqlConfig.UseIntegratedSecurity)
            {
                builder.IntegratedSecurity = true;
            }
            else
            {
                builder.UserID = sqlConfig.Username;
                builder.Password = sqlConfig.Password;
            }

            return builder.ConnectionString;
        }

        // For other connection types, log a warning and return null
        Logger.Warn($"Unsupported connection type for test: {connectionType}");
        return null;
    }

}