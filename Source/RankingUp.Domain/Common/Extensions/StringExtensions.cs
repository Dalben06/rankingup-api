namespace RankingUp.Domain.Common.Extensions
{
    public static class StringExtensions
    {
        public static string OnlyNumbers(this string value)
        {
            if (string.IsNullOrEmpty(value) || value?.Length <= 0)
                return value;

            var regex = new System.Text.RegularExpressions.Regex("[^0-9a-zA-Z]+");
            value = regex.Replace(value ?? "", "");
            return value;
        }
    }
}
