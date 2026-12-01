namespace University_Infrastructure.Options
{
    public class AdminSeedOptions
    {
        public const string SectionName = "AdminSeed";

        public string FullName { get; init; } = "System Administrator";

        public string Email { get; init; } = string.Empty;

        public string Password { get; init; } = string.Empty;
    }
}
