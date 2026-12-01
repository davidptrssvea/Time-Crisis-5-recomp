# Time Crisis 5 Launcher för Windows

Startaren och kompatibilitetsmodulen kör den befintliga 64-bitars Windows-versionen. Installationsprogrammet behöver en egen spelinstallation med mapparna `TC5` och `Data`. Det kontrollerar spelprogrammets version före installation.

## Installation

1. Kör `Time-Crisis-5-Launcher-Setup.exe` i Windows och välj din Time Crisis 5-mapp.
2. Välj mappen med den kompatibla portabla inmatningshjälpen. Finns den redan under spelets `Input` kan du lämna fältet tomt. Se *Bygga inmatningshjälpen* nedan.
3. Öppna **Play Time Crisis 5.exe** i spelmappen. Tidigare launcherfiler som ersätts får en säkerhetskopia under `Backups`.

Releasepaketet innehåller startaren, installeraren och kompatibilitetsmodulerna. Spelprogram, banor, videor, ljud, skärmbilder, spelprofiler och tredjepartsbinärer hämtas från din egen installation eller byggs lokalt enligt nedan. En egen skärmbild under `LauncherAssets/stage-one.jpg` kan användas som bakgrund.

## Pausmeny

Tryck **Esc** på tangentbordet eller **Menu / Start** på en ansluten handkontroll. Ändra båda valen i **Game & System**. I pausmenyn kan du fortsätta, öppna **Settings** eller avsluta spelet. **Save** sparar till nästa start. **Save & Restart** sparar och startar om spelet från titeln. I ett länkat LAN-spel fortsätter arkadsessionen medan menyn är öppen.

## Spela

Dubbelklicka på **Play Time Crisis 5.exe**. På startsidan väljer du **Play Arcade** för att spela med sparade val. Öppna **Settings** i launchern för att ändra grafik, styrning, spelläge och språk. **Back** tar dig till startsidan. **Save** tillämpar ändringarna och **Save & Play** sparar och startar spelet direkt. **Settings.bat** öppnar launchern på Settings-sidan. Startargumentet `--no-launcher` startar spelet direkt.

I helskärm fyller det kantlösa läget skärmen när spelupplösningen matchar skärmen. För ett mindre fönster väljer du en lägre upplösning och stänger av helskärm. Inställningarna gäller från nästa spelstart. Under **Anti-Aliasing** väljer du mellan av, MSAA 2x och MSAA 4x.

## Kabinett

I **Settings → Game & System** ger **Free Play** spelstart och fortsättningar utan krediter. På **Push Pedals to Start** startar valfri pedal. Utan Free Play behöver du kredit först. Standard för kredit är **Shift+T** eller **styrkorset upp** på handkontroll.

Med **Direct Start (cabinet)** öppnar **Play Time Crisis 5.exe** arkadspelet direkt med sparade val. **Settings.bat** eller `--settings` öppnar Settings för att ändra läget.

## Svårighetsgrad

Välj en av arkadens fem svårighetsgrader under **Difficulty**. **Arcade default** använder spelets egen inställning. Startaren visar hur den valda nivån skalar chansen för röda skott och hastigheten på målsökande robotar jämfört med Normal.

| Svårighet | Chans för röda skott | Hastighet för målsökande robotar |
| --- | ---: | ---: |
| Very Easy | 0,5× | 0,8× |
| Easy | 0,75× | 0,9× |
| Normal | 1× | 1× |
| Hard | 1,5× | 1,1× |
| Very Hard | 2× | 1,2× |

Vissa skriptade attacker har egna regler för röda skott.

Med **Ultimate** kan vanliga gula skott som riktas mot dig kosta ett liv när du kliver ut ur skydd. Valet kan kombineras med alla svårighetsgrader.

## Språk

Under **Game & System** kan du välja **Text language** och **Voice language** oberoende av varandra. Textvalen är engelska, indonesiska, italienska, koreanska, portugisiska, ryska, spanska och thailändska. Tal finns på amerikansk engelska och japanska. Valen gäller från nästa spelstart.

## Kontroller

Under **Key Bindings** kan du tilldela egna tangenter och musknappar. Tabellen visar standardvalen. Håll nere en pedal för att gå ut ur skydd. När du släpper den går spelaren i skydd och pistolen laddar om.

| Funktion | Kontroll |
| --- | --- |
| Sikta och skjuta | Musrörelse och vänster musknapp |
| Vänster och höger pedal | T och Y |
| Byt vapen | O |
| Lägg till kredit | Skift+T |
| Växla vektorsiktet | F8 |
| Växla spelets eget sikte | Skift+H |
| Pausmeny | Esc |
| Avsluta | Ctrl+Q, Alt+F4 eller pausmenyn |

Vanliga möss använder **Windows mouse**. För en ljuspistol som behöver en egen enhetsprofil väljer du **Raw input device**, öppnar **Configure aim device** och väljer enheten för P1. Startaren väljer spelarsida i Windows-motorn. Spelmotorn hanterar sina egna sparfiler.

Med **Mouse sensitivity** kan du ställa siktets respons mellan 50 och 200 procent per dator. Vid 100 procent följer siktet Windows-pekaren. Högre värden ger snabbare siktning nära mitten, lägre värden ger finare rörelser. Du kan fortfarande sikta ända ut till skärmkanterna.

## Handkontroll

Välj **Settings → Aim & Controls → Aim input → Gamepad (XInput)** i solo eller LAN. Xbox-handkontroller och andra kontroller som Windows rapporterar via XInput kan användas. I lokal co-op väljer du handkontrollen som **Aim device** för den spelare som ska använda den. Varje spelare har egna knappval och kan välja vänster eller höger styrspak samt känslighet.

| Funktion | Standard |
| --- | --- |
| Sikta | Båda spakarna |
| Skjut | RT eller LT |
| Vänster och höger pedal | LB och RB |
| Byt vapen / hoppa över | X |
| Lägg till kredit | Styrkorset upp |
| Pausmeny | Menu / Start |
| Växla vektorsikte | Håll Y |
| Avsluta | View / Back |

I startaren och pausmenyn navigerar du med styrkorset eller vänster spak. Tryck **A** för att välja och **B** för att gå tillbaka. I **Settings** byter **LB/RB** flik. Vänster och höger ändrar värdet för listor och reglage. När arkadspelets demo visas lägger du till kredit med styrkorset upp och startar med en pedal när titelskärmen ber om det. Sikta och välj med RT eller LT. Rör någon av spakarna för att visa vektorsiktet igen. Släpp pedalen för att gå i skydd och ladda om.

## Två spelare över LAN

1. På den första datorn väljer du **Game & System → Game mode → LAN co-op — Host (Player 1)** och startar spelet.
2. På den andra datorn väljer du **LAN co-op — Join (Player 2)**, skriver in den första datorns lokala IPv4-adress och startar spelet.
3. Lägg till krediter på båda datorerna och välj **2-player co-op** i spelet.

Värddatorn tar emot länken på TCP-port 3742. Varje dator använder sina egna inställningar för styrning och muskänslighet.

## Två spelare på samma dator

1. Välj **Game & System → Game mode → Local co-op**.
2. Under **Aim & Controls** väljer du **Player 1 (left)** och **Player 2 (right)** i tur och ordning. Tilldela en egen mus, ljuspistol eller handkontroll, välj känslighet och anpassa bindningarna. **Identify by button press** väljer enheten vars knapp du trycker på.
3. Välj **Save & Play**. Fönstren öppnas bredvid varandra på huvudskärmen. Lägg in kredit och välj **2-Player Co-op** på båda sidor.

Som standard använder spelare 1 **T/Y** för pedalerna och **Skift+T** för kredit. Spelare 2 använder **J/L** och **P**. Båda kan använda samma knapp på varsin mus, eller olika tangenter på samma tangentbord.

Ljuspistoler med absolut position kan använda sin kalibrering mot hela skärmen. Markera **Light gun is calibrated to its own game window** om enheten redan är kalibrerad separat mot det egna spelfönstret. Spelare 1 har ett rött sikte och spelare 2 ett cyanblått sikte. Avsluta från ett spelfönster för att stänga båda.

Startaren kör den befintliga Windows-versionen med en portabel Time Crisis 5-version av [DemulShooter v17.10](https://github.com/argonlefou/DemulShooter/releases/tag/v17.10) för siktet. Vid problem visar `Logs/latest-run.log` vad som startade. `Logs/latest-input.log` bekräftar att inmatningen anslöt till spelet. `Logs/latest-display.log` visar spelfönstrets storlek om vektorsiktet är valt.

## Bygga inmatningshjälpen

Projektet använder en lokalt byggd Time Crisis 5-variant av [DemulShooter v17.10](https://github.com/argonlefou/DemulShooter/releases/tag/v17.10). Installera MSBuild och .NET Framework 4.8 Developer Pack. Kör sedan från källkodsmappen i PowerShell:

```powershell
.\installer\Build-InputHelper.ps1 -Output "C:\TC5-Input"
```

Byggskriptet hämtar och verifierar publicerad källkod, gör Time Crisis 5-anpassningarna lokalt och sparar inmatningshjälpen i den valda mappen. Du kan också peka på den publicerade källkods-ZIP:en med `-SourceZip`.

## Bygga installeraren

Visual Studio Build Tools behöver arbetsbelastningen **Desktop development with C++**. Peka `-InputHelper` på mappen från föregående steg:

```powershell
.\Build.ps1 -InputHelper "C:\TC5-Input" -Output ".\dist"
```

Bygget skapar installeraren och dess SHA-256. Installeraren byggs från en uttrycklig lista över launcherfiler. Publicerade versioner med installerare, källkod och SHA-256 finns under [Releases](https://github.com/davidptrssvea/Time-Crisis-5-recomp/releases).
