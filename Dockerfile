# ─── Build stage ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy only the csproj first so Docker can cache the restore layer —
# subsequent builds skip restore entirely unless dependencies change.
COPY ["src/LoadSheddingApi/LoadSheddingApi.csproj", "src/LoadSheddingApi/"]
RUN dotnet restore "src/LoadSheddingApi/LoadSheddingApi.csproj"

# Now copy everything else and publish.
COPY . .
WORKDIR /src/src/LoadSheddingApi
RUN dotnet publish -c Release -o /app/publish --no-restore

# ─── Runtime stage ───────────────────────────────────────────
# aspnet (not sdk) image — much smaller, no build tools needed at runtime.
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "LoadSheddingApi.dll"]
