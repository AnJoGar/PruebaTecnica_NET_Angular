
using AutoMapper;
using Business.Microservice.DTO;
using Business.Microservice.Modelos;

namespace Business.Microservice.Utilidades
{
    public class AutoMapperPerfil : Profile
    {


        public AutoMapperPerfil()
        {
            #region Cliente
            // Mapeo básico para lectura
            CreateMap<Cliente, ClienteDTO>()
                .ForMember(dest => dest.TotalPedidos, opt => opt.Ignore()); // Se calcula manualmente en el servicio

            // Mapeo para creación/edición
            CreateMap<ClienteCreateUpdateDTO, Cliente>()
                .ForMember(dest => dest.Pedidos, opt => opt.Ignore())
                .ForMember(dest => dest.FechaRegistro, opt => opt.Ignore());
            #endregion Cliente

            #region Pedido
            // Entidad -> DTO (Lectura)
            CreateMap<Pedido, PedidoDTO>()
                .ForMember(dest => dest.ClienteNombre,
                           opt => opt.MapFrom(src => src.Cliente != null ? src.Cliente.NombreCompleto : "N/A"))
                .ForMember(dest => dest.FechaPedidoStr,
                           opt => opt.MapFrom(src => src.FechaPedido.ToString("dd/MM/yyyy HH:mm")));

            // DTO (Creación/Edición) -> Entidad
            CreateMap<PedidoCreateUpdateDTO, Pedido>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Detalles, opt => opt.Ignore()) // Los detalles se manejan por separado en el servicio
                .ForMember(dest => dest.Cliente, opt => opt.Ignore());
            #endregion Pedido

            #region DetallePedido
            // Entidad -> DTO (Lectura)
            CreateMap<DetallePedido, DetallePedidoDTO>();

            // DTO -> Entidad (Creación)
            CreateMap<DetallePedidoDTO, DetallePedido>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Pedido, opt => opt.Ignore());
            #endregion DetallePedido








        }







    }
}
