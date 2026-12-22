#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props", "Directory.Build.props", "global.json", "./"]
COPY ["RSOUserMicroService/packages.lock.json", "RSOUserMicroService/"]
COPY ["RSO.Core/packages.lock.json", "RSO.Core/"]
COPY ["RSOUserMicroService/RSOUserMicroService.csproj", "RSOUserMicroService/"]
COPY ["RSO.Core/RSO.Core.csproj", "RSO.Core/"]
RUN dotnet restore "./RSOUserMicroService/RSOUserMicroService.csproj" --locked-mode
COPY . .
WORKDIR "/src/RSOUserMicroService"
RUN dotnet build "./RSOUserMicroService.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./RSOUserMicroService.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "RSOUserMicroService.dll"]
