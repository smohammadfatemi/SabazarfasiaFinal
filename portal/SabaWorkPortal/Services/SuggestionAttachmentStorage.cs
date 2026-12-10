using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;

namespace SabaWorkPortal.Services;

public sealed record StoredSuggestionAttachment(
    string StorageKey,
    string OriginalFileName,
    string ContentType,
    long Length,
    string Sha256);

public sealed class SuggestionAttachmentStorage
{
    public const long MaximumFileSize = 5 * 1024 * 1024;
    private readonly string _rootDirectory;

    public SuggestionAttachmentStorage(IConfiguration configuration)
        : this(configuration["Portal:SuggestionStoragePath"] ??
               Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                   "SabaWorkPortal", "Suggestions"))
    {
    }

    public SuggestionAttachmentStorage(string rootDirectory)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
            throw new ArgumentException("A storage root is required.", nameof(rootDirectory));
        _rootDirectory = Path.GetFullPath(rootDirectory);
    }

    public async Task<StoredSuggestionAttachment> SaveAsync(int companyId, IFormFile file, CancellationToken ct = default)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        ArgumentNullException.ThrowIfNull(file);
        if (file.Length is <= 0 or > MaximumFileSize)
            throw new InvalidDataException("Each evidence file must be between 1 byte and 5 MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".txt" => "text/plain; charset=utf-8",
            _ => throw new InvalidDataException("Allowed evidence formats are PDF, PNG, JPG and TXT.")
        };

        var companyDirectory = Path.Combine(_rootDirectory, companyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Directory.CreateDirectory(companyDirectory);
        EnsureNotReparsePoint(_rootDirectory);
        EnsureNotReparsePoint(companyDirectory);

        var storageKey = Guid.NewGuid().ToString("N");
        var destination = Path.Combine(companyDirectory, storageKey + ".bin");
        var temporary = Path.Combine(companyDirectory, storageKey + ".tmp");
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await file.CopyToAsync(output, ct);
                await output.FlushAsync(ct);
                if (output.Length is <= 0 or > MaximumFileSize)
                    throw new InvalidDataException("The uploaded evidence file exceeds the 5 MB limit.");
            }

            EnsureNotReparsePoint(temporary);
            await ValidateSignatureAsync(temporary, extension, ct);
            string hash;
            long length;
            await using (var input = new FileStream(temporary, FileMode.Open, FileAccess.Read, FileShare.Read,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                length = input.Length;
                hash = Convert.ToHexString(await SHA256.HashDataAsync(input, ct));
            }

            File.Move(temporary, destination, false);
            EnsureNotReparsePoint(destination);
            var originalName = Path.GetFileName(file.FileName);
            originalName = new string(originalName.Where(ch => !char.IsControl(ch)).ToArray()).Trim();
            if (string.IsNullOrWhiteSpace(originalName)) originalName = "evidence" + extension;
            if (originalName.Length > 255) originalName = originalName[..255];

            return new StoredSuggestionAttachment(storageKey, originalName, contentType, length, hash);
        }
        catch
        {
            if (File.Exists(temporary)) File.Delete(temporary);
            if (File.Exists(destination)) File.Delete(destination);
            throw;
        }
    }

    public async Task<FileStream> OpenReadAsync(int companyId, string storageKey, string expectedSha256, CancellationToken ct = default)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        ValidateStorageKey(storageKey);
        var companyDirectory = Path.Combine(_rootDirectory, companyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var path = Path.Combine(companyDirectory, storageKey + ".bin");
        EnsureNotReparsePoint(_rootDirectory);
        EnsureNotReparsePoint(companyDirectory);
        EnsureNotReparsePoint(path);
        if (!File.Exists(path)) throw new FileNotFoundException("Evidence file not found.");

        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        try
        {
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
            if (!CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(actualHash), Convert.FromHexString(expectedSha256)))
                throw new IOException("Evidence file integrity validation failed.");
            stream.Position = 0;
            return stream;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    public Task DeleteAsync(int companyId, string storageKey)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        ValidateStorageKey(storageKey);
        var companyDirectory = Path.Combine(_rootDirectory, companyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var path = Path.Combine(companyDirectory, storageKey + ".bin");
        EnsureNotReparsePoint(_rootDirectory);
        EnsureNotReparsePoint(companyDirectory);
        EnsureNotReparsePoint(path);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private static async Task ValidateSignatureAsync(string path, string extension, CancellationToken ct)
    {
        var buffer = new byte[8];
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var read = await stream.ReadAsync(buffer, ct);
        var valid = extension switch
        {
            ".pdf" => read >= 5 && buffer.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            ".png" => read >= 8 && buffer.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".jpg" or ".jpeg" => read >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            ".txt" => !buffer.AsSpan(0, read).Contains((byte)0),
            _ => false
        };
        if (!valid) throw new InvalidDataException("The file content does not match its allowed extension.");
    }

    private static void ValidateStorageKey(string storageKey)
    {
        if (storageKey is null || storageKey.Length != 32 || storageKey.Any(ch => !Uri.IsHexDigit(ch)))
            throw new InvalidDataException("Invalid evidence storage key.");
    }

    private static void EnsureNotReparsePoint(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Suggestion evidence storage cannot contain symbolic links or reparse points.");
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }
}
