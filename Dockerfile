# Etapa 1: Compilación
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar el csproj y restaurar dependencias
COPY ["CONMEBOL_Web.csproj", "./"]
RUN dotnet restore "CONMEBOL_Web.csproj"

# Copiar todo el código y publicar en Release
COPY . .
RUN dotnet publish "CONMEBOL_Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa 2: Ejecución
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# Render inyecta la variable PORT o usa 8080 por defecto
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "CONMEBOL_Web.dll"]