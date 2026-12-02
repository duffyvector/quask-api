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
using vectorapp.crm;

using vectorapp.Storage.FileValidator;

namespace vectorapp.Web.Controllers;

[Authorize]
public class CommunicationThreadsController(

                ITempFileCacheManager tempFileCacheManager,

                IBinaryObjectManager binaryObjectManager,
                IBackgroundJobManager backgroundJobManager,

                    IFileValidatorManager fileValidatorManager
                )
             : ExcelImportControllerBase
                (binaryObjectManager, backgroundJobManager, fileValidatorManager)

{

    private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;

    public override string ImportExcelPermission => AppPermissions.Pages_CommunicationThreads_Create;

    public override async Task EnqueueExcelImportJobAsync(ImportFromExcelJobArgs args)
    {
        await BackgroundJobManager.EnqueueAsync<ImportCommunicationThreadsToExcelJob, ImportFromExcelJobArgs>(args);
    }

}