# ---- faza 1: build ----
# Koristimo .NET 10 SDK sliku, pa nitko ne mora imati .NET instaliran na posluzitelju.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /izvor

# Prvo samo projektne datoteke, da se restore cachea dok se mijenja samo kod.
COPY global.json ./
COPY src/StudentHub.Web/StudentHub.Web.csproj src/StudentHub.Web/
RUN dotnet restore src/StudentHub.Web/StudentHub.Web.csproj

# Pa ostatak koda.
COPY src/ src/
RUN dotnet publish src/StudentHub.Web/StudentHub.Web.csproj -c Release -o /aplikacija

# ---- faza 2: pokretanje ----
# Runtime slika je puno manja od SDK slike: nema prevoditelja, samo ono sto treba za rad.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /aplikacija ./

# Baza i uploadane datoteke moraju lezati na mjestu na koje aplikacija smije pisati,
# bez obzira pokrece li posluzitelj kontejner kao root ili kao obicnog korisnika.
# Mapa /podaci je ujedno mjesto na koje bi se kasnije prikvacio trajni disk.
RUN mkdir -p /podaci /app/wwwroot/profilne-slike && chmod 777 /podaci \
    && chmod -R a+rwX /app/wwwroot/materijali /app/wwwroot/profilne-slike

# Baza ide izvan /app, da je ne pregazi novi deploy.
ENV ConnectionStrings__Default="Data Source=/podaci/studenthub.db"

# Render (i vecina slicnih servisa) zada port kroz varijablu PORT.
# Program.cs ga procita; ovo je samo zadana vrijednost ako varijable nema.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "StudentHub.Web.dll"]
