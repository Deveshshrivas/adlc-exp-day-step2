FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY OuterloopLabApi.sln ./
COPY OuterloopLabApi/OuterloopLabApi.csproj OuterloopLabApi/
COPY Tests/Tests.csproj Tests/
RUN dotnet restore OuterloopLabApi.sln

COPY OuterloopLabApi/ OuterloopLabApi/
COPY Tests/ Tests/
RUN dotnet build OuterloopLabApi.sln -c Release --no-restore
RUN dotnet publish OuterloopLabApi/OuterloopLabApi.csproj -c Release --no-build -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 3000
ENTRYPOINT ["dotnet", "OuterloopLabApi.dll"]
