namespace University_Infrastructure.Options
{
    public class StorageOptions
    {
        public const string SectionName = "Storage";

        public string RootPath { get; init; } = "Uploads";
    }
}
