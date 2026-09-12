namespace OnGaki_Server.Helper
{
    public class Result<T>
    {
        public bool IsSuccess { get; init; }
        public T? Value { get; init; }
        public int? CodeError { get; init; }
        public string? Message { get; init; }

        public static Result<T> Success(T value)
            => new()
            {
                IsSuccess = true,
                Value = value
            };

        public static Result<T> Failure(int codeError, string message)
            => new()
            {
                IsSuccess = false,
                CodeError = codeError,
                Message = message
            };
    }
}
