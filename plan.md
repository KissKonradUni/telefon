# Prepaid Mobilfeltöltő Szerver – Megvalósítási Terv (C# + SQLite)

## 1. Stack

* Nyelv: C#
* Runtime: .NET (6 vagy újabb)
* Adatbázis: SQLite
* Konténer: Docker

### Könyvtárak / csomagok

* `Microsoft.Data.Sqlite` – SQLite kezelés
* (opcionális) `Dapper` – könnyebb SQL mapping
* beépített:

  * `System.Net.Sockets`
  * `System.Threading`
  * `System.Threading.Tasks`

---

## 2. Magas szintű architektúra

### Rétegek

1. **TCP Layer**

   * kapcsolat fogadás (`TcpListener`)
   * request/response kezelés

2. **Service Layer**

   * üzleti logika
   * tranzakció állapot kezelés

3. **Repository Layer**

   * SQLite műveletek
   * CRUD tranzakciókra

---

## 3. Protokoll terv

### 1. Teszt kérés

```sh
TEST <phone>
```

Válasz:

```sh
OK <transaction_id>
ERROR
```

---

### 2. Feltöltés

```sh
COMMIT <transaction_id> <phone> <amount>
```

Válasz:

```sh
OK
ERROR
```

---

### Validációk

* telefonszám formátum
* összeg ∈ {3000, 5000, 10000, 15000}
* transaction_id létezik és phone egyezik

---

## 4. Adatbázis séma

### transactions tábla

* id (TEXT, PRIMARY KEY)
* phone_number (TEXT)
* amount (INTEGER)
* status (TEXT) → PENDING / COMPLETED / FAILED
* created_at (DATETIME)

---

## 5. Szerver működés

### Indítás

* DB inicializálás
* `TcpListener` indítás

### Fő loop

* `AcceptTcpClientAsync()`
* minden kliens kezelése külön Task-ban

---

## 6. Threading modell

### Megközelítés

* async/await + .NET thread pool

### Feldolgozás

* kliens csatlakozik
* Task indul
* request olvasás
* feldolgozás
* válasz küldés

---

## 7. Tranzakció flow

### TEST

* ellenőrzés
* új rekord beszúrás (PENDING)
* transaction_id generálás

### COMMIT

* rekord lekérdezés
* validáció
* státusz frissítés (COMPLETED)

---

## 8. Concurrency kezelés

* rövid DB tranzakciók
* PRIMARY KEY + constraint-ek
* minden művelet külön connection-nel

---

## 9. Kliens (szimuláció)

* 3 külön kliens
* véletlen:

  * telefonszám
  * összeg
* lépések:

  * TEST
  * ha OK → COMMIT

---

## 10. Lekérdező kliens

```sh
LIST <phone>
```

Válasz:

* korábbi tranzakciók listája

---

## 11. Docker

### Tartalom

* .NET app
* SQLite file

### Egyszerű Dockerfile

* build stage
* runtime stage
* port expose

---

## 12. Extra (ha belefér)

* timeout kezelés
* hibás requestek logolása
* basic logging

---
