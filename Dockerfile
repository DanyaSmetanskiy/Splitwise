FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Splitwise.sln .
COPY Splitwise.Api/Splitwise.Api.csproj Splitwise.Api/
COPY Splitwise.BLL/Splitwise.BLL.csproj Splitwise.BLL/
COPY Splitwise.DAL/Splitwise.DAL.csproj Splitwise.DAL/
COPY Splitwise.Tests/Splitwise.Tests.csproj Splitwise.Tests/
RUN dotnet restore
COPY . .
RUN dotnet publish Splitwise.Api -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Splitwise.Api.dll"]
