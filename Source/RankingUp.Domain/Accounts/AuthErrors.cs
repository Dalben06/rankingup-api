namespace RankingUp.Domain.Accounts
{
    /// <summary>Error codes of sign-in and of the token (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class AuthErrors
    {
        public const string EmailRequired = "auth.email_required";
        public const string PasswordRequired = "auth.password_required";
        public const string InvalidCredentials = "auth.invalid_credentials";
        public const string LockedOut = "auth.locked_out";
        public const string SignInRequired = "auth.sign_in_required";
    }
}
