using System;
using System.Collections.Generic;

namespace Application.Features.SU.ContentCleanup.DTO;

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