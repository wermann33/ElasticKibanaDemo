using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Nodes;
using ElasticKibanaDemo.Models;
using Microsoft.AspNetCore.Mvc;

namespace ElasticKibanaDemo.Controller;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController(ElasticsearchClient client) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddDocument([FromBody] Document? document)
    {
        if (document == null || string.IsNullOrWhiteSpace(document.Content))
        {
            return BadRequest(new { message = "Document cannot be null or empty" });
        }

        var indexResponse = await client.IndexAsync(document, i => i.Index("documents"));
        if (indexResponse.IsValidResponse)
        {
            return Ok(new { message = "Document indexed successfully" });
        }
        return StatusCode(500, new { message = "Failed to index document", details = indexResponse.DebugInformation });
    }

    // Wildcard-Search (QueryString)
    [HttpPost("search/querystring")]
    public async Task<IActionResult> SearchByQueryString([FromBody] string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return BadRequest(new { message = "Search term cannot be empty" });
        }

        var response = await client.SearchAsync<Document>(s => s
            .Index("documents")
            .Query(q => q.QueryString(qs => qs.Query($"*{searchTerm}*"))));

        return HandleSearchResponse(response);
    }

    // Fuzzy-Search with Match(Normalisation)
    [HttpPost("search/fuzzy")]
    public async Task<IActionResult> SearchByFuzzy([FromBody] string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return BadRequest(new { message = "Search term cannot be empty" });
        }

        var response = await client.SearchAsync<Document>(s => s
            .Index("documents")
            .Query(q => q.Match(m => m
                .Field(f => f.Content)
                .Query(searchTerm)
                .Fuzziness(new Fuzziness(2)))));

        return HandleSearchResponse(response);
    }

    private IActionResult HandleSearchResponse(SearchResponse<Document> response)
    {
        if (response.IsValidResponse)
        {
            if (response.Documents.Any())
            {
                return Ok(response.Documents);
            }
            return NotFound(new { message = "No documents found matching the search term." });
        }

        return StatusCode(500, new { message = "Failed to search documents", details = response.DebugInformation });
    }
}
