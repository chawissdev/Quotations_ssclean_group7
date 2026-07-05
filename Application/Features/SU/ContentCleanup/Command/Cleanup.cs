using Application.Behaviors;
using Application.Features.SU.ContentCleanup.DTO;
using Application.Interfaces;
using Domain.Entities.SU;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.SU.ContentCleanup.Command;

public class Cleanup
{
    public class Command : ICommand<ContentCleanupResult>
    {
        public int OlderThanHours { get; set; } = 24;
        public bool DryRun { get; set; } = true;
    }

    public class Handler : IRequestHandler<Command, ContentCleanupResult>
    {
        private readonly ICleanDbContext _context;
        private readonly IContentStorageService _storage;

        public Handler(ICleanDbContext context, IContentStorageService storage)
        {
            _context = context;
            _storage = storage;
        }

        public async Task<ContentCleanupResult> Handle(Command request, CancellationToken cancellationToken)
        {
            var olderThanHours = request.OlderThanHours < 1 ? 24 : request.OlderThanHours;
            var references = await GetConfiguredContentReferences(cancellationToken);
            var result = new ContentCleanupResult
            {
                DryRun = request.DryRun,
                OlderThanHours = olderThanHours,
                ReferencesConfigured = references.Count
            };

            if (references.Count == 0)
            {
                result.Message = "message.QODT01024";
                return result;
            }

            var cutoff = DateTime.Now.AddHours(-olderThanHours);
            var candidates = await _context.Set<Domain.Entities.SU.Content>()
                .Where(x => x.CreatedDate != null && x.CreatedDate < cutoff)
                .OrderBy(x => x.CreatedDate)
                .ToListAsync(cancellationToken);

            result.Scanned = candidates.Count;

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

                if (request.DryRun)
                {
                    result.WouldDelete++;
                    continue;
                }

                var deletedFromStorage = await _storage.DeleteAsync(item.ObjectPath, cancellationToken);
                if (!deletedFromStorage)
                {
                    item.Error = "message.QODT01017";
                    result.Failed++;
                    continue;
                }

                _context.Set<Domain.Entities.SU.Content>().Remove(content);
                item.Deleted = true;
                result.Deleted++;
            }

            if (!request.DryRun && result.Deleted > 0)
                await _context.SaveChangesAsync(cancellationToken);

            return result;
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

        private static string BuildObjectPath(Domain.Entities.SU.Content content)
        {
            if (string.IsNullOrWhiteSpace(content.Container)) return content.Path;
            if (content.Path.StartsWith(content.Container + "/", StringComparison.OrdinalIgnoreCase)) return content.Path;
            return $"{content.Container}/{content.Path}";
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
    }
}