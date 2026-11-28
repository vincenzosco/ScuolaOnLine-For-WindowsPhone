<p align="center">
  <img src="ScuolaOnLine/Assets/SourceAppIcon.png" width="112" alt="Icona di ScuolaOnLine">
</p>

<h1 align="center">ScuolaOnLine <sup>for Windows Phone</sup></h1>

<p align="center">
  <strong>Il registro elettronico della tua scuola, finalmente sul tuo Windows Phone 8.</strong><br>
  Client non ufficiale in Silverlight 8.0 con login nativo, dashboard, moduli del registro e tile Live.
</p>

<p align="center">
  <a href="#panoramica">Panoramica</a> ·
  <a href="#funzionalità">Funzionalità</a> ·
  <a href="#moduli">Moduli</a> ·
  <a href="#compilazione">Compilazione</a> ·
  <a href="#installazione">Installazione</a> ·
  <a href="#architettura">Architettura</a> ·
  <a href="#limiti-noti">Limiti</a> ·
  <a href="#licenza">Licenza</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows%20Phone-8.0-0078D7?logo=windows&logoColor=white" alt="Windows Phone 8.0">
  <img src="https://img.shields.io/badge/Silverlight-8.0-7B2D8E" alt="Silverlight 8.0">
  <img src="https://img.shields.io/badge/build-MSBuild%2014.0-4A5568" alt="MSBuild 14.0">
  <img src="https://img.shields.io/badge/test-29%20passing-2ea44f" alt="29 test superati">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/vincenzosco/ScuolaOnLine-For-WindowsPhone" alt="Licenza MIT"></a>
</p>

---

## Panoramica

**ScuolaOnLine for Windows Phone** è un client indipendente per il registro elettronico
ScuolaOnLine, pensato per i telefoni Windows Phone 8 che l'app ufficiale ha lasciato indietro.

L'app ricostruisce l'esperienza del registro in stile nativo: login con codice scuola,
dashboard della giornata, moduli per compiti, assenze, voti, pagelle, note, avvisi,
messaggi, documenti e molto altro. I dati vengono richiesti direttamente al servizio
della scuola e mostrati sul telefono; il portale ufficiale resta disponibile per i
flussi non coperti.

> **Non affiliato** a Soluzione S.p.A., a ScuolaOnLine o agli istituti scolastici.
> È un progetto amatoriale di interoperabilità, senza garanzie e senza supporto ufficiale.

### In breve

| | |
|---|---|
| **Piattaforma** | Windows Phone 8.0 / 8.1, Silverlight |
| **Linguaggio** | C# + XAML |
| **Login** | nativo, con codice scuola e credenziali dell'istituto |
| **Dati** | dashboard e 12 moduli del registro |
| **Extra** | tile Flip, Iconic e Cycle con agente in background |
| **Sicurezza** | password cifrata con DPAPI, log locali con dati sensibili mascherati |
| **Licenza** | MIT |

---

## Funzionalità

- **Login nativo** con codice scuola, nome utente e password. Il codice viene
  normalizzato (`0125` → `SOL_0125`) e la sessione viene mantenuta tra le schermate.
- **Dashboard della giornata** con lezioni di oggi, lezioni di domani, compiti per
  domani del figlio selezionato e conteggi di note, avvisi, messaggi e videolezioni.
- **Selettore figlio** per i profili genitore con più alunni collegati.
- **12 moduli del registro** con elenchi, dettagli e azioni di lettura.
- **Dettagli** per lezioni, compiti, note, avvisi e conversazioni.
- **Tile Live** Flip, Iconic e Cycle, con aggiornamento immediato e agente periodico
  ogni circa 30 minuti.
- **Log locale** dettagliato (massimo 15 MB) con esportazione sul PC tramite lo
  script incluso.
- **Gestione errori** con messaggi in italiano, ritorno al login alla scadenza della
  sessione e indicazioni per la risoluzione dei problemi.

---

## Moduli

| Modulo | Contenuti | Stato |
|---|---|:---:|
| **Registro di classe** | lezioni del giorno, ora, materia, docente, aula e firma | nativo |
| **Lezioni** | storico completo delle lezioni della classe | nativo |
| **Compiti** | elenco, scadenze, stato “fatto” e dettaglio | nativo |
| **Assenze** | giorni, ore assenza e riepilogo totale | nativo |
| **Voti** | voti del periodo, tipo, annotazioni e media generale | nativo |
| **Pagelle** | voti scritto/orale/pratico, giudizio, media, esito e allegati | nativo |
| **Note** | comunicazioni e note disciplinari, con badge non letto | nativo |
| **Avvisi** | avvisi della scuola, con badge non letto | nativo |
| **Messaggi** | destinatari, conversazioni, mittente e allegati | nativo |
| **Documenti** | documenti della scuola, con badge “nuovo” | nativo |
| **Movimenti** | quote, scadenze, pagamenti e totale | nativo |
| **Borsellino** | ricariche, addebiti e saldo | nativo |

### Moduli non inclusi

Per scelta progettuale, questi moduli non hanno ancora una schermata nativa e
rimandano al portale ufficiale della scuola:

`Aula virtuale` · `Planner` · `Mensa` · `Attività extra 1` · `Attività extra 2` ·
`Colloqui` · `Questionari`

---

## Requisiti

- **Windows Phone 8.0** o successivo, oppure l'emulatore WP8.
- **Visual Studio 2013/2015** con **Windows Phone 8.0 SDK**.
- **MSBuild 14.0** (incluso in Visual Studio 2015) per la build da riga di comando.
- **Python 3.8+** solo per eseguire i test.
- Telefono **sbloccato per lo sviluppo** per il deploy della XAP.
- Connessione HTTPS verso il servizio della scuola.

---

## Compilazione

Apri `ScuolaOnLine.sln` in Visual Studio e compila la soluzione, oppure usa MSBuild
da un prompt dei comandi Windows:

```bat
"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" ScuolaOnLine.sln /nologo /v:minimal /p:Configuration=Release /t:Rebuild
```

La build di release genera:

```text
ScuolaOnLine\Bin\Release\ScuolaOnLine_Release_AnyCPU.xap
```

Per una build di debug:

```bat
"C:\Program Files (x86)\MSBuild\14.0\Bin\MSBuild.exe" ScuolaOnLine.sln /nologo /v:minimal /p:Configuration=Debug /t:Rebuild
```

```text
ScuolaOnLine\Bin\Debug\ScuolaOnLine_Debug_AnyCPU.xap
```

La soluzione è stata verificata con **0 errori e 0 warning** in Debug e Release.
La XAP di release pesa circa 224 KB.

---

## Test

I test usano `unittest` e compilano piccoli harness C# con `csc`:

```bash
python -m unittest discover -s tests
```

Risultato atteso: **29 test superati**. Il test live del protocollo viene saltato
automaticamente se il server della scuola non è raggiungibile.

I test coprono:

- costruzione e decodifica delle richieste del protocollo;
- normalizzazione del codice scuola e link al portale;
- presenza e comportamento dei moduli nella pagina principale;
- caricamento dei compiti raggruppati per alunno;
- gestione delle tile e dello snapshot;
- rotazione, mascheramento e limiti del log;
- harness di build per le parti C#.

---

## Installazione

1. Sblocca il telefono per lo sviluppo (o avvia l'emulatore WP8).
2. Apri **Application Deployment** dal Windows Phone SDK.
3. Seleziona la XAP generata, scegli il dispositivo e premi **Deploy**.
4. Sul telefono, apri l'app e inserisci il codice numerico della tua scuola.
5. Accedi con le credenziali dell'istituto.

La XAP è un pacchetto di sviluppo: non è pubblicata sullo Store e non è firmata
per la distribuzione commerciale. Per l'aggiornamento periodico della tile, lascia
attivi i task in background dell'app nelle impostazioni del telefono.

---

## Architettura

```text
ScuolaOnLine/
  Api/
    ApiProtocol.cs          endpoint, tenant e payload comuni
    ScuolaOnLineClient.cs   login, sessione e chiamate del registro
    AppState.cs             figli, classi, materie, periodi e moduli nascosti
    Json.cs                 parser/serializer JSON per WP8
    CredentialStore.cs      credenziali cifrate con DPAPI
    SessionStore.cs         ultimo codice scuola e nome utente
    TileService.cs          refresh della tile e agente periodico
    TileSnapshot.cs         dati compatti per la tile
    TileState.cs            persistenza dello snapshot
    TileUpdater.cs          Flip, Iconic e Cycle
  MainPage.xaml(.cs)        login, dashboard e selettore figlio
  ModulePage.xaml(.cs)      elenco e dettagli dei moduli
  DetailPage.xaml(.cs)      dettaglio di lezioni, compiti, note, avvisi e messaggi
  TilePage.xaml(.cs)        scelta e blocco della tile
  LogPage.xaml(.cs)         consultazione ed esportazione dei log
  ModuleCatalog.cs          catalogo dei moduli e mappatura dei menu nascosti
  Assets/                   icone, sfondo login e immagini delle tile
ScuolaOnLine.Agent/         PeriodicTask per l'aggiornamento della tile
tests/                      test Python + harness C#
tools/                      esporta-log.ps1
```

### Come funziona

1. Il login usa il metodo `login` con il tenant `SOL_<codice>` e restituisce
   token, sessione e codice sessione.
2. Ogni chiamata successiva aggiunge i campi comuni della sessione e il
   parametro `dan` dell'applicazione.
3. I moduli usano gli endpoint del registro: `get_figli_id`, `get_classi`,
   `get_oggi_domani`, `get_giornata`, `get_class_lex`, `get_compiti`,
   `get_assenze`, `get_voti`, `get_quad`, `get_note`, `get_avvisi`,
   `get_messaggi_destinatari`, `get_documenti`, `get_movimenti`,
   `get_borsellino` e i rispettivi dettagli.
4. La dashboard legge `domani_compiti` come oggetto indicizzato per alunno,
   non come elenco piatto.
5. L'agente periodico riapre le credenziali cifrate, esegue un login nuovo e
   aggiorna la tile con compiti e media, senza aprire l'app.

---

## Privacy e sicurezza

- La password viene salvata **solo** nello spazio isolato dell'app, cifrata con
  **DPAPI**; non viene mai scritta nei log né inviata a servizi diversi da
  quello della scuola.
- I log locali mascherano password, token e codici di sessione e si fermano a
  15 MB, ruotando automaticamente.
- Le chiamate usano HTTPS verso il servizio della scuola.
- Non ci sono analytics, telemetria o pubblicità.
- Lo script `tools/esporta-log.ps1` copia i log sul PC solo su richiesta.

> Il protocollo è stato ricostruito dall'APK Android 2.25.00 a scopo di
> interoperabilità. Usa l'app solo con un account che sei autorizzato a usare:
> il gestore potrebbe cambiare il servizio senza preavviso.

---

## Limiti noti

- **Moduli mancanti**: Aula virtuale, Planner, Mensa, Extra 1/2, Colloqui e
  Questionari rimandano al portale.
- **Registro**: mostra il giorno corrente; non c'è ancora un calendario per
  navigare le date.
- **Primo accesso**: il cambio obbligatorio di nome utente/password/email non è
  gestito; va completato prima sul portale.
- **Ruolo alunno**: alcune voci che l'app ufficiale nasconde per gli studenti
  (per esempio Documenti e Colloqui) non sono ancora filtrate per ruolo.
- **Allegati**: sono mostrati come nome e URL, non aperti con un tocco.
- **Auto-login**: non è attivo; le credenziali salvate sono usate dall'agente
  della tile, non per riaprire l'app automaticamente.
- **Store**: la XAP è un pacchetto di sviluppo, non una pubblicazione Store.

---

## Risoluzione problemi

<details>
<summary><strong>Il login non riesce</strong></summary>
<br>

Controlla il codice scuola (solo cifre, con o senza prefisso `SOL_`), il nome
utente e la password. Se l'account è al primo accesso, completa prima il cambio
credenziali sul portale ufficiale. Se il messaggio è “sessione scaduta”, torna
alla schermata di accesso e rientra.

</details>

<details>
<summary><strong>La dashboard è vuota o parziale</strong></summary>
<br>

Premi **Aggiorna**. Se il problema resta, apri il menu **Log** e controlla
l'ultima chiamata fallita: spesso è la rete, il codice scuola o una sessione
scaduta. Alcuni moduli possono essere disabilitati dall'istituto.

</details>

<details>
<summary><strong>La tile non si aggiorna</strong></summary>
<br>

Verifica che i task in background siano consentiti nelle impostazioni del
telefono e che l'app sia stata aperta almeno una volta dopo il login. Il sistema
esegue l'agente circa ogni 30 minuti; in risparmio energetico può ritardare.

</details>

<details>
<summary><strong>Dove trovo i log?</strong></summary>
<br>

Menu **Log** nell'app. Sul PC puoi eseguire `tools\esporta-log.ps1` per copiare
i file in `%USERPROFILE%\Downloads\ScuolaOnLine-log`.

</details>

<details>
<summary><strong>Il server non è raggiungibile</strong></summary>
<br>

Controlla la connessione e riprova. Se il servizio della scuola è in
manutenzione, l'app mostra l'errore e puoi continuare dal portale ufficiale.

</details>

---

## Licenza

Distribuito con licenza **MIT**. Vedi [LICENSE](LICENSE).

```text
MIT License · Copyright (c) 2026 Vincenzo
```

---

<p align="center">
  <sub>Progetto indipendente, non affiliato a Soluzione S.p.A. o a ScuolaOnLine.<br>
  I marchi citati appartengono ai rispettivi proprietari.</sub>
</p>
