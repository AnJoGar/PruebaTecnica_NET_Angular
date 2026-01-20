
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;

namespace Auth.Microservice.Modelos
{
    public class MicroservicioAuthDBcontext : DbContext
    {

        public MicroservicioAuthDBcontext(DbContextOptions<MicroservicioAuthDBcontext> options)
           : base(options)
        {
        }


        public DbSet<Usuario> Usuarios { get; set; }
        public virtual DbSet<Rol> Rol { get; set; } = null!;
        public virtual DbSet<MenuRol> MenuRols { get; set; } = null!;
        public virtual DbSet<Menu> Menus { get; set; } = null!;



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Rol>().HasData(
      new Rol { Id = 1, Descripcion = "Administrador", FechaRegistro = new DateTime(2025, 12, 12, 0, 0, 0, DateTimeKind.Utc) }

  );

            // 2. Seed Menus (App Móvil)
            modelBuilder.Entity<Menu>().HasData(
                new Menu { Id = 1, Nombre = "DashBoard", Icono = "dashboard", Url = "/pages/DashBoard" },
                new Menu { Id = 2, Nombre = "Cliente", Icono = "payments", Url = "/pages/Cliente" },
                new Menu { Id = 3, Nombre = "Pedido", Icono = "person", Url = "/pages/Pedido" }

            );
            modelBuilder.Entity<MenuRol>().HasData(
                // El Rol de Administrador (Id=1) puede ver el Dashboard (Id=1)
                new MenuRol { Id = 1, RolId = 1, MenuId = 1 },
                // El Rol de Administrador (Id=1) puede ver Cliente (Id=2)
                new MenuRol { Id = 2, RolId = 1, MenuId = 2 },
                // El Rol de Administrador (Id=1) puede ver Pedido (Id=3)
                new MenuRol { Id = 3, RolId = 1, MenuId = 3 }
            );

        }
    }

}
