namespace ClaimsWorkbench.Api.Services;

/// <summary>"Documents" section of appsettings.json: upload limits and storage location.</summary>
public class DocumentOptions
{
    public const string Section = "Documents";

    /// <summary>Folder for uploaded files. Relative paths are resolved against the API's content root.</summary>
    public string StoragePath { get; set; } = "uploads";

    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;   // 10 MB

    public string[] AllowedExtensions { get; set; } = [".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx", ".txt"];
}
