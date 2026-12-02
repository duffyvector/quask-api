using Abp.AspNetCore.Mvc.Authorization;
using Abp.AspNetCore.Mvc.Controllers;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using vectorapp.Authorization;
using vectorapp.Configuration;

namespace vectorapp.Web.Host.Controllers
{
    [AbpMvcAuthorize(AppPermissions.Pages_ImportTemplates)]
    public class ImportController : AbpController
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        readonly IConfigurationRoot _appConfiguration;
        private readonly IRepository<ImportTemplate, Guid> _importTemplateRepository;
        private readonly IRepository<ImportJob, Guid> _importJobRepository;

        public ImportController(
            IAppConfigurationAccessor appConfigurationAccessor,
            IWebHostEnvironment webHostEnvironment,
            IRepository<ImportTemplate, Guid> importTemplateRepository,
            IRepository<ImportJob, Guid> importJobRepository)
        {
            _webHostEnvironment = webHostEnvironment;
            _appConfiguration = appConfigurationAccessor.Configuration;
            _importTemplateRepository = importTemplateRepository;
            _importJobRepository = importJobRepository;
        }

        [HttpPost]
        public async Task<IActionResult> UploadFile()
        {
            var form = await Request.ReadFormAsync();

            var file = form.Files.FirstOrDefault(f => f.Name == "file");
            var importTemplateIdValue = form["importTemplateId"].FirstOrDefault();

            if (file == null)
            {
                return BadRequest(new { success = false, error = "No file provided." });
            }

            Guid importTemplateId = Guid.Empty;
            if (!string.IsNullOrWhiteSpace(importTemplateIdValue))
            {
                Guid.TryParse(importTemplateIdValue, out importTemplateId);
            }

            var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
            var containerName = _appConfiguration["AzureBlob:ImportContainer"] ?? "import-templates";

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "Azure storage connection string is not configured." });
            }

            try
            {
                var blobServiceClient = new BlobServiceClient(connectionString);
                var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                await containerClient.CreateIfNotExistsAsync();

                var safeFileName = Path.GetFileName(file.FileName);
                var blobName = importTemplateId == Guid.Empty
                    ? $"{Guid.NewGuid()}_{safeFileName}"
                    : $"{importTemplateId}/{Guid.NewGuid()}_{safeFileName}";

                var blobClient = containerClient.GetBlobClient(blobName);

                using (var stream = file.OpenReadStream())
                {
                    await blobClient.UploadAsync(stream, overwrite: true);
                }

                // update ImportTemplate record with file link if id provided
                if (importTemplateId != Guid.Empty)
                {
                    try
                    {
                        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(importTemplateId);
                        if (importTemplate != null)
                        {
                            importTemplate.FileLink = blobClient.Uri.ToString();
                            await _importTemplateRepository.UpdateAsync(importTemplate);
                        }
                    }
                    catch
                    {
                        // ignore update errors - still return success for upload
                    }
                }

                return Ok(new { success = true, blob = blobName });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UploadFileAsImportJob()
        {
            var form = await Request.ReadFormAsync();

            var file = form.Files.FirstOrDefault(f => f.Name == "file");
            var importTemplateIdValue = form["importTemplateId"].FirstOrDefault();

            if (file == null)
            {
                return BadRequest(new { success = false, error = "No file provided." });
            }

            if (string.IsNullOrWhiteSpace(importTemplateIdValue))
            {
                return BadRequest(new { success = false, error = "Import template ID is required." });
            }

            if (!Guid.TryParse(importTemplateIdValue, out Guid importTemplateId))
            {
                return BadRequest(new { success = false, error = "Invalid import template ID." });
            }

            // Retrieve the import template
            var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(importTemplateId);
            if (importTemplate == null)
            {
                return BadRequest(new { success = false, error = "Import template not found." });
            }

            var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
            var containerName = _appConfiguration["AzureBlob:ImportContainer"] ?? "import-jobs";

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = "Azure storage connection string is not configured." });
            }

            try
            {
                var blobServiceClient = new BlobServiceClient(connectionString);
                var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                await containerClient.CreateIfNotExistsAsync();

                var safeFileName = Path.GetFileName(file.FileName);
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                var importJobId = Guid.NewGuid();
                var blobName = $"{importTemplateId}/{importJobId}_{safeFileName}";

                var blobClient = containerClient.GetBlobClient(blobName);

                using (var stream = file.OpenReadStream())
                {
                    await blobClient.UploadAsync(stream, overwrite: true);
                }

                // Create ImportJob record
                var importJob = new ImportJob
                {
                    Id = importJobId,
                    ImportTemplateId = importTemplateId,
                    Filename = safeFileName,
                    FileType = fileExtension.TrimStart('.'),
                    TargetTableName = importTemplate.TargetTableName,
                    ImpportStrategy = importTemplate.ImportStrategy ?? "Insert",
                    Status = "Pending",
                    TotalRows = 0,
                    InsertedRows = 0,
                    UpdatedRows = 0,
                    FailedRows = 0,
                    StartedDate = DateTime.UtcNow,
                    CompletedDate = DateTime.MinValue,
                    VersionNumber = 1,
                    Period = form["period"].FirstOrDefault()
                };

                if (AbpSession.TenantId != null)
                {
                    importJob.TenantId = AbpSession.TenantId;
                }

                await _importJobRepository.InsertAsync(importJob);

                return Ok(new
                {
                    success = true,
                    importJobId = importJob.Id,
                    blob = blobName,
                    blobUrl = blobClient.Uri.ToString(),
                    filename = safeFileName
                });
            }
            catch (UserFriendlyException ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { success = false, error = ex.Message });
            }
        }
    }
}
