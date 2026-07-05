using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.SU;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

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
    public async Task<ActionResult<Content>> Get([FromQuery] long id, CancellationToken cancellationToken)
    {
        var content = await _context.Set<Content>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (content == null)
            throw new RestException(HttpStatusCode.NotFound, true, "message.STD00010");

        return Ok(content);
    }

    [HttpPost]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<Content>> Upload([FromForm] IFormFile file, [FromForm] string type, [FromForm] string category, CancellationToken cancellationToken)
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

        var content = new Content
        {
            Name = file.FileName,
            Path = objectName,
            Reference = false,
            ValidatePath = true,
            Container = container,
            Size = checked((int)file.Length)
        };

        await _context.Set<Content>().AddAsync(content, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(content);
    }

    [HttpPost("cleanup")]
    public async Task<ActionResult<ContentCleanupResult>> Cleanup([FromQuery] int olderThanHours = 24, [FromQuery] bool dryRun = true, CancellationToken cancellationToken = default)
    {
        if (olderThanHours < 1) olderThanHours = 24;

        var references = await GetConfiguredContentReferences(cancellationToken);
        var result = new ContentCleanupResult
        {
            DryRun = dryRun,
            OlderThanHours = olderThanHours,
            ReferencesConfigured = references.Count
        };

        if (references.Count == 0)
        {
            result.Message = "No su_content_reference setup found. Cleanup skipped.";
            return Ok(result);
        }

        var cutoff = DateTime.Now.AddHours(-olderThanHours);
        var candidates = await _context.Set<Content>()
            .Where(x => x.CreatedDate != null && x.CreatedDate < cutoff)
            .OrderBy(x => x.CreatedDate)
            .ToListAsync(cancellationToken);

        result.Scanned = candidates.Count;

        var supabaseUrl = GetRequiredSetting("Supabase:Url", "SUPABASE_URL").TrimEnd('/');
        var secretKey = GetRequiredSetting("Supabase:SecretKey", "SUPABASE_SECRET_KEY");
        var bucket = GetRequiredSetting("Supabase:Storage:Bucket", "SUPABASE_BUCKET");

        foreach (var content in candidates)
        {
            if (await IsContentReferenced(content.Id, references, cancellationToken))
            {
                result.SkippedReferenced++;
                continue;
            }

            var item = new ContentCleanupItem
            {
                Id = content.Id,
                Name = content.Name,
                Container = content.Container,
                Path = content.Path,
                CreatedDate = content.CreatedDate,
                ObjectPath = BuildObjectPath(content)
            };
            result.Items.Add(item);

            if (dryRun)
            {
                result.WouldDelete++;
                continue;
            }

            var deletedFromStorage = await DeleteFromSupabase(supabaseUrl, secretKey, bucket, item.ObjectPath, cancellationToken);
            if (!deletedFromStorage)
            {
                item.Error = "message.QODT01017";
                result.Failed++;
                continue;
            }

            _context.Set<Content>().Remove(content);
            item.Deleted = true;
            result.Deleted++;
        }

        if (!dryRun && result.Deleted > 0)
            await _context.SaveChangesAsync(cancellationToken);

        return Ok(result);
    }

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

    private async Task<bool> DeleteFromSupabase(string supabaseUrl, string secretKey, string bucket, string objectPath, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        var requestUrl = $"{supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(bucket)}/{Uri.EscapeDataString(objectPath).Replace("%2F", "/")}";
        using var request = new HttpRequestMessage(HttpMethod.Delete, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        request.Headers.TryAddWithoutValidation("apikey", secretKey);

        using var response = await client.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound;
    }

    private async Task<List<ResolvedContentReference>> GetConfiguredContentReferences(CancellationToken cancellationToken)
    {
        var setups = (await _context.QueryAsync<ContentReferenceSetup>(@"
            select table_name ""TableName"", column_name ""ColumnName""
            from su.su_content_reference", new { }, cancellationToken)).ToList();

        var references = new List<ResolvedContentReference>();
        foreach (var setup in setups)
        {
            if (!IsSafeIdentifier(setup.TableName) || !IsSafeIdentifier(setup.ColumnName)) continue;

            var resolved = await _context.QueryFirstOrDefaultAsync<ResolvedContentReference>(@"
                select table_schema ""SchemaName"", table_name ""TableName"", column_name ""ColumnName""
                from information_schema.columns
                where lower(table_name) = lower(@TableName)
                  and lower(column_name) = lower(@ColumnName)
                  and table_schema not in ('pg_catalog', 'information_schema')
                order by case when lower(table_schema) = lower(split_part(@TableName, '_', 1)) then 0 else 1 end
                limit 1", new { setup.TableName, setup.ColumnName }, cancellationToken);

            if (resolved != null && IsSafeIdentifier(resolved.SchemaName) && IsSafeIdentifier(resolved.TableName) && IsSafeIdentifier(resolved.ColumnName))
                references.Add(resolved);
        }

        return references;
    }

    private async Task<bool> IsContentReferenced(long contentId, List<ResolvedContentReference> references, CancellationToken cancellationToken)
    {
        foreach (var reference in references)
        {
            var sql = $@"select exists (
                select 1
                from {QuoteIdentifier(reference.SchemaName)}.{QuoteIdentifier(reference.TableName)}
                where {QuoteIdentifier(reference.ColumnName)} = @ContentId
            )";

            if (await _context.ExecuteScalarAsync<bool>(sql, new { ContentId = contentId }, cancellationToken))
                return true;
        }

        return false;
    }

    private string GetRequiredSetting(string configurationKey, string environmentKey)
    {
        var value = _configuration[configurationKey];
        if (string.IsNullOrWhiteSpace(value)) value = Environment.GetEnvironmentVariable(environmentKey);
        if (string.IsNullOrWhiteSpace(value))
            throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01018", configurationKey);
        return value;
    }

    private static string BuildObjectPath(Content content)
    {
        if (string.IsNullOrWhiteSpace(content.Container)) return content.Path;
        if (content.Path.StartsWith(content.Container + "/", StringComparison.OrdinalIgnoreCase)) return content.Path;
        return $"{content.Container}/{content.Path}";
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

    private static bool IsSafeIdentifier(string value)
        => !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value, @"^[A-Za-z_][A-Za-z0-9_]*$");

    private static string QuoteIdentifier(string value)
        => "\"" + value.Replace("\"", "\"\"") + "\"";

    private class ContentReferenceSetup
    {
        public string TableName { get; set; }
        public string ColumnName { get; set; }
    }

    private class ResolvedContentReference
    {
        public string SchemaName { get; set; }
        public string TableName { get; set; }
        public string ColumnName { get; set; }
    }

    public class ContentCleanupResult
    {
        public bool DryRun { get; set; }
        public int OlderThanHours { get; set; }
        public int ReferencesConfigured { get; set; }
        public int Scanned { get; set; }
        public int WouldDelete { get; set; }
        public int Deleted { get; set; }
        public int Failed { get; set; }
        public int SkippedReferenced { get; set; }
        public string Message { get; set; }
        public List<ContentCleanupItem> Items { get; set; } = new();
    }

    public class ContentCleanupItem
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string Container { get; set; }
        public string Path { get; set; }
        public string ObjectPath { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool Deleted { get; set; }
        public string Error { get; set; }
    }
}