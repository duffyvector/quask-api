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
using vectorapp.Chat;
using vectorapp.Chat.Dtos;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

using vectorapp.Storage.FileValidator;

namespace vectorapp.Web.Controllers;

[Authorize]
public class KnowledgeChunksController(

                ITempFileCacheManager tempFileCacheManager,

                IBinaryObjectManager binaryObjectManager,
                IBackgroundJobManager backgroundJobManager,

                    IFileValidatorManager fileValidatorManager,
                    IKnowledgeChunksAppService knowledgeChunksAppService
                )
             : ExcelImportControllerBase
                (binaryObjectManager, backgroundJobManager, fileValidatorManager)

{

    private readonly ITempFileCacheManager _tempFileCacheManager = tempFileCacheManager;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService = knowledgeChunksAppService;

    public override string ImportExcelPermission => AppPermissions.Pages_KnowledgeChunks_Create;

    public override async Task EnqueueExcelImportJobAsync(ImportFromExcelJobArgs args)
    {
        await BackgroundJobManager.EnqueueAsync<ImportKnowledgeChunksToExcelJob, ImportFromExcelJobArgs>(args);
    }

    /// <summary>
    /// Finds knowledge chunks similar to the given search text using vector embeddings.
    /// </summary>
    /// <param name="input">Search parameters including text, dataset ID, and options</param>
    /// <returns>List of similar knowledge chunks ranked by relevance</returns>
    [HttpPost]
    [Route("FindSimilarChunks")]
    public async Task<List<KnowledgeChunkDto>> FindSimilarChunks([FromBody] FindSimilarChunksInput input)
    {
        return await _knowledgeChunksAppService.FindSimilarChunksAsync(input);
    }

    /// <summary>
    /// Calculates embeddings for a single knowledge chunk.
    /// </summary>
    /// <param name="chunkId">The ID of the knowledge chunk</param>
    /// <returns>Updated knowledge chunk with embedding calculated</returns>
    [HttpPost]
    [Route("CalculateEmbedding/{chunkId}")]
    public async Task<GetKnowledgeChunkForViewDto> CalculateEmbedding(int chunkId)
    {
        return await _knowledgeChunksAppService.CalculateEmbeddingAsync(new Abp.Application.Services.Dto.EntityDto<int> { Id = chunkId });
    }

    /// <summary>
    /// Calculates embeddings for all knowledge chunks in a dataset.
    /// </summary>
    /// <param name="request">Request with dataset ID and options</param>
    /// <returns>Summary of embedding calculation results</returns>
    [HttpPost]
    [Route("CalculateEmbeddingsForDataset")]
    public async Task<CalculateEmbeddingsResponse> CalculateEmbeddingsForDataset([FromBody] CalculateEmbeddingsRequest request)
    {
        return await _knowledgeChunksAppService.CalculateEmbeddingsForDatasetAsync(request);
    }

    /// <summary>
    /// Adds text content as knowledge chunks via API.
    /// The text is automatically chunked based on the dataset's configuration.
    /// This endpoint supports large amounts of text which will be split into appropriate chunks.
    /// </summary>
    /// <param name="request">Request containing text content, dataset ID, and optional chunking overrides</param>
    /// <returns>Response with summary of chunks created and embedding calculation results</returns>
    [HttpPost]
    [Route("AddTextAsKnowledgeChunks")]
    public async Task<AddTextAsKnowledgeChunksResponse> AddTextAsKnowledgeChunks([FromBody] AddTextAsKnowledgeChunksRequest request)
    {
        return await _knowledgeChunksAppService.AddTextAsKnowledgeChunksAsync(request);
    }

}