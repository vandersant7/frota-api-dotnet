# Frota API — imagem multi-stage (.NET 10)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Api/FrotaApi.csproj Api/
RUN dotnet restore Api/FrotaApi.csproj
COPY Api/ Api/
RUN dotnet publish Api/FrotaApi.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
# Usuário não-root já existente nas imagens oficiais do .NET.
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Sem HEALTHCHECK na imagem: a imagem runtime não traz curl/wget e instalar
# pacote só para isso aumentaria a superfície. Quem orquestra (Compose/CI)
# consulta GET /health de fora do contêiner.
ENTRYPOINT ["dotnet", "FrotaApi.dll"]
