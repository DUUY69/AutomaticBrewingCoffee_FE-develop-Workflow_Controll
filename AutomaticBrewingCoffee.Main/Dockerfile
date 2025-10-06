# Use the official Microsoft ASP.NET Core runtime as a base image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# Thiết lập môi trường là Development
ENV ASPNETCORE_ENVIRONMENT=Development

# Use the official Microsoft .NET SDK as a build image
FROM mcr.microsoft.com/dotnet/sdk:8.0.404-alpine3.20-amd64 AS build
WORKDIR /src

COPY *.sln ./
COPY APIs ./APIs
COPY Domains ./Domains
COPY Repositories ./Repositories
COPY Services ./Services

# Restore dependencies
RUN dotnet restore "AutomaticBrewingCoffee.sln"

# Build the project
RUN dotnet build "APIs/APIs.csproj" -c Release

# Publish the project
RUN dotnet publish "APIs/APIs.csproj" -c Release --no-restore -o /app/publish

# Use the runtime image for the final stage
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

# Set the entry point for the container
ENTRYPOINT ["dotnet", "APIs.dll"]
