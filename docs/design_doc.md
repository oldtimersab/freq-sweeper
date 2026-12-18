# Arkitektur

## Backend

Backend är ett webb API som även hostar nedladdning av frontend som är en
*Single-Page Application* (SPA).

API:et tar emot requests från olika användares frontend-instanser via
HTTP-endpoints skyddade med autentisering och auktorisering beroende på
användartyp.

API:et hanterar all kommunikation med instrument via olika protokoll beroende på
instrument (SCPI för RTB22 Oscilloskop), som i sin tur vidareförmedlar
informationen till en specifik användares frontend-instans i form av JSON.

Backend har skriv och läs åtkomst till en databas där den lagrar följande
tabeller:
- Användare
- Instrumentkonfigurationer som innefattar följande:
  - Ett ID som är unikt för ett specifikt instrument (MAC address eller annat)
  - Typ av instrument (RTB22 eller annat)
  - Anslutningsmetod till instrumentet (USB/Ethernet)
  - Anslutningsuppgifter (USB port/IP address & inloggning)
- Mätresultat för respektive instrument kopplat till viss användare

### Användare

Följande nivåer av användartyper existerar, i sjunkande ordning av behörighet:
1. Administrator
   - Kan skapa och redigera instrumentkonfigurationer
   - Åtkomst att läsa och radera mätresultat för alla studentanvändare
   - Kan stänga av studentanvändare
   - Allt som en studentanvändare kan
2. Student
   - Kan upprätta en session till någon av instrumentkonfigurationerna
     specifierade av administrator
   - Kan utföra operationer via en session, t.ex. frekvenssvep för RTB22
   - Kan läsa och radera sina egna mätresultat

### Instrumentstatus & sessionshantering

Backend håller koll på vilka instrument som är online och vilka som är i
användning via en session för en specifik användare. Backend ser till så att
endast en användare kan ha en öppen session mot ett visst instrument åt gången.
Samma användare kan dock ha sessioner mot flera instrument samtidigt.

**Endast helautomatiska sessioner existerar, t.ex. Frekvenssvep, där en
användare skickar en request via frontend att utföra ett frekvenssvep på ett
visst oscilloskop som är online och inte i användning. Backend upprättar då en
session till det oscilloskopet för den användaren och följer ett skript som
skickar fördefinierade kommandon till oscilloskopet som utför frekvenssvepet.
När skriptet är klart avslutas sessionen och instrumentet blir tillgängligt
igen.**

Under en pågående session loggas vilken användare som utför den sessionen och
hur långt den har kommit, t.ex. i form av antal skickade kommandon delat med
totalt antal kommandon som skriptet ska skicka, vilket gör det möjligt att visa
följande meddelande för ett specifikt instrument för samtliga användare:

> \<username> is performing frequency sweep on \<instrument>, 74 % done.

#### Uppdatering via polling eller i realtid

En fråga som uppstår är hur användarna ska notifieras om statusförändringar för
instrumenten. Den enklaste lösningen är genom att användarnas frontend instanser
skickar kontinuerliga GET request till backend, antingen automatiskt efter en
timer eller genom att användaren uppdaterar webbsidan manuellt (F5). Detta
behöver endast ske för användare som befinner sig på sidor av appen relevanta
för uppdateringar.

En mer avancerad metod är realtidsuppdateringar via ramverk såsom SignalR, som
innebär att backend håller koll på alla aktiva frontend klienter och är den som
tar initiativ att skicka uppdateringar till dem. Elias har dock ingen erfarenhet
av detta.

## Frontend

Frontend är en *Single-Page Application* (SPA) som använder ett ramverk såsom
.NET Blazor WASM eller Javascript React. SPA:n laddas ner till en användares
webbläsarflik vid initial navigering till backend URL.

När användaren navigerar runt i SPA:n, t.ex. klickar på knappen "Instrument",
ritas sidan om lokalt för att visa alla konfigurerade instrument, i samband med
att en GET request skickas till en backend endpoint som returnerar JSON för alla
instrumentkonfigurationer. Utifrån denna JSON ritar SPA:n sedan upp en
lista/rutnät på den nya sidan för varje instrument som användaren sedan kan
interagera med.

Frontend består av följande sidor:

- **Inloggning:** Alla sidor omdirigerar till denna sida då ingen användare är
  inloggad i webbläsarinstansen. På samtliga sidor finns även en
  utloggningsknapp som loggar ut aktiv användare och omdirigerar till denna
  sida.

- **Registrering:** Registrerar ny användare, nås enbart via knapp från
  inloggningssidan.

- **Instrument:** Lista/rutnät av samtliga konfigurerade instrument och
  deras status. Inloggning omdirigerar till denna sida. Knappar finns för att
  skapa nytt instrument, redigera konfigurering för existerande, radera
  existerande, samt starta och avbryta sessioner såsom frekvenssvep för
  specifikt instrument. Knappars synlighet bestäms av användartyp.

  Varje instrument har även knappar för att navigera till mätresultat för
  pågående mätning, samt till mätresultatlista filtrerad för detta instrument
  och sorterad efter tid med senaste mätning överst.
  
  Ifyllnad av parametrar för instrumentkonfiguration eller
  frekvenssvep sker via popup-ruta som mörklägger bakgrunden bakom popup-rutan.
  Klick utanför popup motsvarar avbryt popup.

- **Mätresultatlista:** Lista över alla mätresultat utförda av sessioner såsom
  frekvenssvep synliga för aktiv användare. Går att sortera och filtrera efter
  instrument, tidperiod, typ av mätning och användare (endast synlig för
  administrator). Mätresultatpost för pågående mätning indikeras på något sätt
  (kommentar, färg, symbol) för att särskiljas från färdiga mätningar.

  Knappar finns för att ändra namn på specifikt mätresultat, radera mätresultat
  (även pågående mätning går att radera, vilket avbryter den), samt öppna upp
  mätresultat.

- **Mätresultat:** Visar graf och tabellvärden för ett specifikt mätresultat
  utfört av session såsom frekvenssvep. Om mätresultatet är en pågående mätning
  uppdateras vyn i realtid, t.ex. med punkter i (V_out/V_in, f) grafen för ett
  frekvenssvep. Tidsåtgång uppdateras även för pågående mätning.

  Användaren ser även datum och tid då mätningen initierades och tidsåtgång
  (beräknad utifrån datum och tid då den avslutades).

  Knappar finns för att ändra namn på mätresultatet och radera mätresultatet
  (även pågående mätning går att radera, vilket avbryter den).

  Radering medför att användaren omdirigeras till föregående sida.

  Kanske finns möjligheten att spara mätresultatet lokalt på användarens enhet i
  något slags format.

# Initialt enkelt utförande

![Enkelt utförande](https://github.com/oldtimersab/freq-sweeper/blob/main/docs/assignments/shared/images/simple_architecture.drawio.svg?raw=true)

I det enklaste utförandet existerar applikationen som en körbar fil som en
användare kan ladda ner till sin laptop. Exekvering av filen startar backend
lokalt i bakgrunden på samma laptop och öppnar en flik i användarens primära
webbläsare som navigerar till localhost porten som backend hostas på.

En administratoranvändare är fördefinierad som automatiskt blir inloggad då
sidan laddas och användaren omdirigeras därmed till sidan där alla sparade
instrumentkonfigurationer syns.

**Från användarens perspektiv har de alltså klickat på en applikationsikon som
öppnat ett fönster där de kan konfigurera sitt första instrument, alternativt
ansluta till tidigare instrument.**

I detta utförande konfigurerar användaren i första hand
instrumentkonfigurationer med USB som anslutningsmetod, men även direkt Ethernet
anslutning är möjligt om användarens laptop och instrumentet konfigureras med
varsin statiska IP address på samma subnät.

Från denna punkt borde funktionaliteten vara identisk med det avancerade
utförandet, bortsett från att inga andra användare kommer vara aktiva då varje
backend är isolerad till sin egen laptop-användare.

Vid uppstart av backend för första gången upprättas en SQLite databas på lämplig
plats i användarens filsystem innehållandes den automatiska
administratoranvändaren i användartabellen, applikationens alla databasanrop
dirigeras sedan till denna databas. SQLite används för att användaren inte ska
behöva installera någon databasserver.

**OBS! Detta innebär en dependency på SQLite för kodbasen vilket förhindrar
användandet av SQL-kommandon unika för typiska server SQL-distros, såsom
PostgreSQL eller MySQL -- distros som lär användas för det avancerade
utförandet. Kommandon stödda av både SQLite och vald serverdatabas går dock att
hålla generella via användande av Object Relational Mapper (ORM), så som EF
Core.**

Då webbläsarfliken eller hela webbläsaren stängs kan stängnings-eventet
utnyttjas för att skicka ett request till backend som stänger ner även den.

Med följande kompileringskommando kan en .NET applikation kompileras till en
`.exe` fil som går att köra utan att användaren behöver installera någon .NET
runtime:

`dotnet publish -c Release --self-contained true -p:PublishSingleFile=true`

# Migrering till avancerat utförande

![Avancerat utförande](https://github.com/oldtimersab/freq-sweeper/blob/main/docs/assignments/shared/images/advanced_architecture.drawio.svg?raw=true)

Efter att det enkla utförandet uppfyllts, kan applikationen migreras till ett
mer avancerat utförande om tid finns.

Vid migrering flyttas backend till att hostas i LTU:s datacenter som en enda
instans, antagligen i en Docker container med PostgreSQL/MySQL databasserver i
separat Docker container. Backend görs sedan åtkomlig via
https://app-namn.ltu.se/, antingen för vem som helst över Internet, eller enbart
via LTU:s intranät. API-anropen för frontend ändras från localhost till
https://app-namn.ltu.se/.

Funktionen med den automatiska administratoranvändaren, samt USB val som
anslutningsmetod för instrumentkonfiguration tas bort eller döljs.

**Samtliga instrument som önskas kontrolleras ansluts permanent till LTU:s LAN
för att kunna styras av backend servern.**

En faktisk administratoranvändare skapas av någon ansvarig över labbsalarna på
LTU som sedan lägger till samtliga instrument anslutna via LAN som
Ethernet-anslutna instrumentkonfigurationer.

Studenter kan sedan registrera sig som studentanvändare via
https://app-namn.ltu.se/ med sina LTU användare genom LTU:s implementering av
OAuth, vilket innebär att studenters mailadresser är det enda som behöver sparas
i applikationens databas.

Efter inloggning ser studenter de instrument konfigurerade av administrator, men
kan själv inte skapa nya då de enbart har studentanvändare.
**För att enkelt kunna identifiera vilket instrument i appen som är vilket i
verkligheten, bör instrumenten Dymo-märkas.**

I detta utförande ansluter alltså inte användaren sig mot något instrument med
en kabel, varken USB eller Ethernet. De styr istället instrumenten via deras
nätverksanslutning till backend i LTU:s datacenter, vilket möjliggör styrning
även via mobilens webbläsare.
