namespace Business.Microservice.DTO
{
    public class ClienteCreateUpdateDTO
    {
        public int Id { get; set; }
        public string NombreCompleto { get; set; }
        public string Correo { get; set; }
        public string Telefono { get; set; }
        public string Direccion { get; set; }
        public string Documento { get; set; }
        public bool EsActivo { get; set; }
    }
}
