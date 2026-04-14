namespace itstepMediaStorageApp
{
    public class StorageSettings
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string ContainerName { get; set; } = string.Empty; 
        public string BlobName { get; set; } = string.Empty; 
        public string LocalFilePath { get; set; } = string.Empty; 
        public int SasExpiresInMinutes { get; set; } = 0;
    }
}
