using Azure.Storage.Blobs;
using Azure.Storage.Sas;

LoadDotEnv(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

// bind storage settings from appsettings.json
var storageSettings = builder.Configuration.GetSection("Storage").Get<itstepMediaStorageApp.StorageSettings>()
                      ?? new itstepMediaStorageApp.StorageSettings();

// register settings and BlobServiceClient
builder.Services.AddSingleton(storageSettings);
builder.Services.AddSingleton(sp => new BlobServiceClient(storageSettings.ConnectionString));
builder.Services.AddControllersWithViews();

var app = builder.Build();

app.UseStaticFiles();

app.MapControllerRoute(name: "default", pattern: "{controller=Media}/{action=Player}/{id?}");

var uploadBlobName = storageSettings.BlobName;
if (string.IsNullOrWhiteSpace(uploadBlobName) && !string.IsNullOrWhiteSpace(storageSettings.LocalFilePath))
{
    uploadBlobName = Path.GetFileName(storageSettings.LocalFilePath);
}

storageSettings.BlobName = uploadBlobName;

// startup: create container, upload local file if present, list blobs, print SAS URL
using (var scope = app.Services.CreateScope())
{
    var blobService = scope.ServiceProvider.GetRequiredService<BlobServiceClient>();
    var container = blobService.GetBlobContainerClient(storageSettings.ContainerName);
    await container.CreateIfNotExistsAsync();

    var localPath = storageSettings.LocalFilePath;
    if (!string.IsNullOrWhiteSpace(localPath) &&
        !string.IsNullOrWhiteSpace(uploadBlobName) &&
        File.Exists(localPath))
    {
        var blob = container.GetBlobClient(uploadBlobName);
        await blob.UploadAsync(localPath, overwrite: true);

        if (blob.CanGenerateSasUri)
        {
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = container.Name,
                BlobName = blob.Name,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(storageSettings.SasExpiresInMinutes)
            };
            sasBuilder.SetPermissions(BlobSasPermissions.Read);
            Console.WriteLine($"SAS URL: {blob.GenerateSasUri(sasBuilder)}");
        }
    }
    else
    {
        Console.WriteLine($"Upload skipped. File not found or blob name empty: {localPath}");
    }

    await foreach (var item in container.GetBlobsAsync())
    {
        Console.WriteLine($"Blob name: {item.Name} Blob Size: {item.Properties.ContentLength} bytes Blob Type: {item.Properties.BlobType}");
    }
}

app.Run();

static void LoadDotEnv(string path)
{
    if (!File.Exists(path))
    {
        return;
    }

    foreach (var rawLine in File.ReadAllLines(path))
    {
        var line = rawLine.Trim();
        if (line.Length == 0 || line.StartsWith('#'))
        {
            continue;
        }

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0)
        {
            continue;
        }

        var key = line[..separatorIndex].Trim();
        var value = line[(separatorIndex + 1)..].Trim().Trim('"');
        if (key.Length == 0)
        {
            continue;
        }

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}
