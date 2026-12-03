
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY core/Alzheimer.Core/Alzheimer.Core.csproj core/Alzheimer.Core/
COPY server/Alzheimer.Server/Alzheimer.Server.csproj server/Alzheimer.Server/

RUN dotnet restore server/Alzheimer.Server/Alzheimer.Server.csproj

COPY core/Alzheimer.Core/ core/Alzheimer.Core/
COPY server/Alzheimer.Server/ server/Alzheimer.Server/

RUN dotnet publish server/Alzheimer.Server/Alzheimer.Server.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["sh", "-c", "exec dotnet Alzheimer.Server.dll --urls http://0.0.0.0:${PORT:-8080}"]
