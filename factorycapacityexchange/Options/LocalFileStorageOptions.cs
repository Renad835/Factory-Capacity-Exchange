namespace factorycapacityexchange.Options
{
    public sealed class LocalFileStorageOptions
    {
        public const string SectionName = "FileStorage";

        public string StoragePath { get; set; } = "App_Data/RequestFiles";

        public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
    }
}
