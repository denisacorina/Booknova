FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/Booknova.Api/Booknova.Api.csproj", "src/Booknova.Api/"]
COPY ["src/Booknova.Application/Booknova.Application.csproj", "src/Booknova.Application/"]
COPY ["src/Booknova.Domain/Booknova.Domain.csproj", "src/Booknova.Domain/"]
COPY ["src/Booknova.Infrastructure/Booknova.Infrastructure.csproj", "src/Booknova.Infrastructure/"]
COPY ["src/Booknova.SharedKernel/Booknova.SharedKernel.csproj", "src/Booknova.SharedKernel/"]
RUN dotnet restore "src/Booknova.Api/Booknova.Api.csproj"
COPY . .
WORKDIR "/src/src/Booknova.Api"
RUN dotnet build "Booknova.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Booknova.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Booknova.Api.dll"]
