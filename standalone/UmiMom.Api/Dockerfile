FROM node:22-bookworm-slim AS ui-build
WORKDIR /src/portal/umi-mom-ui
COPY portal/umi-mom-ui/package.json ./
RUN npm install --no-audit --no-fund
COPY portal/umi-mom-ui/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /src
COPY standalone/UmiMom.Api/UmiMom.Api.csproj standalone/UmiMom.Api/
RUN dotnet restore standalone/UmiMom.Api/UmiMom.Api.csproj
COPY standalone/UmiMom.Api/ standalone/UmiMom.Api/
RUN dotnet publish standalone/UmiMom.Api/UmiMom.Api.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
ENV UMIMOM_DATA_DIR=/var/lib/umimom
COPY --from=api-build /app/publish/ ./
COPY --from=ui-build /src/portal/umi-mom-ui/dist/umi-mom/ ./wwwroot/
RUN mkdir -p /var/lib/umimom
VOLUME ["/var/lib/umimom"]
EXPOSE 8080
ENTRYPOINT ["dotnet", "UmiMom.Api.dll"]
