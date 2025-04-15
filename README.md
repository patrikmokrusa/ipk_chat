# IPK-Projekt2

## Obsah

- [Popis](#popis)
- [Specifikace](#specifikace)
  - [Client obecně](#client-obecně)
  - [TCP komunikace](#tcp-komunikace)
  - [UDP komunikace](#udp-komunikace)
  - [Třída Message](#třída-message)
  - [Třída Automata](#třída-automata)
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
      - [`ParseByteArray`](#parsebytearray)
      - [`ParseMessage`](#parsemessage)
      - [`CreateUdpMessage`](#createudpmessage)
      - [`CreateTcpMessage`](#createtcpmessage)
      - [`SetToMalformed`](#settomalformed)
      - [Privátní metody](#privátní-metody)
    - [Poznámky](#poznámky)
  - [Dokumentace třídy `TcpClient`](#dokumentace-třídy-tcpclient)
    - [Atributy](#atributy-1)
    - [Konstruktor](#konstruktor-1)
    - [Metody](#metody-1)
      - [`Work`](#work)
      - [`SendMessage`](#sendmessage)
      - [`ReadMessage`](#readmessage)
      - [`HandleLastBye`](#handlelastbye)
      - [`SendError`](#senderror)
    - [Poznámky](#poznámky-1)
  - [Dokumentace třídy `UdpClient`](#dokumentace-třídy-udpclient)
    - [Atributy](#atributy-2)
    - [Konstruktor](#konstruktor-2)
    - [Metody](#metody-2)
      - [`Work`](#work-1)
      - [`PrintClientInfo`](#printclientinfo)
      - [`SendMessage`](#sendmessage-1)
      - [`ReadMessage`](#readmessage-1)
      - [`SendConfirm`](#sendconfirm)
      - [`SendErr`](#senderr)
      - [`HandleLastBye`](#handlelastbye-1)
    - [Poznámky](#poznámky-2)
- [Manuální Testy](#manuální-testy)
  - [Prostředí](#prostředí)
  - [TCP test](#tcp-test)
  - [UDP test](#udp-test)
  - [Command test](#command-test)
  - [Graceful exit test](#graceful-exit-test)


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

## Kompilace a spuštění

### Kompilace

Kompiluje se pomocí příkazu `make`.

### Spuštění

```text
./ipk-l4-scan {-h} [-t tcp/udp | --protocol tcp/udp] [-s "hostname/ip-address" | --server "hostname/ip-address"] [-p port | --port port] {-d ms | --delay ms} {-r retries | --retransmissions retries}
```

kde:

- `-h` / `--help` vypíše na stdout pomocné instrukce a terminuje program.

- `-t "tcp/udp"` / `--protocol "tcp/udp"` slouží pro výběr protokolu, přes který se má klient připojit k serveru.

- `-s "hostname/ip-address"` / `--server "hostname/ip-address"` výběr hostname nebo ip-address serveru, ke kterému se chceme připojit.

- `-p 4567` / `--wait 4567` výběr poutu serveru, přes který se chceme připojit.

- `-d 250` / `--delay 250` nastaví timeout hodnotu v ms, po kterou se čeká na odpověď při udp komunikaci. Defalult je 250 ms.

- `-r 3` / `--retransmissions 3` nastaví počet opakování zprávy při upd komunikaci. Default je 3.

Příklady spuštění:

```text
./ipk25-chat -t tcp -s 127.0.0.1

./ipk25-chat -t udp -s ipk.fit.vutbr.cz -p 10000
```

### Uživatelské příkazy

- `/auth {Username} {Secret} {DisplayName}` Přihlášení se k serveru. Pošle AUTH zprávu serveru a postará se o REPLY
- `/join {ChannelID}` Změna Chat roomky. Pošle zprávu JOIN a postará se o REPLY
- `/rename {DisplayName}` Změna lokálního jména.
- `/help` Vypíše pomoc.
- `/bye` Šetrně terminuje program.

## Struktura programu

### Přehled

- `Program.cs` : Driver program pro celý Client. Řeší pársování parametrů, implementuje event pro `Ctrl + C` a volání tříd pro samotnou tcp nebo udp komunikaci.

- Class `Message.cs` : Abstrakce zpráv pro IPK-CHAT protokol.

- Class `IClient.cs` : Interface pro Clienty.

- Class `ClientBase.cs` : Abstraktní třída, ze které třídy pro tcp a udp komunikaci dědí.

- Class `TcpClient.cs` : Třída sloužící pro samotnou TCP komunikaci. Hlavní for loop je v metodě `Work()`, která asynchronně spustí druhý loop pro čtení zpráv pomocí `StartReader()` a dále slouží jako vlákno pro příjem user inputu a posílání zpráv. Vlákno pro čtení zpráv zajišťuje příjem zpráv a kontrolu aktuálního stavu.

- Class `UdpClient.cs` : Třída sloužící pro samotnou TCP komunikaci. Hlavní for loop je v metodě `Work()`, která asynchronně spustí druhý loop pro čtení zpráv pomocí `StartReader()` a dále slouží jako vlákno pro příjem user inputu a posílání zpráv. Vlákno pro čtení zpráv zajišťuje příjem zpráv a kontrolu aktuálního stavu a odpovědi na ping.

- Class `Automata.cs` : Třída pro kontrolu aktuálního zprávu a nastavení očekávané zprávy.

---

### Dokumentace třídy `Message`

Třída `Message` slouží k reprezentaci a manipulaci zpráv v rámci IPK-CHAT protokolu. Obsahuje metody pro vytváření, parsování a validaci zpráv ve formátu TCP a UDP.

#### Atributy

- `Type` *(MessageTypes)*: Typ zprávy (např. `Auth`, `Join`, `Msg`, `Bye` atd.).
- `DisplayName` *(string?)*: Zobrazované jméno uživatele.
- `ReplyValue` *(bool?)*: Hodnota odpovědi (např. `true` pro úspěch, `false` pro neúspěch).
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

- **Parametry**:
  - `protocol` *(ProtocolType)*: Typ protokolu (`Tcp` nebo `Udp`).
  - `message` *(string?)*: Zpráva ve formátu TCP.
  - `byteMessage` *(byte[]?)*: Zpráva ve formátu UDP.

- **Popis**: Inicializuje instanci třídy `Message`. Pokud nejsou poskytnuty žádné zprávy, nastaví výchozí hodnoty.

#### Metody

##### `ParseByteArray`

```csharp
public void ParseByteArray()
```

- **Popis**: Parsuje zprávu ve formátu UDP z `_byteMessage` a nastaví odpovídající vlastnosti třídy.

- **Výjimky**:
  - `NullReferenceException`: Pokud `_byteMessage` je `null`.

---

##### `ParseMessage`

```csharp
public void ParseMessage()
```

- **Popis**: Parsuje zprávu ve formátu TCP z `_message` a nastaví odpovídající vlastnosti třídy.

- **Výjimky**:
  - `NullReferenceException`: Pokud `_message` je `null`.

---

##### `CreateUdpMessage`

```csharp
public byte[] CreateUdpMessage(string str, ushort messageId, string? displayName = "ForgotToSetName")
```

- **Parametry**:
  - `str` *(string)*: Obsah zprávy.
  - `messageId` *(ushort)*: Identifikátor zprávy.
  - `displayName` *(string?)*: Zobrazované jméno uživatele.

- **Popis**: Vytváří zprávu ve formátu UDP na základě vstupního řetězce.

- **Návratová hodnota**: Pole bajtů reprezentující zprávu.

---

##### `CreateTcpMessage`

```csharp
public string CreateTcpMessage(string str, string? displayName = "ForgotToSetName")
```

- **Parametry**:
  - `str` *(string)*: Obsah zprávy.
  - `displayName` *(string?)*: Zobrazované jméno uživatele.

- **Popis**: Vytváří zprávu ve formátu TCP na základě vstupního řetězce.

- **Návratová hodnota**: Řetězec reprezentující zprávu.

---

##### `SetToMalformed`

```csharp
public void SetToMalformed()
```

- **Popis**: Nastaví typ zprávy na `Malformed`, což indikuje, že zpráva je neplatná.

---

##### Privátní metody

- `CreateUdpMsgMessage(ushort messageId)`: Vytváří UDP zprávu typu `Msg`.
- `CreateUdpAuthMessage(ushort messageId)`: Vytváří UDP zprávu typu `Auth`.
- `CreateUdpByeMessage(ushort messageId)`: Vytváří UDP zprávu typu `Bye`.
- `CreateUdpJoinMessage(ushort messageId)`: Vytváří UDP zprávu typu `Join`.
- `CreateUdpConfirmMessage(ushort refMsgId)`: Vytváří UDP potvrzovací zprávu.
- `CreateUdpErrMessage(ushort refMsgId, string errStr, string displayName)`: Vytváří UDP chybovou zprávu.
- `GetVarLenMsgBytes(string str)`: Převádí řetězec na pole bajtů s proměnnou délkou.
- `GetMessageContent(int msgStart, string msg)`: Extrahuje obsah zprávy z řetězce.
- `GetByteMessageContent(int startIndex, byte[] msg, int indexOfData = 1)`: Extrahuje obsah zprávy z pole bajtů.
- `GetType(string s)`: Vrací typ zprávy na základě řetězce.
- `GetByteType(byte code)`: Vrací typ zprávy na základě bajtu.

#### Poznámky

- Třída podporuje jak TCP, tak UDP formáty zpráv.
- Obsahuje robustní metody pro validaci a parsování zpráv.
- Podporuje různé typy zpráv definované v `MessageTypes`.

### Dokumentace třídy `TcpClient`

Třída `TcpClient` implementuje klienta pro komunikaci přes TCP protokol. Dědí z třídy `ClientBase` a poskytuje metody pro odesílání a příjem zpráv, správu stavu klienta a zpracování zpráv.

#### Atributy

- `_stream` *(NetworkStream?)*: Síťový stream pro komunikaci se serverem.
- `IsRunning` *(bool)*: Indikuje, zda klient běží.
- `ByeSentFlag` *(bool)*: Indikuje, zda byla odeslána poslední zpráva `BYE`.
- `DisplayName` *(string)*: Zobrazované jméno uživatele.
- `Automata` *(Automata)*: Automat pro správu stavů klienta.
- `LastServerMessage` *(Message)*: Poslední zpráva přijatá ze serveru.

---

#### Konstruktor

```csharp
public TcpClient(string serverIp, int serverPort)
```

- **Parametry**:
  - `serverIp` *(string)*: IP adresa serveru, ke kterému se klient připojuje.
  - `serverPort` *(int)*: Port serveru, ke kterému se klient připojuje.

- **Popis**: Inicializuje TCP klienta s danou IP adresou a portem serveru.

---

#### Metody

##### `Work`

```csharp
protected override void Work()
```

- **Popis**: Hlavní pracovní metoda klienta. Připojuje se k serveru, spouští čtení zpráv a zpracovává vstupy od uživatele.

- **Chování**:
  - Připojí se k serveru pomocí IP adresy a portu.
  - Spustí čtení zpráv ze serveru pomocí metody `StartReader`.
  - Zpracovává vstupy od uživatele a odesílá je na server.
  - Pokud je detekován stav `End`, ukončí běh klienta.
  - Při ukončení zpracuje poslední zprávu `/bye`.

---

##### `SendMessage`

```csharp
public override void SendMessage(string message)
```

- **Parametry**:
  - `message` *(string)*: Zpráva, která má být odeslána na server.

- **Popis**: Odesílá zprávu na server. Zpráva je nejprve zpracována a validována. Pokud je zpráva neplatná nebo neočekávaná, není odeslána.

- **Chování**:
  - Vytvoří TCP zprávu pomocí třídy `Message`.
  - Validuje typ zprávy a kontroluje, zda odpovídá aktuálnímu stavu automatu (`Automata`).
  - Odesílá zprávu na server pomocí `StreamWriter`.

---

##### `ReadMessage`

```csharp
protected override void ReadMessage()
```

- **Popis**: Čte zprávy ze serveru a zpracovává je.

- **Chování**:
  - Čte zprávy ze serveru pomocí `StreamReader`.
  - Parsuje zprávy pomocí třídy `Message`.
  - Pokud je zpráva neplatná, odešle chybovou zprávu na server.
  - Aktualizuje stav automatu (`Automata`) na základě přijaté zprávy.
  - Pokud je detekován stav `End`, ukončí čtení.

---

##### `HandleLastBye`

```csharp
protected override void HandleLastBye()
```

- **Popis**: Odesílá poslední zprávu `BYE` na server při šetrném ukončení klienta.

---

##### `SendError`

```csharp
private void SendError(string message)
```

- **Parametry**:
  - `message` *(string)*: Chybová zpráva, která má být odeslána na server.

- **Popis**: Odesílá chybovou zprávu na server.

---

#### Poznámky

- Třída využívá třídu `Message` pro tvorbu a parsování zpráv.
- Automat (`Automata`) řídí přechody mezi stavy klienta.
- Při ukončení klienta je vždy odeslána zpráva `BYE`, pokud ještě nebyla odeslána.
- Chyby při čtení nebo zápisu jsou logovány na standardní chybový výstup.

### Dokumentace třídy `UdpClient`

Třída `UdpClient` implementuje klienta pro komunikaci přes UDP protokol. Dědí z třídy `ClientBase` a poskytuje metody pro odesílání a příjem zpráv, správu stavu klienta a zpracování zpráv.

#### Atributy

- `_messageIdCounter` *(ushort)*: Počítadlo identifikátorů zpráv.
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

- **Parametry**:
  - `serverIp` *(string)*: IP adresa serveru, ke kterému se klient připojuje.
  - `serverPort` *(int)*: Port serveru, ke kterému se klient připojuje.
  - `timeout` *(int)*: Maximální čas (v milisekundách) pro čekání na potvrzení zprávy.
  - `retryCount` *(int)*: Maximální počet pokusů o opětovné odeslání zprávy.

- **Popis**: Inicializuje UDP klienta s danou IP adresou, portem serveru, timeoutem a počtem opakování.

---

#### Metody

##### `Work`

```csharp
protected override void Work()
```

- **Popis**: Hlavní pracovní metoda klienta. Připojuje se k serveru, spouští čtení zpráv a zpracovává vstupy od uživatele.

- **Chování**:
  - Nastaví koncový bod serveru (`_endPoint`).
  - Spustí čtení zpráv ze serveru pomocí metody `StartReader`.
  - Zpracovává vstupy od uživatele a odesílá je na server.
  - Pokud je detekován stav `End`, ukončí běh klienta.
  - Při ukončení zpracuje poslední zprávu `BYE`.

---

##### `PrintClientInfo`

```csharp
public void PrintClientInfo()
```

- **Popis**: Vypisuje informace o klientovi, jako je cílová IP adresa, port, timeout a počet opakování.

---

##### `SendMessage`

```csharp
public override void SendMessage(string message)
```

- **Parametry**:
  - `message` *(string)*: Zpráva, která má být odeslána na server.

- **Popis**: Odesílá zprávu na server. Zpráva je nejprve zpracována a validována. Pokud je zpráva neplatná nebo neočekávaná, není odeslána.

- **Chování**:
  - Vytvoří UDP zprávu pomocí třídy `Message`.
  - Validuje typ zprávy a kontroluje, zda odpovídá aktuálnímu stavu automatu (`Automata`).
  - Odesílá zprávu na server a čeká na potvrzení.
  - Pokud potvrzení nepřijde v rámci timeoutu a maximálního počtu opakování, ukončí klienta.

---

##### `ReadMessage`

```csharp
protected override void ReadMessage()
```

- **Popis**: Čte zprávy ze serveru a zpracovává je.

- **Chování**:
  - Čte zprávy ze serveru pomocí UDP klienta (`_client.Receive`).
  - Parsuje zprávy pomocí třídy `Message`.
  - Pokud je zpráva neplatná, odešle chybovou zprávu na server.
  - Aktualizuje stav automatu (`Automata`) na základě přijaté zprávy.
  - Pokud je detekován stav `End`, ukončí čtení.

---

##### `SendConfirm`

```csharp
private void SendConfirm(ushort? refMessageId)
```

- **Parametry**:
  - `refMessageId` *(ushort?)*: Identifikátor zprávy, která má být potvrzena.

- **Popis**: Odesílá potvrzení přijaté zprávy na server.

---

##### `SendErr`

```csharp
private void SendErr(ushort messageId, string errMsg)
```

- **Parametry**:
  - `messageId` *(ushort)*: Identifikátor zprávy, která způsobila chybu.
  - `errMsg` *(string)*: Chybová zpráva.

- **Popis**: Odesílá chybovou zprávu na server.

---

##### `HandleLastBye`

```csharp
protected override void HandleLastBye()
```

- **Popis**: Odesílá poslední zprávu `BYE` na server při ukončení klienta.

---

#### Poznámky

- Třída využívá třídu `Message` pro tvorbu a parsování zpráv.
- Automat (`Automata`) řídí přechody mezi stavy klienta.
- Při ukončení klienta je vždy odeslána zpráva `BYE`, pokud ještě nebyla odeslána.
- Chyby při čtení nebo zápisu jsou logovány na standardní chybový výstup.
- Klient implementuje mechanismus potvrzení zpráv a opakování při selhání.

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
