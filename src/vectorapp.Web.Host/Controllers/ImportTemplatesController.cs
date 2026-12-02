using System;
using System.IO;
using System.Linq;
using Abp.IO.Extensions;
using Abp.UI;
using Abp.Web.Models;
using Microsoft.AspNetCore.Authorization;
using vectorapp.Storage;

using Abp.BackgroundJobs;
using vectorapp.DataImporting.Excel;
using vectorapp.Web.Controllers;
using vectorapp.Authorization;
using System.Threading.Tasks;
using vectorapp.Configuration;

using vectorapp.Storage.FileValidator;

namespace vectorapp.Web.Controllers;

[Authorize]
public class ImportTemplatesController : ExcelImportControllerBase
{
    private readonly ITempFileCacheManager _tempFileCacheManager;

    protected readonly IBinaryObjectManager _binaryObjectManager;
    protected readonly IBackgroundJobManager _backgroundJobManager;

    public override string ImportExcelPermission => AppPermissions.Pages_ImportTemplates_Create;

    public ImportTemplatesController(ITempFileCacheManager tempFileCacheManager, IBinaryObjectManager binaryObjectManager, IBackgroundJobManager backgroundJobManager, IFileValidatorManager fileValidatorManager) : base(binaryObjectManager, backgroundJobManager, fileValidatorManager)
    {
        _tempFileCacheManager = tempFileCacheManager;

    }

    public override async Task EnqueueExcelImportJobAsync(ImportFromExcelJobArgs args)
    {
        await BackgroundJobManager.EnqueueAsync<ImportImportTemplatesToExcelJob, ImportFromExcelJobArgs>(args);
    }

}