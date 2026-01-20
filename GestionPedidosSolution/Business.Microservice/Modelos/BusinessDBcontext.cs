using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;

namespace Business.Microservice.Modelos
{
    public class BusinessDBcontext: DbContext
    {


        public BusinessDBcontext(DbContextOptions<BusinessDBcontext> options)
         : base(options)
        {
        }


        public virtual DbSet<Cliente> Clientes { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<DetallePedido> DetallesPedido { get; set; }


    }
}
