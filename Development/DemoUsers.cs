namespace DatingWebAPI.Development
{
    public static class DemoUsers
    {
        public const string AlexIdentity = "demo-alex";
        public const string SamIdentity = "demo-sam";
        public const string JordanIdentity = "demo-jordan";

        public static readonly Guid AlexAccountId =
            Guid.Parse("20000000-0000-0000-0000-000000000001");

        public static readonly Guid SamAccountId =
            Guid.Parse("20000000-0000-0000-0000-000000000002");

        public static readonly Guid JordanAccountId =
            Guid.Parse("20000000-0000-0000-0000-000000000003");
    }
}
