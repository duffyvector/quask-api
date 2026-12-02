using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using vectorapp.Chat.Dtos;
using vectorapp.Dto;

using System.Collections.Generic;

namespace vectorapp.Chat;

public interface IKnowledgeChunksAppService : IApplicationService
{
    Task<PagedResultDto<GetKnowledgeChunkForViewDto>> GetAll(GetAllKnowledgeChunksInput input);

    Task<GetKnowledgeChunkForViewDto> GetKnowledgeChunkForView(EntityDto<int> input);

    Task<GetKnowledgeChunkForEditOutput> GetKnowledgeChunkForEdit(EntityDto input);

    Task<List<string>> GetKnowledgeChunkExcelColumnsToExcel();

    Task CreateOrEdit(CreateOrEditKnowledgeChunkDto input);

    Task Delete(EntityDto input);

    Task<FileDto> GetKnowledgeChunksToExcel(GetAllKnowledgeChunksForExcelInput input);

    Task<PagedResultDto<KnowledgeChunkDatasetLookupTableDto>> GetAllDatasetForLookupTable(Chat.Dtos.GetAllForLookupTableInput input);

    /// <summary>
    /// Calculates and saves embedding for a single knowledge chunk.
    /// </summary>
    Task<GetKnowledgeChunkForViewDto> CalculateEmbeddingAsync(EntityDto<int> input);

    /// <summary>
    /// Calculates embeddings for multiple knowledge chunks in a dataset.
    /// </summary>
    Task<CalculateEmbeddingsResponse> CalculateEmbeddingsForDatasetAsync(CalculateEmbeddingsRequest request);

    /// <summary>
    /// Finds knowledge chunks similar to the given search text using vector embeddings.
    /// API version that takes an input DTO.
    /// </summary>
    Task<List<KnowledgeChunkDto>> FindSimilarChunksAsync(FindSimilarChunksInput input);

    /// <summary>
    /// Adds text content as knowledge chunks via API.
    /// The text is automatically chunked based on the dataset's configuration.
    /// </summary>
    Task<AddTextAsKnowledgeChunksResponse> AddTextAsKnowledgeChunksAsync(AddTextAsKnowledgeChunksRequest request);
}
