namespace OnGaki_Server.Contracts
{
    public record LoginRequest(string Email, string Password);

    public record RegisterUserRequest(string Email, string Phone, string Password, string Username, DateOnly Datebirth, string CountyLive);

}
