using System;
using Microsoft.AspNetCore.Mvc;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;

namespace itstepMediaStorageApp.Controllers
{
    public class MediaController : Controller
    {
        private readonly BlobServiceClient _serviceClient;
        private readonly StorageSettings _settings;

        public MediaController(BlobServiceClient serviceClient, StorageSettings settings)
        {
            _serviceClient = serviceClient;
            _settings = settings;
        }

        // GET /Media/Player
        public IActionResult Player()
        {
            var containerName = _settings.ContainerName;
            var blobName = _settings.BlobName;
            if (string.IsNullOrWhiteSpace(blobName))
                return StatusCode(500, "BlobName is empty in appsettings.");

            var containerClient = _serviceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);
            if (!blobClient.CanGenerateSasUri)
                return StatusCode(500, "Cannot generate SAS URI from current BlobClient.");

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = containerName,
                BlobName = blobName,
                Resource = "b",
                StartsOn = DateTimeOffset.UtcNow.AddMinutes(-5),
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(_settings.SasExpiresInMinutes)
            };
            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            ViewBag.Url = blobClient.GenerateSasUri(sasBuilder).ToString();
            ViewBag.ExpiresOn = sasBuilder.ExpiresOn;

            return View();
        }
    }
}
