using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Abp.EntityFrameworkCore.Repositories;
using Abp.UI;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using vectorapp.Chat;
using vectorapp.Configuration.Dtos;
using vectorapp.crm;
using vectorapp.Dto;

namespace vectorapp.Configuration;

public partial class DatasetsAppService
{
    private async Task AssociateConversationAsync(Dataset dataset, ExecuteAgentWithImagesInput input, AgentResponseDto response)
    {
        var storedImages = await StoreProvidedImagesAsync(dataset.Id, input.Images);
        var contactId = await ResolveContactIdAsync(dataset, input.ContactId);

        if (IsWebChat(dataset) || response is WebChatAgentResponseDto)
        {
            await AssociateWebChatAsync(dataset, input, response as WebChatAgentResponseDto, contactId, storedImages);
            return;
        }

        var addedPrompts = _promptRepository.GetDbContext().ChangeTracker.Entries<Prompt>()
            .Where(entry => entry.State == EntityState.Added && entry.Entity.DatasetId == dataset.Id)
            .Select(entry => entry.Entity)
            .ToList();

        if (addedPrompts.Count > 0)
        {
            foreach (var prompt in addedPrompts)
            {
                if (contactId.HasValue)
                {
                    prompt.ContactId = contactId;
                }

                if (storedImages.Count > 0)
                {
                    prompt.ProvidedImagesJson = ProvidedImageJson.Serialize(storedImages);
                }
            }

            return;
        }

        await _promptRepository.InsertAsync(new Prompt
        {
            UserPrompt = input.UserPrompt,
            DatasetId = dataset.Id,
            TenantId = AbpSession.TenantId,
            ContactId = contactId,
            ProvidedImagesJson = ProvidedImageJson.Serialize(storedImages)
        });
    }

    private async Task AssociateWebChatAsync(
        Dataset dataset,
        ExecuteAgentWithImagesInput input,
        WebChatAgentResponseDto webChat,
        Guid? contactId,
        List<ProvidedImageDto> storedImages)
    {
        if (webChat == null || webChat.ChatSessionId == Guid.Empty)
        {
            return;
        }

        var session = await _chatSessionRepository.FirstOrDefaultAsync(webChat.ChatSessionId);
        if (session == null)
        {
            return;
        }

        if (contactId.HasValue)
        {
            session.ContactId = contactId;
        }

        if (storedImages.Count > 0)
        {
            session.ProvidedImagesJson = ProvidedImageJson.Merge(session.ProvidedImagesJson, storedImages);
        }

        session.LastActivityAt = DateTime.UtcNow;
        await _chatSessionRepository.UpdateAsync(session);

        await _chatMessageRepository.InsertAsync(new ChatMessage
        {
            TenantId = AbpSession.TenantId,
            StateAtSend = session.ConversationState,
            Content = input.UserPrompt,
            MessageRole = "user",
            ChatSessionId = session.Id,
            DatasetId = dataset.Id,
            ProvidedImagesJson = ProvidedImageJson.Serialize(storedImages)
        });

        if (!string.IsNullOrWhiteSpace(webChat.MessageText))
        {
            await _chatMessageRepository.InsertAsync(new ChatMessage
            {
                TenantId = AbpSession.TenantId,
                StateAtSend = session.ConversationState,
                Content = webChat.MessageText,
                MessageRole = "assistant",
                ChatSessionId = session.Id,
                DatasetId = dataset.Id
            });
        }

        webChat.Images = storedImages.Select(image => new WebChatImageDto
        {
            FileName = image.FileName,
            MimeType = image.MimeType,
            StorageUrl = image.ImageUrl
        }).ToList();
    }

    private async Task<Guid?> ResolveContactIdAsync(Dataset dataset, Guid? contactId)
    {
        if (!dataset.UseWithContact || !contactId.HasValue || contactId.Value == Guid.Empty)
        {
            return null;
        }

        var contact = await _contactRepository.FirstOrDefaultAsync(contactId.Value);
        return contact?.Id;
    }

    private async Task<List<ProvidedImageDto>> StoreProvidedImagesAsync(Guid datasetId, List<ImageInputDto> images)
    {
        var stored = new List<ProvidedImageDto>();
        if (images == null || images.Count == 0)
        {
            return stored;
        }

        var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new UserFriendlyException("Azure Blob Storage connection string is not configured.");
        }

        var containerName = _appConfiguration["AzureBlob:AskAiImagesContainer"] ?? "askai-images";
        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

        var tenantPath = AbpSession.TenantId.HasValue ? $"tenant_{AbpSession.TenantId.Value}" : "host";

        foreach (var image in images)
        {
            if (string.IsNullOrWhiteSpace(image?.ImageBase64))
            {
                continue;
            }

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(image.ImageBase64);
            }
            catch (FormatException)
            {
                Logger.Warn($"Skipping image '{image.FileName}' because the base64 payload is invalid.");
                continue;
            }

            var fileName = SanitizeImageFileName(image.FileName, image.MimeType);
            var blobPath = $"{tenantPath}/askai/{datasetId}/{DateTime.UtcNow:yyyy}/{DateTime.UtcNow:MM}/{Guid.NewGuid():N}_{fileName}";
            var blobClient = containerClient.GetBlobClient(blobPath);
            using var stream = new MemoryStream(bytes);
            await blobClient.UploadAsync(stream, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = string.IsNullOrWhiteSpace(image.MimeType) ? "image/jpeg" : image.MimeType
                }
            });

            stored.Add(new ProvidedImageDto
            {
                ImageUrl = blobClient.Uri.ToString(),
                FileName = fileName,
                MimeType = image.MimeType
            });
        }

        return stored;
    }

    private static bool IsWebChat(Dataset dataset)
    {
        return string.Equals(dataset.AgentType, "WebChat", StringComparison.OrdinalIgnoreCase);
    }

    private static string SanitizeImageFileName(string fileName, string mimeType)
    {
        var name = Path.GetFileName(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(name))
        {
            var subtype = (mimeType ?? "image/jpeg").Split('/').LastOrDefault()?.Split(';')[0] ?? "jpg";
            if (subtype == "jpeg")
            {
                subtype = "jpg";
            }

            name = $"image.{subtype}";
        }

        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return name;
    }
}
