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
public class AssetsController(

                ITempFileCacheManager tempFileCacheManager,

                IBinaryObjectManager binaryObjectManager,
                IBackgroundJobManager backgroundJobManager,

                    IFileValidatorManager fileValidatorManager
                )
             : ExcelImportControllerBase
                (binaryObjectManager, backgroundJobManager, fileValidatorManager)

{

    private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;

    private const long MaxFileLength = 5242880; //5MB
    private const string MaxFileLengthUserFriendlyValue = "5MB"; //5MB
    private readonly string[] AllowedFileTypes = { "jpeg", "jpg", "png" };

    public override string ImportExcelPermission => AppPermissions.Pages_Assets_Create;

    private readonly IFileValidatorManager _fileValidatorManager = fileValidatorManager;

    public FileUploadCacheOutput UploadFile()
    {
        try
        {
            //Check input
            if (Request.Form.Files.Count == 0)
            {
                throw new UserFriendlyException(L("NoFileFoundError"));
            }

            var file = Request.Form.Files.First();
            if (file.Length > MaxFileLength)
            {
                throw new UserFriendlyException(L("Warn_File_SizeLimit", MaxFileLengthUserFriendlyValue));
            }

            var fileType = Path.GetExtension(file.FileName).Substring(1);
            if (AllowedFileTypes != null && AllowedFileTypes.Length > 0 && !AllowedFileTypes.Contains(fileType))
            {
                throw new UserFriendlyException(L("FileNotInAllowedFileTypes", AllowedFileTypes));
            }

            var validationResult = _fileValidatorManager.ValidateAll(new FileValidateInput(file));

            byte[] fileBytes;
            using (var stream = file.OpenReadStream())
            {
                fileBytes = stream.GetAllBytes();
            }

            var fileToken = Guid.NewGuid().ToString("N");
            _tempFileCacheManager.SetFile(fileToken, new TempFileInfo(file.FileName, fileType, fileBytes));

            return new FileUploadCacheOutput(fileToken);
        }
        catch (UserFriendlyException ex)
        {
            return new FileUploadCacheOutput(new ErrorInfo(ex.Message));
        }
    }

    public string[] GetFileAllowedTypes()
    {
        return AllowedFileTypes;
    }

    public override async Task EnqueueExcelImportJobAsync(ImportFromExcelJobArgs args)
    {
        await BackgroundJobManager.EnqueueAsync<ImportAssetsToExcelJob, ImportFromExcelJobArgs>(args);
    }

}