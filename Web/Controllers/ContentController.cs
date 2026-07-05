using Application.Exceptions;
using Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ContentCleanup = Application.Features.SU.ContentCleanup.Command.Cleanup;
using ContentCleanupResult = Application.Features.SU.ContentCleanup.DTO.ContentCleanupResult;
using ContentEntity = Domain.Entities.SU.Content;

namespace Web.Controllers;

public class ContentController : BaseController
{
    private readonly ICleanDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public ContentController(ICleanDbContext context, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<ActionResult<ContentEntity>> Get([FromQuery] long id, CancellationToken cancellationToken)
    {
        var content = await _context.Set<ContentEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (content == null)
            throw new RestException(HttpStatusCode.NotFound, true, "message.STD00010");

        return Ok(content);
    }

    [HttpPost]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<ContentEntity>> Upload([FromForm] IFormFile file, [FromForm] string type, [FromForm] string category, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            throw new RestException(HttpStatusCode.BadRequest, "message.STD00010");

        var supabaseUrl = GetRequiredSetting("Supabase:Url", "SUPABASE_URL").TrimEnd('/');
        var secretKey = GetRequiredSetting("Supabase:SecretKey", "SUPABASE_SECRET_KEY");
        var bucket = GetRequiredSetting("Supabase:Storage:Bucket", "SUPABASE_BUCKET");

        var container = NormalizeSegment(category, "default");
        var extension = Path.GetExtension(file.FileName);
        var safeName = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FileName));
        var objectName = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}_{safeName}{extension}";
        var objectPath = $"{container}/{objectName}";

        await UploadToSupabase(supabaseUrl, secretKey, bucket, objectPath, file, cancellationToken);

        var content = new ContentEntity
        {
            Name = file.FileName,
            Path = objectName,
            Reference = false,
            ValidatePath = true,
            Container = container,
            Size = checked((int)file.Length)
        };

        await _context.Set<ContentEntity>().AddAsync(content, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(content);
    }

    [HttpPost("cleanup")]
    public async Task<ActionResult<ContentCleanupResult>> Cleanup([FromQuery] int olderThanHours = 24, [FromQuery] bool dryRun = true)
        => Ok(await Mediator.Send(new ContentCleanup.Command { OlderThanHours = olderThanHours, DryRun = dryRun }));

    private async Task UploadToSupabase(string supabaseUrl, string secretKey, string bucket, string objectPath, IFormFile file, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        using var stream = file.OpenReadStream();
        using var content = new StreamContent(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);

        var requestUrl = $"{supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(bucket)}/{Uri.EscapeDataString(objectPath).Replace("%2F", "/")}";
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
        {
            Content = content
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Headers.TryAddWithoutValidation("apikey", secretKey);
        request.Headers.TryAddWithoutValidation("x-upsert", "false");

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01016", string.IsNullOrWhiteSpace(detail) ? "Supabase storage upload failed." : detail);
        }
    }

    private string GetRequiredSetting(string configurationKey, string environmentKey)
    {
        var value = _configuration[configurationKey];
        if (string.IsNullOrWhiteSpace(value)) value = Environment.GetEnvironmentVariable(environmentKey);
        if (string.IsNullOrWhiteSpace(value))
            throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01018", configurationKey);
        return value;
    }

    private static string NormalizeSegment(string value, string fallback)
    {
        var segment = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToLowerInvariant();
        segment = Regex.Replace(segment, @"[^a-z0-9_-]", "-");
        return string.IsNullOrWhiteSpace(segment) ? fallback : segment;
    }

    private static string SanitizeFileName(string value)
    {
        var name = Regex.Replace(value, @"[^A-Za-z0-9._-]", "-");
        name = Regex.Replace(name, @"-+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(name) ? "file" : name;
    }
}