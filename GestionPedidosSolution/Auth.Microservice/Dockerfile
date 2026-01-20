
# Consulte https://aka.ms/customizecontainer para aprender a personalizar su contenedor de depuración y cómo Visual Studio usa este Dockerfile para compilar sus imágenes para una depuración más rápida.

# Esta fase se usa cuando se ejecuta desde VS en modo rápido (valor predeterminado para la configuración de depuración)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# Esta fase se usa para compilar el proyecto de servicio
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release

# Recibimos la clave para que los tests no fallen
ARG JWT_SECRET
ENV JwtSettings__Secret=$JWT_SECRET

WORKDIR /src
COPY ["Auth.Microservice/Auth.Microservice.csproj", "Auth.Microservice/"]
RUN dotnet restore "./Auth.Microservice/Auth.Microservice.csproj"
COPY . .
WORKDIR "/src/Auth.Microservice"
RUN dotnet build "./Auth.Microservice.csproj" -c $BUILD_CONFIGURATION -o /app/build

#RUN dotnet test "Microservices.Integration.Test/Microservices.Integration.Test.csproj" --no-build

# Esta fase se usa para publicar el proyecto de servicio que se copiará en la fase final.
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Auth.Microservice.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Esta fase se usa en producción o cuando se ejecuta desde VS en modo normal (valor predeterminado cuando no se usa la configuración de depuración)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Auth.Microservice.dll"]





