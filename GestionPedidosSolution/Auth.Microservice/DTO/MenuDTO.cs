using Auth.Microservice.DTO;

namespace Auth.Microservice.DTO
{
    public class MenuDTO
    {

        public int Id { get; set; }
        public string? Nombre { get; set; }
        public string? Icono { get; set; }
        public string? Url { get; set; }
    }
}
