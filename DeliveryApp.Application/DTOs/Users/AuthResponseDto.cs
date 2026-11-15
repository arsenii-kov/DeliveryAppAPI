namespace DeliveryApp.Application.DTOs.Users
{
    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public UserDto? User {  get; set; } 

    }
}
