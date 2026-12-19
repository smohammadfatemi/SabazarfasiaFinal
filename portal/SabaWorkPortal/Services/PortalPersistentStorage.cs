namespace SabaWorkPortal.Services;

public static class PortalPersistentStorage
{
    public static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal");

    public static string ProfilePhotos => Path.Combine(Root, "ProfilePhotos");

    public static string MessageFiles => Path.Combine(Root, "MessageFiles");
}