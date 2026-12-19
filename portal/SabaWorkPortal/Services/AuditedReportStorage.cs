namespace SabaWorkPortal.Services;

// Persistent storage root for original audited statements and their extraction sidecars.
public static class AuditedReportStorage
{
    public static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "AuditedReports");
}
