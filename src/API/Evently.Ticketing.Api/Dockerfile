# Every .NET host uses this recipe: the files in src/API/*/Dockerfile differ only in the name of the host, so Docker builds
# the "build" stage once and the five images share it. Change all of them together.
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
# One step on purpose: the packages live in a cache mount, so a later step could find it empty.
RUN --mount=type=cache,id=evently-nuget,target=/root/.nuget/packages \
    dotnet build src/API/Hosts.slnf -c Release \
    && for host in src/API/*/*.csproj; do \
         name=$(basename "$host" .csproj); \
         dotnet publish "$host" -c Release --no-build -o "/out/$name" -p:UseAppHost=false || exit 1; \
       done

FROM base AS final
COPY --from=build /out/Evently.Ticketing.Api .
ENTRYPOINT ["dotnet", "Evently.Ticketing.Api.dll"]
