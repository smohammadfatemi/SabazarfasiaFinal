using System.Security.Cryptography;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class ControlledDocumentFileIntegrity
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] OleSignature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    public static bool TryResolveVerifiedFile(
        string storageRoot,
        int companyId,
        ControlledDocument document,
        out string fullPath)
    {
        fullPath = string.Empty;
        if (companyId <= 0 || document.CompanyId != companyId ||
            string.IsNullOrWhiteSpace(document.StoredFileName) ||
            Path.GetFileName(document.StoredFileName) != document.StoredFileName ||
            document.FileSize <= 0 || string.IsNullOrWhiteSpace(document.Sha256) ||
            document.Sha256.Length != 64)
            return false;

        byte[] expectedHash;
        try
        {
            expectedHash = Convert.FromHexString(document.Sha256);
        }
        catch (FormatException)
        {
            return false;
        }

        if (expectedHash.Length != 32)
            return false;

        string companyRoot;
        string candidate;
        try
        {
            companyRoot = Path.GetFullPath(Path.Combine(storageRoot, "ControlledDocuments", companyId.ToString()));
            candidate = Path.GetFullPath(Path.Combine(companyRoot, document.StoredFileName));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }

        if (!candidate.StartsWith(companyRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(candidate))
            return false;

        var info = new FileInfo(candidate);
        if (info.Length != document.FileSize)
            return false;

        try
        {
            using var stream = File.OpenRead(candidate);
            var actualHash = SHA256.HashData(stream);
            if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
                return false;
            stream.Position = 0;
            var header = new byte[8];
            var read = 0;
            while (read < header.Length)
            {
                var count = stream.Read(header, read, header.Length - read);
                if (count == 0) break;
                read += count;
            }
            if (!IsAllowedSignature(Path.GetExtension(document.OriginalFileName), header.AsSpan(0, read)))
                return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }

    public static bool IsAllowedSignature(string? extension, ReadOnlySpan<byte> header)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        switch (extension.ToLowerInvariant())
        {
            case ".pdf":
                return header.StartsWith(PdfSignature);
            case ".doc":
            case ".xls":
                return header.StartsWith(OleSignature);
            case ".docx":
            case ".xlsx":
            case ".odt":
            case ".ods":
                return header.Length >= 4 &&
                    header[0] == 0x50 && header[1] == 0x4B &&
                    ((header[2] == 0x03 && header[3] == 0x04) ||
                     (header[2] == 0x05 && header[3] == 0x06) ||
                     (header[2] == 0x07 && header[3] == 0x08));
            default:
                return false;
        }
    }

    public static string GetContentType(string? extension) =>
        extension?.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".odt" => "application/vnd.oasis.opendocument.text",
            ".ods" => "application/vnd.oasis.opendocument.spreadsheet",
            _ => "application/octet-stream"
        };
}
