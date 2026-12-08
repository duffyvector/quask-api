using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using vectorapp.crm.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Abp.UI;
using vectorapp.Storage;
using vectorapp.Configuration;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments)]
public class ContactAttachmentsAppService(
					
                IRepository<ContactAttachment, Guid> contactAttachmentRepository
            
					
					
						, IRepository<Contact,Guid> lookupContactRepository
					
					
				, ITempFileCacheManager tempFileCacheManager
                , IAppConfigurationAccessor appConfigurationAccessor
			
                )
             : vectorappAppServiceBase, IContactAttachmentsAppService
{
     
				private readonly IRepository<ContactAttachment, Guid> _contactAttachmentRepository = contactAttachmentRepository;

				
				
						private readonly IRepository<Contact,Guid> _lookupContactRepository = lookupContactRepository;
					
				
			        private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;
                    private readonly IConfigurationRoot _appConfiguration = appConfigurationAccessor.Configuration;
			
            

     public virtual async Task<PagedResultDto<GetContactAttachmentForViewDto>> GetAll(GetAllContactAttachmentsInput input)
     {
        var filteredContactAttachments = ApplyFilters(_contactAttachmentRepository.GetAll()
						.Include( e => e.ContactFk), input);

        var contactAttachments = from o in filteredContactAttachments
                         join o1 in _lookupContactRepository.GetAll() on o.ContactId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()
                         
            select new
            {
              
                                o.RelatedType,
                                o.RelatedId,
                                o.Filename,
                                o.Description,
                                o.ContentType,
                                o.BlobUrl,
                                o.FileSize,
                                o.Tags,
                                o.CreationTime,
              Id = o.Id,
                         	ContactLastName = s1 == null || s1.LastName == null ? "" : s1.LastName.ToString()
            };

        var pagedAndFilteredContactAttachments = contactAttachments
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var totalCount = await filteredContactAttachments.CountAsync();

        var dbList = await pagedAndFilteredContactAttachments.ToListAsync();
        var results = new List<GetContactAttachmentForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetContactAttachmentForViewDto()
            {
                ContactAttachment = new ContactAttachmentDto
                {
                   
                                RelatedType = o.RelatedType,
                                RelatedId = o.RelatedId,
                                Filename = o.Filename,
                                Description = o.Description,
                                File = null,
                                Tags = o.Tags,
                                ContentType = o.ContentType,
                                BlobUrl = o.BlobUrl,
                                FileSize = o.FileSize,
                                CreationTime = o.CreationTime,
                    Id = o.Id,
                },
                         	ContactLastName = o.ContactLastName
            };

					
            
            results.Add(res);
        }

        return new PagedResultDto<GetContactAttachmentForViewDto>(
            totalCount,
            results
        );
        
     }
		 
		 public virtual async Task<GetContactAttachmentForViewDto> GetContactAttachmentForView(EntityDto<Guid> input)
         {
            var contactAttachment = await _contactAttachmentRepository.GetAsync(input.Id);

            var output = new GetContactAttachmentForViewDto { ContactAttachment = ObjectMapper.Map<ContactAttachmentDto>(contactAttachment) };
			
							if (output.ContactAttachment.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.ContactAttachment.ContactId);
								output.ContactLastName = _lookupContact?.LastName.ToString();
							}
						
			
            return output;
         }
     
     [AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Edit)]
     public virtual async Task<GetContactAttachmentForEditOutput> GetContactAttachmentForEdit(EntityDto<Guid> input)
     {
        var contactAttachment = await _contactAttachmentRepository.FirstOrDefaultAsync(input.Id);
       
        var output = new GetContactAttachmentForEditOutput {ContactAttachment = ObjectMapper.Map<CreateOrEditContactAttachmentDto>(contactAttachment)};
        
        
							if (output.ContactAttachment.ContactId != null)
							{
								var _lookupContact = await _lookupContactRepository.FirstOrDefaultAsync((Guid)output.ContactAttachment.ContactId);
								output.ContactLastName = _lookupContact?.LastName.ToString();
							}
						
        
        

        return output;
     }

     public virtual async Task CreateOrEdit(CreateOrEditContactAttachmentDto input)
     {
        if(input.Id == null){
            await Create(input);
        }
        else{
            await Update(input);
        }
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Create)]
     public virtual async Task<List<ContactAttachmentDto>> CreateManyFromTokens(CreateContactAttachmentsBatchInput input)
     {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        if (input.ContactId == Guid.Empty)
        {
            throw new UserFriendlyException("ContactId is required.");
        }

        if (input.FileTokens == null || input.FileTokens.Count == 0)
        {
            throw new UserFriendlyException("At least one file token is required.");
        }

        var contact = await _lookupContactRepository.FirstOrDefaultAsync(input.ContactId);
        if (contact == null)
        {
            throw new UserFriendlyException("Contact not found.");
        }

        var tokens = input.FileTokens
            .Where(t => !t.IsNullOrWhiteSpace())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (tokens.Count == 0)
        {
            throw new UserFriendlyException("At least one valid file token is required.");
        }

        var created = new List<ContactAttachmentDto>();

        foreach (var token in tokens)
        {
            var fileCache = _tempFileCacheManager.GetFileInfo(token);
            if (fileCache == null)
            {
                throw new UserFriendlyException("There is no such file with the token: " + token);
            }

            var serverFileName = SanitizeFileName(fileCache.FileName);
            var contentType = DetectContentType(serverFileName);
            var blobUrl = await UploadContactAttachmentToBlobStorageAsync(
                fileCache.File,
                serverFileName,
                input.ContactId,
                input.RelatedType,
                input.RelatedId);

            var attachment = new ContactAttachment
            {
                TenantId = AbpSession.TenantId,
                ContactId = input.ContactId,
                RelatedType = input.RelatedType,
                RelatedId = input.RelatedId ?? Guid.Empty,
                Filename = serverFileName,
                ContentType = contentType,
                FileSize = fileCache.File?.LongLength ?? 0,
                BlobUrl = blobUrl,
                Description = input.Description,
                Tags = input.Tags,
                File = null
            };

            await _contactAttachmentRepository.InsertAsync(attachment);

            created.Add(new ContactAttachmentDto
            {
                Id = attachment.Id,
                ContactId = attachment.ContactId,
                RelatedType = attachment.RelatedType,
                RelatedId = attachment.RelatedId,
                Filename = attachment.Filename,
                Description = attachment.Description,
                File = null,
                Tags = attachment.Tags,
                ContentType = attachment.ContentType,
                FileSize = attachment.FileSize,
                BlobUrl = attachment.BlobUrl,
                CreationTime = attachment.CreationTime
            });
        }

        return created;
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Create)]
     protected virtual async Task Create(CreateOrEditContactAttachmentDto input)
     {
        if (input.ContactId == null || input.ContactId == Guid.Empty)
        {
            throw new UserFriendlyException("ContactId is required.");
        }

        if (input.FileToken.IsNullOrWhiteSpace())
        {
            throw new UserFriendlyException("A file token is required.");
        }

        var fileCache = _tempFileCacheManager.GetFileInfo(input.FileToken);
        if (fileCache == null)
        {
            throw new UserFriendlyException("There is no such file with the token: " + input.FileToken);
        }

        var serverFileName = SanitizeFileName(fileCache.FileName);
        var contentType = DetectContentType(serverFileName);
        var blobUrl = await UploadContactAttachmentToBlobStorageAsync(
            fileCache.File,
            serverFileName,
            input.ContactId.Value,
            input.RelatedType,
            input.RelatedId == Guid.Empty ? null : input.RelatedId);

        var contactAttachment = ObjectMapper.Map<ContactAttachment>(input);
        contactAttachment.TenantId = AbpSession.TenantId;
        contactAttachment.Filename = serverFileName;
        contactAttachment.ContentType = contentType;
        contactAttachment.FileSize = fileCache.File?.LongLength ?? 0;
        contactAttachment.BlobUrl = blobUrl;
        contactAttachment.File = null;

        await _contactAttachmentRepository.InsertAsync(contactAttachment);
     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Edit)]
     protected virtual async Task Update(CreateOrEditContactAttachmentDto input)
     {
        var contactAttachment = await _contactAttachmentRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, contactAttachment);

                        if(!string.IsNullOrEmpty(input.FileToken))
                        {
                            if (contactAttachment.ContactId == null || contactAttachment.ContactId == Guid.Empty)
                            {
                                throw new UserFriendlyException("ContactId is required to upload attachment files.");
                            }

                            var fileCache = _tempFileCacheManager.GetFileInfo(input.FileToken);
                            if (fileCache == null)
                            {
                                throw new UserFriendlyException("There is no such file with the token: " + input.FileToken);
                            }

                            var serverFileName = SanitizeFileName(fileCache.FileName);
                            var contentType = DetectContentType(serverFileName);
                            var blobUrl = await UploadContactAttachmentToBlobStorageAsync(
                                fileCache.File,
                                serverFileName,
                                contactAttachment.ContactId.Value,
                                contactAttachment.RelatedType,
                                contactAttachment.RelatedId == Guid.Empty ? null : contactAttachment.RelatedId);

                            contactAttachment.Filename = serverFileName;
                            contactAttachment.ContentType = contentType;
                            contactAttachment.FileSize = fileCache.File?.LongLength ?? 0;
                            contactAttachment.BlobUrl = blobUrl;
                            contactAttachment.File = null;
                        }

     }

     [AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Delete)]
      public virtual async Task Delete(EntityDto<Guid> input)
      {
         await _contactAttachmentRepository.DeleteAsync(input.Id);
      }

      

      

      

      

      

      

       

      
      private IQueryable<ContactAttachment> ApplyFilters(IQueryable<ContactAttachment> query, GetAllContactAttachmentsInput input)
      {
         var relatedTypeFilter = input.RelatedTypeFilter.HasValue
                        ? (RelatedType) input.RelatedTypeFilter
                        : default;			
					
         return query
            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false  || e.ContentType.Contains(input.Filter) || e.Filename.Contains(input.Filter) || e.BlobUrl.Contains(input.Filter) || e.Description.Contains(input.Filter) || e.Tags.Contains(input.Filter))
						.WhereIf(input.RelatedTypeFilter.HasValue && input.RelatedTypeFilter > -1, e => e.RelatedType == relatedTypeFilter)
						.WhereIf(input.RelatedIdFilter.HasValue, e => e.RelatedId == input.RelatedIdFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContentTypeFilter),  e => e.ContentType.Contains(input.ContentTypeFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.FilenameFilter),  e => e.Filename.Contains(input.FilenameFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.BlobUrlFilter),  e => e.BlobUrl.Contains(input.BlobUrlFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter),  e => e.Description.Contains(input.DescriptionFilter))
						.WhereIf(!string.IsNullOrWhiteSpace(input.ContactLastNameFilter), e => e.ContactFk != null && e.ContactFk.LastName == input.ContactLastNameFilter)
						.WhereIf(input.ContactIdFilter.HasValue, e => e.ContactId == input.ContactIdFilter)
						.WhereIf(!string.IsNullOrWhiteSpace(input.TagsFilter), e => e.Tags.Contains(input.TagsFilter))
						.WhereIf(input.MinCreationTimeFilter.HasValue, e => e.CreationTime >= input.MinCreationTimeFilter.Value)
						.WhereIf(input.MaxCreationTimeFilter.HasValue, e => e.CreationTime <= input.MaxCreationTimeFilter.Value);
      }
       

       

      

      

		[AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments)]
         public async Task<PagedResultDto<ContactAttachmentContactLookupTableDto>> GetAllContactForLookupTable(GetAllForLookupTableInput input)
         {
			
			
             var query = _lookupContactRepository.GetAll().WhereIf(
                  !string.IsNullOrWhiteSpace(input.Filter),
                   e=> e.LastName != null && e.LastName.Contains(input.Filter)
			
                );

            var totalCount = await query.CountAsync();

            var contactList = await query
                .PageBy(input)
                .ToListAsync();

			var lookupTableDtoList = new List<ContactAttachmentContactLookupTableDto>();
			foreach(var contact in contactList){
				lookupTableDtoList.Add(new ContactAttachmentContactLookupTableDto
				{
					Id = contact.Id.ToString(),
					DisplayName =  contact.LastName.ToString()
				});
			}

            return new PagedResultDto<ContactAttachmentContactLookupTableDto>(
                totalCount,
                lookupTableDtoList
            );
         }

      

		[AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Create)]
         public async Task<ContactAttachmentContactLookupTableDto> CreateContactForLookup(CreateContactForLookupInput input)
         {
            var contact = ObjectMapper.Map<Contact>(input);

            await _lookupContactRepository.InsertAsync(contact);
            await CurrentUnitOfWork.SaveChangesAsync();

            return new ContactAttachmentContactLookupTableDto
            {
                Id = contact.Id.ToString(),
                DisplayName = contact.LastName.ToString()
            };
         }

      
                private static readonly Dictionary<string, string> _mimeTypes = new(StringComparer.OrdinalIgnoreCase)
                {
                    { ".jpg",  "image/jpeg" },
                    { ".jpeg", "image/jpeg" },
                    { ".png",  "image/png" },
                    { ".gif",  "image/gif" },
                    { ".webp", "image/webp" },
                    { ".svg",  "image/svg+xml" },
                    { ".pdf",  "application/pdf" },
                    { ".doc",  "application/msword" },
                    { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
                    { ".xls",  "application/vnd.ms-excel" },
                    { ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
                    { ".txt",  "text/plain" },
                    { ".csv",  "text/csv" },
                    { ".json", "application/json" },
                    { ".zip",  "application/zip" }
                };

                private static string DetectContentType(string fileName)
                {
                    var ext = Path.GetExtension(fileName);
                    return _mimeTypes.TryGetValue(ext, out var ct) ? ct : "application/octet-stream";
                }

                private static string SanitizeFileName(string fileName)
                {
                    var name = Path.GetFileName(fileName ?? string.Empty);
                    if (name.IsNullOrWhiteSpace())
                    {
                        name = "upload.bin";
                    }

                    foreach (var c in Path.GetInvalidFileNameChars())
                    {
                        name = name.Replace(c, '_');
                    }

                    return name;
                }

                private string BuildBlobPath(Guid contactId, RelatedType relatedType, Guid? relatedId, string fileName)
                {
                    var tenantPath = AbpSession.TenantId.HasValue
                        ? $"tenant_{AbpSession.TenantId.Value}"
                        : "host";

                    var relatedPath = relatedId.HasValue && relatedId.Value != Guid.Empty
                        ? $"/{relatedType.ToString().ToLowerInvariant()}/{relatedId.Value}"
                        : string.Empty;

                    return $"{tenantPath}/contacts/{contactId}{relatedPath}/{DateTime.UtcNow:yyyy}/{DateTime.UtcNow:MM}/{Guid.NewGuid():N}_{fileName}";
                }

                private async Task<string> UploadContactAttachmentToBlobStorageAsync(
                    byte[] fileBytes,
                    string fileName,
                    Guid contactId,
                    RelatedType relatedType,
                    Guid? relatedId)
                {
                    var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
                    if (string.IsNullOrWhiteSpace(connectionString))
                    {
                        throw new UserFriendlyException("Azure Blob Storage connection string is not configured.");
                    }

                    var containerName = _appConfiguration["AzureBlob:ContactAttachmentsContainer"] ?? "contact-attachments";
                    var blobPath = BuildBlobPath(contactId, relatedType, relatedId, fileName);
                    var contentType = DetectContentType(fileName);

                    var blobServiceClient = new BlobServiceClient(connectionString);
                    var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                    await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

                    var blobClient = containerClient.GetBlobClient(blobPath);
                    using var ms = new MemoryStream(fileBytes ?? Array.Empty<byte>());
                    await blobClient.UploadAsync(ms, new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
                    });

                    return blobClient.Uri.ToString();
                }

                protected virtual Task<string> GetBinaryFileName(Guid? fileId)
                {
                    return Task.FromResult<string>(null);
                }
		

     
                    [AbpAuthorize(AppPermissions.Pages_Administration_ContactAttachments_Edit)]
                    public virtual async Task RemoveFileFile(EntityDto<Guid> input)
                    {
                        await Task.CompletedTask;
                        throw new UserFriendlyException("ContactAttachment files are blob-backed and cannot be removed with this endpoint. Replace or delete the attachment record instead.");
                    }        
        
     
     

     
}
