namespace SmartCodeReviewer.Shared;

public class ReviewRequest
{
    public string CodeSnippet { get; set; } = string.Empty;
    public string Language { get; set; } = "csharp";
    public string GitHubRepoUrl { get; set; } = string.Empty;
}

public class LineFeedback
{
    public int LineNumber { get; set; }
    public string ImpactType { get; set; } = "Info"; // Info, Warning, Critical
    public string Message { get; set; } = string.Empty;
}

public class ReviewResult
{
    public string OverallAssessment { get; set; } = string.Empty;
    public List<LineFeedback> LineComments { get; set; } = new();
    public List<string> PerformanceOptimizations { get; set; } = new();
    public List<string> SecurityVulnerabilities { get; set; } = new();
}
