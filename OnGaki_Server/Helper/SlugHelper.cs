using System.Text.RegularExpressions;

namespace OnGaki_Server.Checker;

public static class SlugHelper
{
    public static bool CheckSug(string input)
    {
        // Проверка на null или пустую строку (при необходимости)
        if (string.IsNullOrEmpty(input)) return false;

        // Регулярное выражение от начала (^) до конца ($) строки
        return !Regex.IsMatch(input, @"^[a-zA-Z0-9_-]+$");
    }
}