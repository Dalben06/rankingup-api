namespace RankingUp.Domain.Accounts
{
    /// <summary>Error codes of sign-up and the account (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class AccountErrors
    {
        public const string NameRequired = "account.name_required";
        public const string NameTooLong = "account.name_too_long";
        public const string EmailRequired = "account.email_required";
        public const string EmailTooLong = "account.email_too_long";
        public const string EmailInvalid = "account.email_invalid";
        public const string EmailAlreadyUsed = "account.email_already_used";
        public const string PasswordRequired = "account.password_required";
        public const string PasswordTooShort = "account.password_too_short";
        public const string NotCreated = "account.not_created";
    }
}
