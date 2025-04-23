# IPK-Projekt2 : IPK25-CHAT klientská aplikace

## Obsah

- [Popis](#popis)
- [Specifikace](#specifikace)
  - [Client obecně](#client-obecně)
  - [TCP komunikace](#tcp-komunikace)
  - [UDP komunikace](#udp-komunikace)
  - [Třída Message](#třída-message)
  - [Třída Automata](#třída-automata)
  - [Loggování](#loggování)
- [Kompilace a spuštění](#kompilace-a-spuštění)
  - [Kompilace](#kompilace)
  - [Spuštění](#spuštění)
  - [Uživatelské příkazy](#uživatelské-příkazy)
- [Struktura programu](#struktura-programu)
  - [Přehled](#přehled)
  - [Dokumentace třídy `Message`](#dokumentace-třídy-message)
    - [Atributy](#atributy)
    - [Konstruktor](#konstruktor)
    - [Metody](#metody)
  - [Dokumentace třídy `TcpClient`](#dokumentace-třídy-tcpclient)
    - [Atributy](#atributy-1)
    - [Konstruktor](#konstruktor-1)
    - [Metody](#metody-1)
  - [Dokumentace třídy `UdpClient`](#dokumentace-třídy-udpclient)
    - [Atributy](#atributy-2)
    - [Konstruktor](#konstruktor-2)
    - [Metody](#metody-2)
- [Manuální Testy](#manuální-testy)
  - [Prostředí](#prostředí)
  - [TCP test](#tcp-test)
  - [UDP test](#udp-test)
  - [Command test](#command-test)
  - [Graceful exit test](#graceful-exit-test)
- [Reference](#reference)

## Popis

Program slouží jako klient ke komunikaci s chat servery pomocí IPK-CHAT protokolu.  Připojí se na zadaný hostname nebo ip-adresu a port skrze zvolený protokol, poté se na standartní výstup se vypisuje komunikace mezi serverem a klientem.

## Specifikace

- Aplikace se připojí na server zvoleným protokolem, a vypisuje komunikaci.

- Komunikace je zprostředkovaná pomocí Net/TcpClient a Net/UdpClient.

- Program lze šetrně terminovat pomocí `Ctrl + C` nebo `Ctrl + D`.

### Client obecně

Klient po připojení pomocí TcpClient nebo UdpClinet asynchronně zavolá metodu Work(), která spustí vlákno a slouží pro příjem user inputu, posléze spustí další vlákno pro čtení od serveru. Tyto 2 vlákna pracují až do terminace programu.

### TCP komunikace

Při TCP komunikaci se posílají zprávy ve string formátu přes stream poskytnutý přes TcpClient. Drží se stylu komunikace jak u Client obecně.

### UDP komunikace

Při UDP komunikace se posílají zprávy ve byte[] formátu pomocí metody SendTo. Dále se od Tcp liší tím, že ve read vláknu reaguje na ping requesty a confirmuje příchozí zprávy ihned, jak je příjme. Drží se stylu komunikace jak u Client obecně.

### Třída Message

Slouží pro sjednocení formátů komunikace pro Tcp a Udp do jedné hromadné abstrakce. Umí parsenout a vygenerovat string/byte[] zprávy pro IPK-CHAT protokol.

### Třída Automata

Slouží pro kontrolu validnosti uživatelské zprávy. Uchovává stav a určuje expected message. Aktualizujese po každém prijetí zprávy.

### Loggování

Loggování jsem vyřešil tak, že se mi při spuštění make vytvoří složka `Logging`, do které se pak přesměruje **stderr** výstup programu. Pro každé spuštění programu se vytvoří soubor pojmenovaný podle datumu a času.

## Kompilace a spuštění

### Kompilace

Kompiluje se pomocí příkazu `make`.

### Spuštění

```text
./ipk-l4-scan {-h | --help} [-t tcp/udp | --protocol tcp/udp] [-s "hostname/ip-address" | --server "hostname/ip-address"] [-p port | --port port] {-d ms | --delay ms} {-r retries | --retransmissions retries} {-l | --logging } 
```

kde:

- `-h` / `--help` vypíše na stdout pomocné instrukce a terminuje program.

- `-t "tcp/udp"` / `--protocol "tcp/udp"` slouží pro výběr protokolu, přes který se má klient připojit k serveru.

- `-s "hostname/ip-address"` / `--server "hostname/ip-address"` výběr hostname nebo ip-address serveru, ke kterému se chceme připojit.

- `-p 4567` / `--wait 4567` výběr poutu serveru, přes který se chceme připojit.

- `-d 250` / `--delay 250` nastaví timeout hodnotu v ms, po kterou se čeká na odpověď při udp komunikaci. Defalult je 250 ms.

- `-r 3` / `--retransmissions 3` nastaví počet opakování zprávy při upd komunikaci. Default je 3.

- `-l` / `--logging` pokud true, přesměruje stderr do složky Logging

Příklady spuštění:

```text
./ipk25-chat -t tcp -s 127.0.0.1

./ipk25-chat -t udp -s ipk.fit.vutbr.cz -p 10000
```

Ref [1]

### Uživatelské příkazy

- `/auth {Username} {Secret} {DisplayName}` Přihlášení se k serveru. Pošle AUTH zprávu serveru a postará se o REPLY
- `/join {ChannelID}` Změna Chat roomky. Pošle zprávu JOIN a postará se o REPLY
- `/rename {DisplayName}` Změna lokálního jména.
- `/help` Vypíše pomoc.
- `/bye` Šetrně terminuje program.

Ref [1]

## Struktura programu

### Přehled

- `Program.cs` : Driver program pro celý Client. Řeší pársování parametrů, implementuje event pro `Ctrl + C` a volání tříd pro samotnou tcp nebo udp komunikaci.

- Class `Message.cs` : Abstrakce zpráv pro IPK-CHAT protokol.

- Class `IClient.cs` : Interface pro Clienty.

- Class `ClientBase.cs` : Abstraktní třída, ze které třídy pro tcp a udp komunikaci dědí.

- Class `TcpClient.cs` : Třída sloužící pro samotnou TCP komunikaci. Hlavní for loop je v metodě `Work()`, která asynchronně spustí druhý loop pro čtení zpráv pomocí `StartReader()` a dále slouží jako vlákno pro příjem user inputu a posílání zpráv. Vlákno pro čtení zpráv zajišťuje příjem zpráv a kontrolu aktuálního stavu.

- Class `UdpClient.cs` : Třída sloužící pro samotnou TCP komunikaci. Hlavní for loop je v metodě `Work()`, která asynchronně spustí druhý loop pro čtení zpráv pomocí `StartReader()` a dále slouží jako vlákno pro příjem user inputu a posílání zpráv. Vlákno pro čtení zpráv zajišťuje příjem zpráv a kontrolu aktuálního stavu a odpovědi na ping.

- Class `Automata.cs` : Třída pro kontrolu aktuálního zprávu a nastavení očekávané zprávy.

*Kostra následujících bloků (Dokumentace třidy `X`) byla vytvořena s pomocí LLM (nechal jsem si vypsat properties jednotlivých tříd do md a posléze jsem ručne doplnil popisky).*

Ref [2]

---

### Dokumentace třídy `Message`

Třída `Message` slouží k reprezentaci a abstrakci zpráv v rámci IPK-CHAT protokolu. Obsahuje metody pro vytváření, parsování a kontrolu zpráv ve formátu *string* pro TCP a *byte[]* pro UDP.

#### Atributy

- `Type` *(MessageTypes)*: Typ zprávy
- `DisplayName` *(string?)*: Zobrazované jméno uživatele.
- `ReplyValue` *(bool?)*: Hodnota odpovědi
- `Secret` *(string?)*: Tajný klíč pro autentizaci.
- `MessageContent` *(string?)*: Obsah zprávy.
- `ChannelId` *(string?)*: Identifikátor kanálu.
- `UserName` *(string?)*: Uživatelské jméno.
- `MessageId` *(ushort?)*: Identifikátor zprávy.
- `RefMessageId` *(ushort?)*: Referenční identifikátor zprávy.
- `_message` *(string?)*: Interní reprezentace zprávy ve formátu TCP.
- `_byteMessage` *(byte[]?)*: Interní reprezentace zprávy ve formátu UDP.

#### Konstruktor

```csharp
public Message(ProtocolType protocol, string? message = null, byte[]? byteMessage = null)
```

- Inicializuje instanci třídy `Message`. Pokud nejsou poskytnuty žádné zprávy, nastaví výchozí hodnoty.

- Parametry:

  - `protocol`: Typ protokolu (`Tcp` nebo `Udp`).
  - `message`: Zpráva ve formátu TCP.
  - `byteMessage`: Zpráva ve formátu UDP.

---

#### Metody

- ParseByteArray
  - Parsuje zprávu ve formátu UDP z `_byteMessage`.

```csharp
public void ParseByteArray()
```

---

- ParseMessage
  - Parsuje zprávu ve formátu TCP z `_message`.

```csharp
public void ParseMessage()
```

---

- CreateUdpMessage
  - Vytváří zprávu ve formátu UDP na základě vstupního řetězce.

  - Parametry:

    - `str`: Obsah zprávy.
    - `messageId`: Identifikátor zprávy.
    - `displayName`: Zobrazované jméno uživatele.

  -Return: Pole bajtů reprezentující zprávu.

```csharp
public byte[] CreateUdpMessage(string str, ushort messageId, string? displayName = "ForgotToSetName")
```

---

- CreateTcpMessage

  - Vytváří zprávu ve formátu TCP na základě vstupního řetězce.

  - Parametry:

    - `str`: Obsah zprávy.
    - `displayName`: Zobrazované jméno uživatele.

  - Return: Řetězec reprezentující zprávu.

```csharp
public string CreateTcpMessage(string str, string? displayName = "ForgotToSetName")
```

---

- SetToMalformed
  - Nastaví typ zprávy na `Malformed`, což indikuje, že zpráva je neplatná.

```csharp
public void SetToMalformed()
```

---

### Dokumentace třídy `TcpClient`

Třída `TcpClient` implementuje klienta pro komunikaci přes TCP protokol. Dědí z třídy `ClientBase` a poskytuje metody pro odesílání, příjem zpráv a výpis.

#### Atributy

- `_stream` *(NetworkStream?)*: Síťový stream pro komunikaci se serverem.
- `IsRunning` *(bool)*: Indikuje, zda klient běží.
- `ByeSentFlag` *(bool)*: Indikuje, zda byla odeslána poslední zpráva `BYE`.
- `DisplayName` *(string)*: Lokální jméno uživatele.
- `Automata` *(Automata)*: Automat pro správu stavů klienta.
- `LastServerMessage` *(Message)*: Poslední zpráva přijatá ze serveru.

---

#### Konstruktor

```csharp
public TcpClient(string serverIp, int serverPort)
```

- Parametry:

  - `serverIp`: IP adresa serveru, ke kterému se klient připojuje.
  - `serverPort`: Port serveru, ke kterému se klient připojuje.

---

#### Metody

- Work

  - Hlavní metoda klienta. Připojuje se k serveru, spouští vlákno pro čtení zpráv a zpracovává vstupy od uživatele.

```csharp
protected override void Work()
```

---

- SendMessage
  - Odesílá zprávu na server. Zpráva je nejprve zpracována a validována. Pokud je zpráva neplatná nebo neočekávaná, není odeslána.

  - Parametry:

    - `message`: Uživatelský input.

```csharp
public override void SendMessage(string message)
```

---

- ReadMessage

  - Čte zprávy ze serveru a zpracovává je.

```csharp
protected override void ReadMessage()
```

---

- HandleLastBye

  - Odesílá poslední zprávu `BYE` na server při šetrném ukončení klienta.

```csharp
protected override void HandleLastBye()
```

---

- SendError

  - Odesílá chybovou zprávu na server.

  - Parametry:

    - `message`: Message content chybové zprávy.

```csharp
private void SendError(string message)
```

---

### Dokumentace třídy `UdpClient`

Třída `UdpClient` implementuje klienta pro komuniksci přes UDP protokol. Dědí z třídy `ClientBase` a poskytuje metody pro odesílání a příjem zpráv, správu stavu klienta a zpracování zpráv.

#### Atributy

- `_messageIdCounter` *(ushort)*: Počítadlo identifikatorů zpráv.
- `_client` *(System.Net.Sockets.UdpClient)*: UDP klient pro komunikaci se serverem.
- `_endPoint` *(IPEndPoint?)*: Koncový bod serveru.
- `_hostIp` *(IPAddress)*: IP adresa serveru.
- `_confirmedMessageId` *(ushort?)*: Identifikátor poslední potvrzené zprávy.
- `IsRunning` *(bool)*: Indikuje, zda klient běží.
- `ByeSentFlag` *(bool)*: Indikuje, zda byla odeslána poslední zpráva `BYE`.
- `DisplayName` *(string)*: Zobrazované jméno uživatele.
- `Automata` *(Automata)*: Automat pro správu stavů klienta.
- `LastServerMessage` *(Message)*: Poslední zpráva přijatá ze serveru.

---

#### Konstruktor

```csharp
public UdpClient(string serverIp, int serverPort, int timeout, int retryCount)
```

- Inicializuje UDP klienta s danou IP adresou, portem serveru, timeoutem a počtem opakování.

- Parametry:

  - `serverIp`: IP adresa serveru, ke kterému se klient připojuje.
  - `serverPort`: Port serveru, ke kterému se klient připojuje.
  - `timeout`: Čas v ms pro čekání na potvrzení zprávy.
  - `retryCount`: Počet pokusů o znovuposlání odeslání zprávy.

---

#### Metody

- Work

  - Hlavní metoda klienta. Připojuje se k serveru, spouští čtení zpráv a zpracovává vstupy od uživatele.

```csharp
protected override void Work()
```

---

- SendMessage

  - Odesílá zprávu na server. Zpráva je nejprve zpracovánna a validována. Pokud je zpráva neplatná nebo neočekávaná, není odeslána.

  - Parametry:

    - `message`: Uživatelský input.

```csharp
public override void SendMessage(string message)
```

---

- ReadMessage

  - Čte zprávy ze serveru, zpracovává je a aktualizuje stav automatu.

```csharp
protected override void ReadMessage()
```

---

- SendConfirm

  - Odesílá potvrzení přijaté zprávy na server.

  - Parametry:

    - `refMessageId`: Identifikátor zprávy, která má být potvrzena.

```csharp
private void SendConfirm(ushort? refMessageId)
```

---

- SendErr

  - Pošle error zprávu na server content chybové zprávy.

  - Parametry:

    - `messageId`: Identifikátor zprávy.
    - `errMsg`: Chybová zpráva.

```csharp
private void SendErr(ushort messageId, string errMsg)
```

---

- HandleLastBye

  - Odesílá poslední zprávu `BYE` na server při šetrném ukončení klienta.

```csharp
protected override void HandleLastBye()
```

## Manuální Testy

### Prostředí

Klient běží na Windows 11 WSL2 Ubuntu a Server je školní chat server pro IPK-CHAT.
Pro zachycení packetů jsem využil WireShark s IPK-CHAT pluginem.

### TCP test

V následujícím scénáři jsem se připojil na server skrze TCP a chvíli chattoval. Dále jsem se připojil do jiné chat room.
A nakonec jsem ukončil klienta pomocí `Ctrl + C`.

![tcp test](/docs/tcp_comms.png)

### UDP test

V následujícím scénáři jsem se připojil na server skrze UDP a chvíli chattoval. Dále jsem se připojil do jiné chat room.
A nakonec jsem ukončil klienta pomocí `Ctrl + C`.

![udp test](/docs/udp_comms.png)

### Command test

V následujícím scénáři jsem otestoval commandy, které jsem v předchozích testech ješté neotestoval.

![commands](/docs/tcp_utils.png)

### Graceful exit test

V tomto scénáři jsem testoval zda klient pošle `BYE` při ukončení programu pomocí `Ctrl + C` a `Ctrl + D`. U udp se ujistím, zě nepošle `BYE`, pokud není ve stavu  `AUTH`.

## Reference

- [1] Zadání projektu - `https://git.fit.vutbr.cz/NESFIT/IPK-Projects/src/branch/master/Project_2`
- [2] LLM pro generování kostry dokumentace tříd. - `https://github.com/features/copilot`
