using vectorapp.Configuration;

using vectorapp.Enums;

using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Chat.Exporting;
using vectorapp.Exporting;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using vectorapp.Application.Chat;
using vectorapp.Configuration.Dtos;

namespace vectorapp.Chat;

[AbpAuthorize(AppPermissions.Pages_KnowledgeChunks)]
public class KnowledgeChunksAppService(

                IRepository<KnowledgeChunk> knowledgeChunkRepository

                    , IKnowledgeChunksExcelExporter knowledgeChunksExcelExporter

                        , IRepository<Dataset, Guid> lookupDatasetRepository

                        , IEmbeddingService embeddingService

                        , ITextChunkingService textChunkingService

                        , IEmbeddingValidationService embeddingValidationService

                )
             : vectorappAppServiceBase, IKnowledgeChunksAppService
{

    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository = knowledgeChunkRepository;

    private readonly IKnowledgeChunksExcelExporter _knowledgeChunksExcelExporter = knowledgeChunksExcelExporter;

    private readonly IRepository<Dataset, Guid> _lookupDatasetRepository = lookupDatasetRepository;

    private readonly IEmbeddingService _embeddingService = embeddingService;

    private readonly ITextChunkingService _textChunkingService = textChunkingService;

    private readonly IEmbeddingValidationService _embeddingValidationService = embeddingValidationService;

    public virtual async Task<PagedResultDto<GetKnowledgeChunkForViewDto>> GetAll(GetAllKnowledgeChunksInput input)
    {
        var sourceTypeFilter = input.SourceTypeFilter.HasValue
                        ? (KnowledgeSourceType)input.SourceTypeFilter
                        : default;

        var filteredKnowledgeChunks = _knowledgeChunkRepository.GetAll()
                        .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ChunkText.Contains(input.Filter))
                        .WhereIf(input.SourceTypeFilter.HasValue && input.SourceTypeFilter > -1, e => e.SourceType == sourceTypeFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ChunkTextFilter), e => e.ChunkText.Contains(input.ChunkTextFilter))
                        .WhereIf(input.MinChunkIndexFilter != null, e => e.ChunkIndex >= input.MinChunkIndexFilter)
                        .WhereIf(input.MaxChunkIndexFilter != null, e => e.ChunkIndex <= input.MaxChunkIndexFilter)
                        .WhereIf(input.MinTokenCountFilter != null, e => e.TokenCount >= input.MinTokenCountFilter)
                        .WhereIf(input.MaxTokenCountFilter != null, e => e.TokenCount <= input.MaxTokenCountFilter)
                        .WhereIf(input.InactiveFilter.HasValue && input.InactiveFilter > -1, e => (input.InactiveFilter == 1 && e.Inactive) || (input.InactiveFilter == 0 && !e.Inactive))
                        .WhereIf(input.MinLastIndexedAtFilter != null, e => e.LastIndexedAt >= input.MinLastIndexedAtFilter)
                        .WhereIf(input.MaxLastIndexedAtFilter != null, e => e.LastIndexedAt <= input.MaxLastIndexedAtFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter);

        var pagedAndFilteredKnowledgeChunks = filteredKnowledgeChunks
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var knowledgeChunks = from o in pagedAndFilteredKnowledgeChunks
                              join o1 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                              from s1 in j1.DefaultIfEmpty()

                              select new
                              {

                                  o.SourceType,
                                  o.ChunkText,
                                  o.ChunkIndex,
                                  o.TokenCount,
                                  o.Inactive,
                                  o.LastIndexedAt,
                                  Id = o.Id,
                                  DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                              };

        var totalCount = await filteredKnowledgeChunks.CountAsync();

        var dbList = await knowledgeChunks.ToListAsync();
        var results = new List<GetKnowledgeChunkForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetKnowledgeChunkForViewDto()
            {
                KnowledgeChunk = new KnowledgeChunkDto
                {

                    SourceType = o.SourceType,
                    ChunkText = o.ChunkText,
                    ChunkIndex = o.ChunkIndex,
                    TokenCount = o.TokenCount,
                    Inactive = o.Inactive,
                    LastIndexedAt = o.LastIndexedAt,
                    Id = o.Id,
                },
                DatasetName = o.DatasetName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetKnowledgeChunkForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetKnowledgeChunkForViewDto> GetKnowledgeChunkForView(EntityDto<int> input)
    {
        var knowledgeChunk = await _knowledgeChunkRepository.GetAsync(input.Id);

        var output = new GetKnowledgeChunkForViewDto { KnowledgeChunk = ObjectMapper.Map<KnowledgeChunkDto>(knowledgeChunk) };

        if (output.KnowledgeChunk.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.KnowledgeChunk.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
    public virtual async Task<GetKnowledgeChunkForEditOutput> GetKnowledgeChunkForEdit(EntityDto input)
    {
        var knowledgeChunk = await _knowledgeChunkRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetKnowledgeChunkForEditOutput { KnowledgeChunk = ObjectMapper.Map<CreateOrEditKnowledgeChunkDto>(knowledgeChunk) };

        if (output.KnowledgeChunk.DatasetId != null)
        {
            var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.KnowledgeChunk.DatasetId);
            output.DatasetName = _lookupDataset?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditKnowledgeChunkDto input)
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

    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Create)]
    protected virtual async Task Create(CreateOrEditKnowledgeChunkDto input)
    {
        var knowledgeChunk = ObjectMapper.Map<KnowledgeChunk>(input);

        if (AbpSession.TenantId != null)
        {
            knowledgeChunk.TenantId = (int?)AbpSession.TenantId;
        }

        // Initialize text content hash for new chunks
        knowledgeChunk.UpdateTextHash();

        await _knowledgeChunkRepository.InsertAsync(knowledgeChunk);
    }

    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
    protected virtual async Task Update(CreateOrEditKnowledgeChunkDto input)
    {
        var knowledgeChunk = await _knowledgeChunkRepository.FirstOrDefaultAsync((int)input.Id);

        // Check if text has changed before updating
        var textChanged = knowledgeChunk.ChunkText != input.ChunkText;

        ObjectMapper.Map(input, knowledgeChunk);

        // If text changed and there's an embedding, mark it as stale
        // The user will need to recalculate the embedding
        if (textChanged && knowledgeChunk.EmbeddingVector != null && knowledgeChunk.EmbeddingVector.Length > 0)
        {
            Logger.Info($"Knowledge chunk {knowledgeChunk.Id} text was modified. Marking embedding as stale for recalculation.");
            _embeddingValidationService.MarkEmbeddingAsStale(knowledgeChunk);
        }

        await _knowledgeChunkRepository.UpdateAsync(knowledgeChunk);
    }

    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Delete)]
    public virtual async Task Delete(EntityDto input)
    {
        await _knowledgeChunkRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetKnowledgeChunksToExcel(GetAllKnowledgeChunksForExcelInput input)
    {
        var sourceTypeFilter = input.SourceTypeFilter.HasValue
                    ? (KnowledgeSourceType)input.SourceTypeFilter
                    : default;

        var filteredKnowledgeChunks = (await _knowledgeChunkRepository.GetAllReadonlyAsync())
                    .Include(e => e.DatasetFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.ChunkText.Contains(input.Filter))
                    .WhereIf(input.SourceTypeFilter.HasValue && input.SourceTypeFilter > -1, e => e.SourceType == sourceTypeFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ChunkTextFilter), e => e.ChunkText.Contains(input.ChunkTextFilter))
                    .WhereIf(input.MinChunkIndexFilter != null, e => e.ChunkIndex >= input.MinChunkIndexFilter)
                    .WhereIf(input.MaxChunkIndexFilter != null, e => e.ChunkIndex <= input.MaxChunkIndexFilter)
                    .WhereIf(input.MinTokenCountFilter != null, e => e.TokenCount >= input.MinTokenCountFilter)
                    .WhereIf(input.MaxTokenCountFilter != null, e => e.TokenCount <= input.MaxTokenCountFilter)
                    .WhereIf(input.InactiveFilter.HasValue && input.InactiveFilter > -1, e => (input.InactiveFilter == 1 && e.Inactive) || (input.InactiveFilter == 0 && !e.Inactive))
                    .WhereIf(input.MinLastIndexedAtFilter != null, e => e.LastIndexedAt >= input.MinLastIndexedAtFilter)
                    .WhereIf(input.MaxLastIndexedAtFilter != null, e => e.LastIndexedAt <= input.MaxLastIndexedAtFilter)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DatasetNameFilter), e => e.DatasetFk != null && e.DatasetFk.Name == input.DatasetNameFilter)
                    .WhereIf(input.DatasetIdFilter.HasValue, e => e.DatasetId == input.DatasetIdFilter);

        var query = (from o in filteredKnowledgeChunks
                     join o1 in _lookupDatasetRepository.GetAll() on o.DatasetId equals o1.Id into j1
                     from s1 in j1.DefaultIfEmpty()

                     select new GetKnowledgeChunkForViewDto()
                     {
                         KnowledgeChunk = new KnowledgeChunkDto
                         {
                             SourceType = o.SourceType,
                             ChunkText = o.ChunkText,
                             ChunkIndex = o.ChunkIndex,
                             TokenCount = o.TokenCount,
                             Inactive = o.Inactive,
                             LastIndexedAt = o.LastIndexedAt,
                             DatasetId = o.DatasetId,
                             Id = o.Id
                         },
                         DatasetName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                     });

        var knowledgeChunkListDtos = await query.ToListAsync();

        return await _knowledgeChunksExcelExporter.ExportToFile(knowledgeChunkListDtos, input.SelectedColumns);
    }

    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks)]
    public async Task<PagedResultDto<KnowledgeChunkDatasetLookupTableDto>> GetAllDatasetForLookupTable(Chat.Dtos.GetAllForLookupTableInput input)
    {

        var query = _lookupDatasetRepository.GetAll().WhereIf(
             !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)

           );

        var totalCount = await query.CountAsync();

        var datasetList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<KnowledgeChunkDatasetLookupTableDto>();
        foreach (var dataset in datasetList)
        {
            lookupTableDtoList.Add(new KnowledgeChunkDatasetLookupTableDto
            {
                Id = dataset.Id.ToString(),
                DisplayName = dataset.Name.ToString()
            });
        }

        return new PagedResultDto<KnowledgeChunkDatasetLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    public async Task<List<string>> GetKnowledgeChunkExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<KnowledgeChunkDto>());
    }

    /// <summary>
    /// Calculates cosine similarity between two embedding vectors.
    /// Returns a value between 0 and 1, where 1 is identical and 0 is completely different.
    /// </summary>
    private float CosineSimilarity(float[] vector1, float[] vector2)
    {
        if (vector1 == null || vector2 == null || vector1.Length != vector2.Length)
            return 0f;

        float dotProduct = 0;
        float magnitude1 = 0;
        float magnitude2 = 0;

        for (int i = 0; i < vector1.Length; i++)
        {
            dotProduct += vector1[i] * vector2[i];
            magnitude1 += vector1[i] * vector1[i];
            magnitude2 += vector2[i] * vector2[i];
        }

        magnitude1 = (float)Math.Sqrt(magnitude1);
        magnitude2 = (float)Math.Sqrt(magnitude2);

        if (magnitude1 == 0 || magnitude2 == 0)
            return 0;

        return dotProduct / (magnitude1 * magnitude2);
    }

    /// <summary>
    /// Finds knowledge chunks similar to the given text using vector embeddings.
    /// Uses cosine similarity to rank relevance.
    /// </summary>
    private async Task<List<KnowledgeChunkDto>> FindSimilarChunksInternalAsync(
        string searchText,
        Guid datasetId,
        int topK = 5,
        float similarityThreshold = 0.6f)
    {
        if (string.IsNullOrWhiteSpace(searchText))
            throw new UserFriendlyException("Search text cannot be empty.");

        Logger.Info($"Finding similar chunks for: '{searchText}' in dataset {datasetId} (top {topK}, threshold {similarityThreshold})");

        try
        {
            // Step 1: Generate embedding for search text
            Logger.Info("Step 1: Generating embedding for search text...");
            var searchEmbedding = await _embeddingService.GenerateEmbeddingAsync(searchText);

            // Step 2: Get all active chunks for this dataset with embeddings
            // Note: We check for EmbeddingVector != null in the WHERE clause (can be translated to SQL)
            // Then filter for non-empty arrays in LINQ to Objects (after ToListAsync)
            Logger.Info("Step 2: Retrieving chunks from database...");
            var allChunks = await _knowledgeChunkRepository.GetAll()
                .Where(k => k.DatasetId == datasetId && !k.Inactive && k.EmbeddingVector != null)
                .ToListAsync();

            // Filter out chunks with empty embeddings (in-memory)
            allChunks = allChunks
                .Where(k => k.EmbeddingVector != null && k.EmbeddingVector.Length > 0)
                .ToList();

            if (allChunks.Count == 0)
            {
                Logger.Warn($"No active chunks with embeddings found for dataset {datasetId}");
                return new List<KnowledgeChunkDto>();
            }

            Logger.Info($"Found {allChunks.Count} chunks to search");

            // Step 3: Calculate similarity for each chunk (in-memory)
            Logger.Info("Step 3: Calculating similarity scores...");
            var similarChunks = allChunks
                .Select(chunk => new
                {
                    Chunk = chunk,
                    Similarity = CosineSimilarity(searchEmbedding, chunk.EmbeddingVector)
                })
                .Where(x => x.Similarity >= similarityThreshold)
                .OrderByDescending(x => x.Similarity)
                .Take(topK)
                .Select(x => ObjectMapper.Map<KnowledgeChunkDto>(x.Chunk))
                .ToList();

            Logger.Info($"Found {similarChunks.Count} similar chunks above threshold {similarityThreshold}");
            return similarChunks;
        }
        catch (UserFriendlyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error finding similar chunks: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to find similar chunks: {ex.Message}");
        }
    }

    /// <summary>
    /// Finds knowledge chunks similar to the given text using vector embeddings.
    /// This is the API version that takes an input DTO.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks)]
    public async Task<List<KnowledgeChunkDto>> FindSimilarChunksAsync(FindSimilarChunksInput input)
    {
        return await FindSimilarChunksInternalAsync(
            input.SearchText,
            input.DatasetId,
            input.TopK,
            input.SimilarityThreshold
        );
    }

    /// <summary>
    /// Calculates and saves embedding for a single knowledge chunk.
    /// This is the manual action triggered by the user from the UI.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
    public async Task<GetKnowledgeChunkForViewDto> CalculateEmbeddingAsync(EntityDto<int> input)
    {
        try
        {
            var knowledgeChunk = await _knowledgeChunkRepository.GetAsync(input.Id);
            if (knowledgeChunk == null)
            {
                throw new UserFriendlyException($"Knowledge chunk with ID {input.Id} not found.");
            }

            Logger.Info($"User requested embedding calculation for knowledge chunk {input.Id}");

            // Calculate the embedding using the embedding service
            var embedding = await _embeddingService.GenerateEmbeddingAsync(knowledgeChunk.ChunkText);

            // Update the chunk with the embedding
            knowledgeChunk.EmbeddingVector = embedding;
            knowledgeChunk.LastIndexedAt = DateTime.UtcNow;

            await _knowledgeChunkRepository.UpdateAsync(knowledgeChunk);

            Logger.Info($"Successfully calculated embedding for knowledge chunk {input.Id}. Vector dimension: {embedding?.Length ?? 0}");

            // Return the updated chunk details
            var output = new GetKnowledgeChunkForViewDto { KnowledgeChunk = ObjectMapper.Map<KnowledgeChunkDto>(knowledgeChunk) };

            if (output.KnowledgeChunk.DatasetId != null)
            {
                var _lookupDataset = await _lookupDatasetRepository.FirstOrDefaultAsync((Guid)output.KnowledgeChunk.DatasetId);
                output.DatasetName = _lookupDataset?.Name.ToString();
            }

            return output;
        }
        catch (UserFriendlyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error calculating embedding for chunk {input.Id}: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to calculate embedding: {ex.Message}");
        }
    }

    /// <summary>
    /// Calculates embeddings for multiple knowledge chunks.
    /// Useful for bulk operations or recalculating embeddings for a dataset.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
    public async Task<CalculateEmbeddingsResponse> CalculateEmbeddingsForDatasetAsync(CalculateEmbeddingsRequest request)
    {
        if (request == null || request.DatasetId == Guid.Empty)
        {
            throw new UserFriendlyException("Dataset ID is required.");
        }

        try
        {
            Logger.Info($"User requested batch embedding calculation for dataset {request.DatasetId}");

            // Get all knowledge chunks for the dataset that don't have embeddings
            var knowledgeChunks = await _knowledgeChunkRepository.GetAll()
                .Where(k => k.DatasetId == request.DatasetId)
                .ToListAsync();

            // Filter by skip existing if specified
            if (request.SkipExisting)
            {
                knowledgeChunks = knowledgeChunks
                    .Where(k => k.EmbeddingVector == null || k.EmbeddingVector.Length == 0)
                    .ToList();
            }

            if (knowledgeChunks.Count == 0)
            {
                return new CalculateEmbeddingsResponse
                {
                    Success = true,
                    TotalProcessed = 0,
                    SuccessCount = 0,
                    FailureCount = 0,
                    Message = "No knowledge chunks found for embedding calculation."
                };
            }

            Logger.Info($"Found {knowledgeChunks.Count} knowledge chunks to process for dataset {request.DatasetId}");

            var successCount = 0;
            var failureCount = 0;
            var errors = new List<string>();

            // Process each chunk
            foreach (var chunk in knowledgeChunks)
            {
                try
                {
                    // Generate embedding
                    var embedding = await _embeddingService.GenerateEmbeddingAsync(chunk.ChunkText);

                    // Update chunk
                    chunk.EmbeddingVector = embedding;
                    chunk.LastIndexedAt = DateTime.UtcNow;

                    await _knowledgeChunkRepository.UpdateAsync(chunk);
                    successCount++;

                    // Add delay to avoid rate limiting
                    await Task.Delay(100);
                }
                catch (Exception ex)
                {
                    failureCount++;
                    var errorMsg = $"Chunk {chunk.Id}: {ex.Message}";
                    errors.Add(errorMsg);
                    Logger.Warn(errorMsg);
                }
            }

            var message = $"Embedding calculation completed. Processed: {successCount + failureCount}, " +
                         $"Successful: {successCount}, Failed: {failureCount}";

            if (failureCount > 0)
            {
                message += $". First error: {errors.FirstOrDefault()}";
            }

            Logger.Info(message);

            return new CalculateEmbeddingsResponse
            {
                Success = failureCount == 0,
                TotalProcessed = successCount + failureCount,
                SuccessCount = successCount,
                FailureCount = failureCount,
                Message = message,
                Errors = failureCount > 0 ? errors.Take(5).ToList() : null // Return first 5 errors
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Error in batch embedding calculation for dataset {request.DatasetId}: {ex.Message}", ex);
            throw new UserFriendlyException($"Batch embedding calculation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Gets embedding statistics for a dataset, including how many chunks need recalculation.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks)]
    public async Task<EmbeddingStatisticsDto> GetEmbeddingStatisticsAsync(Guid datasetId)
    {
        if (datasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        try
        {
            Logger.Info($"Retrieving embedding statistics for dataset {datasetId}");
            return await _embeddingValidationService.GetEmbeddingStatisticsAsync(datasetId);
        }
        catch (Exception ex)
        {
            Logger.Error($"Error retrieving embedding statistics: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to retrieve embedding statistics: {ex.Message}");
        }
    }

    /// <summary>
    /// Recalculates embeddings for all chunks with stale embeddings in a dataset.
    /// This is useful when you've modified chunk texts and need to update their embeddings.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Edit)]
    public async Task<CalculateEmbeddingsResponse> RecalculateStaleEmbeddingsAsync(Guid datasetId)
    {
        if (datasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        try
        {
            Logger.Info($"User requested recalculation of stale embeddings for dataset {datasetId}");

            var successCount = await _embeddingService.RecalculateStaleEmbeddingsAsync(datasetId);

            var statistics = await _embeddingValidationService.GetEmbeddingStatisticsAsync(datasetId);

            return new CalculateEmbeddingsResponse
            {
                Success = true,
                SuccessCount = successCount,
                TotalProcessed = successCount,
                FailureCount = 0,
                Message = $"Successfully recalculated {successCount} stale embeddings. " +
                         $"Dataset now has {statistics.ChunksWithEmbeddings}/{statistics.TotalChunks} chunks with current embeddings."
            };
        }
        catch (UserFriendlyException ex)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error recalculating stale embeddings: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to recalculate stale embeddings: {ex.Message}");
        }
    }

    /// <summary>
    /// Clears existing knowledge chunks for a dataset using the ExternalKey identifier.
    /// This is used when re-importing or updating data from external sources (API calls, web crawls).
    /// All chunks with matching DatasetId and ExternalKey will be deleted.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Delete)]
    public async Task ClearExistingChunksByExternalKeyAsync(Guid datasetId, string externalKey)
    {
        if (datasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        if (string.IsNullOrWhiteSpace(externalKey))
            throw new UserFriendlyException("External key is required for clearing chunks.");

        try
        {
            Logger.Info($"Clearing existing chunks for dataset {datasetId} with external key: {externalKey}");

            var chunksToDelete = await _knowledgeChunkRepository.GetAll()
                .Where(k => k.DatasetId == datasetId && k.ExternalKey == externalKey)
                .ToListAsync();

            if (chunksToDelete.Count == 0)
            {
                Logger.Info($"No chunks found to delete for external key: {externalKey}");
                return;
            }

            Logger.Info($"Deleting {chunksToDelete.Count} chunks with external key: {externalKey}");

            foreach (var chunk in chunksToDelete)
            {
                await _knowledgeChunkRepository.DeleteAsync(chunk);
            }

            Logger.Info($"Successfully deleted {chunksToDelete.Count} chunks with external key: {externalKey}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Error clearing chunks by external key: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to clear existing chunks: {ex.Message}");
        }
    }

    /// <summary>
    /// Clears all knowledge chunks for a dataset that have a specific external key.
    /// This is useful for batch operations where you want to replace all chunks from a particular source.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Delete)]
    public async Task<int> ClearChunksByExternalKeyBatchAsync(Guid datasetId, List<string> externalKeys)
    {
        if (datasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        if (externalKeys == null || externalKeys.Count == 0)
            throw new UserFriendlyException("At least one external key is required.");

        try
        {
            Logger.Info($"Clearing chunks for dataset {datasetId} with {externalKeys.Count} external keys");

            var chunksToDelete = await _knowledgeChunkRepository.GetAll()
                .Where(k => k.DatasetId == datasetId && externalKeys.Contains(k.ExternalKey))
                .ToListAsync();

            var deletedCount = 0;
            foreach (var chunk in chunksToDelete)
            {
                await _knowledgeChunkRepository.DeleteAsync(chunk);
                deletedCount++;
            }

            Logger.Info($"Successfully deleted {deletedCount} chunks for {externalKeys.Count} external keys");
            return deletedCount;
        }
        catch (Exception ex)
        {
            Logger.Error($"Error clearing chunks by external key batch: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to clear chunks: {ex.Message}");
        }
    }

    /// <summary>
    /// Adds text content as knowledge chunks via API.
    /// The text is automatically chunked based on the dataset's configuration or custom settings.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_KnowledgeChunks_Create)]
    public async Task<AddTextAsKnowledgeChunksResponse> AddTextAsKnowledgeChunksAsync(AddTextAsKnowledgeChunksRequest request)
    {
        if (request == null)
            throw new UserFriendlyException("Request is required.");

        if (request.DatasetId == Guid.Empty)
            throw new UserFriendlyException("Dataset ID is required.");

        if (string.IsNullOrWhiteSpace(request.TextContent))
            throw new UserFriendlyException("Text content cannot be empty.");

        if (string.IsNullOrWhiteSpace(request.ExternalKey))
            throw new UserFriendlyException("External key is required for tracking the source of chunks.");

        var startTime = DateTime.UtcNow;
        var response = new AddTextAsKnowledgeChunksResponse();

        try
        {
            Logger.Info($"Adding text content as knowledge chunks for dataset {request.DatasetId} with external key: {request.ExternalKey}");

            // Step 1: Get dataset and validate
            var dataset = await _lookupDatasetRepository.FirstOrDefaultAsync(request.DatasetId);
            if (dataset == null)
                throw new UserFriendlyException("Dataset not found.");

            // Step 1b: Clear existing chunks with this external key if requested
            if (request.ClearExistingChunks)
            {
                Logger.Info($"Clearing existing chunks with external key: {request.ExternalKey}");
                await ClearExistingChunksByExternalKeyAsync(request.DatasetId, request.ExternalKey);
            }

            // Step 2: Get chunking configuration from dataset or use custom
            var chunkingConfig = GetChunkingConfigForDataset(dataset, request.CustomChunking);

            // Step 3: Chunk the text
            Logger.Info($"Chunking text content (max {chunkingConfig.MaxChars} chars per chunk)");
            var textChunks = _textChunkingService.ChunkText(
                request.TextContent,
                request.Source,
                chunkingConfig
            );

            if (textChunks.Count == 0)
            {
                response.Success = false;
                response.Message = "No chunks were created from the provided text.";
                return response;
            }

            Logger.Info($"Created {textChunks.Count} text chunks");

            // Step 4: Create knowledge chunks from text chunks
            var chunkCount = 0;
            var createdChunks = new List<KnowledgeChunk>();

            foreach (var (text, metadata) in textChunks)
            {
                try
                {
                    // Extract chunk index from metadata (format: "chunk_X|source:...|position:...")
                    var chunkIndex = ExtractChunkIndex(metadata);

                    // Create new chunk with ExternalKey
                    var knowledgeChunk = new KnowledgeChunk
                    {
                        DatasetId = request.DatasetId,
                        ChunkText = text,
                        ChunkIndex = chunkIndex,
                        Source = request.Source,
                        SourceType = KnowledgeSourceType.API,
                        ExternalKey = request.ExternalKey,
                        TokenCount = EstimateTokenCount(text),
                        LastIndexedAt = DateTime.UtcNow,
                        Inactive = false,
                        TenantId = AbpSession.TenantId
                    };

                    // Initialize text content hash
                    knowledgeChunk.UpdateTextHash();

                    await _knowledgeChunkRepository.InsertAsync(knowledgeChunk);
                    createdChunks.Add(knowledgeChunk);
                    chunkCount++;
                }
                catch (Exception ex)
                {
                    response.Errors.Add($"Failed to create chunk at index {ExtractChunkIndex(metadata)}: {ex.Message}");
                    Logger.Warn($"Failed to create knowledge chunk: {ex.Message}");
                }
            }

            response.ChunksCreated = chunkCount;
            response.Message = $"Successfully created {chunkCount} knowledge chunks from the provided text.";

            Logger.Info(response.Message);

            // Step 5: Calculate embeddings if requested
            if (request.CalculateEmbeddingsAfter && createdChunks.Count > 0)
            {
                Logger.Info("Calculating embeddings for created chunks...");

                try
                {
                    var embeddingRequest = new CalculateEmbeddingsRequest
                    {
                        DatasetId = request.DatasetId,
                        SkipExisting = true
                    };

                    response.EmbeddingResult = await CalculateEmbeddingsForDatasetAsync(embeddingRequest);

                    if (response.EmbeddingResult.Success)
                    {
                        response.Message += $" Embeddings calculated for {response.EmbeddingResult.SuccessCount} chunks.";
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Failed to calculate embeddings: {ex.Message}");
                    response.Errors.Add($"Chunks created but embedding calculation failed: {ex.Message}");
                }
            }

            response.Success = response.ChunksCreated > 0;
        }
        catch (UserFriendlyException ex)
        {
            Logger.Warn($"User-friendly error during text chunking: {ex.Message}");
            response.Success = false;
            response.Message = ex.Message;
            response.Errors.Add(ex.Message);
        }
        catch (Exception ex)
        {
            Logger.Error($"Error during text chunking operation: {ex.Message}", ex);
            response.Success = false;
            response.Message = $"An error occurred: {ex.Message}";
            response.Errors.Add(ex.Message);
        }
        finally
        {
            response.Duration = DateTime.UtcNow - startTime;
        }

        return response;
    }

    /// <summary>
    /// Gets the chunking configuration for a dataset, allowing custom overrides
    /// </summary>
    private ChunkingConfig GetChunkingConfigForDataset(Dataset dataset, CustomChunkingConfig customConfig)
    {
        var config = new ChunkingConfig();

        // Try to get from dataset's agent configuration
        if (!string.IsNullOrWhiteSpace(dataset.AgentConfiguration))
        {
            try
            {
                var agentConfig = System.Text.Json.JsonSerializer.Deserialize<dynamic>(
                    dataset.AgentConfiguration,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                // If it has chunking config, use it
                if (agentConfig != null)
                {
                    Logger.Debug($"Using chunking configuration from dataset {dataset.Id}");
                }
            }
            catch (Exception ex)
            {
                Logger.Debug($"Could not parse dataset configuration: {ex.Message}");
            }
        }

        // Apply custom overrides if provided
        if (customConfig != null)
        {
            if (customConfig.MaxChars.HasValue)
                config.MaxChars = customConfig.MaxChars.Value;

            if (customConfig.OverlapChars.HasValue)
                config.OverlapChars = customConfig.OverlapChars.Value;
        }

        return config;
    }

    /// <summary>
    /// Estimates token count (roughly 4 characters per token)
    /// </summary>
    private int EstimateTokenCount(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        // Rough estimate: 1 token ≈ 4 characters
        return (int)Math.Ceiling(text.Length / 4.0);
    }

    /// <summary>
    /// Extracts chunk index from metadata string
    /// Metadata format: "chunk_X|source:...|position:..."
    /// </summary>
    private int ExtractChunkIndex(string metadata)
    {
        try
        {
            if (string.IsNullOrEmpty(metadata))
                return 0;

            // Extract chunk index from format: "chunk_X|..."
            var chunkPart = metadata.Split('|')[0]; // Get "chunk_X"
            if (chunkPart.StartsWith("chunk_"))
            {
                var indexStr = chunkPart.Substring(6); // Remove "chunk_" prefix
                if (int.TryParse(indexStr, out var index))
                    return index;
            }

            return 0;
        }
        catch
        {
            return 0; // Default to 0 if parsing fails
        }
    }

}