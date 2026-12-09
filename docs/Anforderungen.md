# VQC-Kalibrierzertifikat – Anforderungen

Ziel: Eine kleine Windows-Anwendung, die die Ergebnisdatei (`.txt`) einer VQC-Kalibriermessung
direkt einliest, auswertet und daraus zwei PDF-Dokumente erzeugt. Sie ersetzt die bisherige
Excel-Auswertung (`Kalibrierzertifikat.xlsx`, Blätter „Kalibrierprüfung“ und „Bericht“).

## 1. Technik

- C# / .NET 10, WinForms
- Auslieferung als **self-contained Single-File-EXE** (win-x64): läuft ohne Installation vom USB-Stick
- PDF-Erzeugung mit PDFsharp/MigraDoc **6.2.4** (letzte Version unter MIT-Lizenz).
  Ab Version 6.5.0 steht PDFsharp unter AGPL-3.0 bzw. einer kostenpflichtigen Lizenz und prüft zur Laufzeit
  einen Lizenzschlüssel. Die Version ist deshalb fest eingetragen und darf nicht ohne Lizenzklärung erhöht werden.

## 2. Eingabedatei

Beispiel: `Beispiele/Müller 01 mit Stengel.txt` (nicht im Git).

| Merkmal | Wert |
|---|---|
| Kodierung | Windows-1252 |
| Trennzeichen | `;` |
| Dezimaltrennzeichen | `,` |
| Zeilenende | CRLF |
| Kopfzeile | `Zeichnung;Pruefdatum;Uhrzeit;Sollwert;Istwert;Abw.` |
| Einheit | mm |
| Zeilen | 499 500 Messwerte (alle Paare von 1000 Löchern, 1000·999/2) |
| Sortierung | **unsortiert** |

- `Zeichnung`, `Pruefdatum` (TT.MM.JJJJ) und `Uhrzeit` (hh:mm) sind in allen Zeilen gleich.
- `Abw.` = Istwert − Sollwert (gerundet auf 1e-6 mm).
- Die Spalten „Zul.Abw.“ und „OK“ des Excel sind **nicht** in der Datei; die App berechnet sie.
- Fehlerhafte Zeilen (falsche Spaltenzahl, nicht lesbare Zahl) werden mit Zeilennummer gemeldet.

## 3. Berechnung

Identisch zur Excel-Vorlage (`Kalibrierzertifikat Vorlage.xlsx`):

| Größe | Formel |
|---|---|
| Zulässige Abweichung je Wert (mm) | `G(L) = (A_VQC + L/K_VQC − A_KMM − L/K_KMM) / 1000`, L = Sollwert in mm |
| OK je Wert | `|Abw.| ≤ G(L)` |
| Anzahl n | Anzahl Messwerte |
| Mittelwert | arithmetisches Mittel der Abw. |
| Standardabweichung s | Stichproben-Standardabweichung (Excel `STDEV.S`) |
| 1,96·s | nur informativ |
| **Score** | Anteil OK = Anzahl OK / n |
| **Status** | „Erfolgreich“ wenn Score ≥ Grenze, sonst „Nicht erfolgreich“ |

Standardparameter: A_VQC = 30 µm, K_VQC = 50, A_KMM = 2,2 µm, K_KMM = 300, Grenze = 95 %.

Bedeutung: zugesicherte Längenmessabweichung der VQC ±(30 + L/50) µm (VDI/VDE 2617) abzüglich der
Unsicherheit der Sollmaße (Koordinatenmessmaschine Zeiss ACCURA II) ±(2,2 + L/300) µm.

### 3.1 Auswertung nach Nennmaßbereichen (nur Detailbericht)

- Nennmaß = theoretischer Abstand zweier Lochmittelpunkte auf dem idealen Raster:
  `50 mm · √(i² + j²)` mit 0 ≤ i ≤ 39, 0 ≤ j ≤ 24 (Lochrasterblech 40 × 25, Raster 50 mm).
- Jeder Sollwert wird dem nächstgelegenen möglichen Nennmaß zugeordnet.
- Bereiche in 125-mm-Schritten nach Nennmaß („bis 125“, „bis 250“, …), bis zum größten vorkommenden Nennmaß.
  Ein Nennmaß genau auf der Grenze (z. B. 250) gehört zum unteren Bereich („bis 250“).
- Pro Bereich: n, Mittelwert, Standardabweichung, Anzahl OK, Anteil OK, kleinster/größter Sollwert.
- **Plausibilitätsprüfung:** ist die Zuordnung eines Sollwerts zum Nennmaß nicht eindeutig
  (Sollwert liegt nahe der Mitte zwischen zwei möglichen Nennmaßen), gibt die App eine Warnung aus.
- Bewusste Abweichung vom Excel: dort waren die Bereiche feste Zeilennummern in den sortierten Daten,
  wodurch gleiche Nennmaße auf zwei Bereiche verteilt wurden. Score und Status sind davon nicht betroffen.

### 3.2 Referenzwerte für Tests (Beispieldaten aus `Kalibrierzertifikat Vorlage.xlsx`)

| Größe | Wert |
|---|---|
| n | 499 500 |
| Anzahl OK | 239 537 |
| Score | 0,47955355355355356 |
| Mittelwert | 0,034338767643643867 mm |
| Standardabweichung | 0,068214716246285445 mm |
| Status | Nicht erfolgreich |

## 4. Bedienoberfläche

- Quelldatei über den Explorer-Dialog wählen.
- Eingaben je Prüfung (letzte Werte werden vorbelegt):
  Maschinentyp, Artikelnummer, Seriennummer, Kalibrierblech-Nr., Prüfer, Hinweiszeile 1, Hinweiszeile 2
  (Standard: „Maschine VQC12/20 / 125“, „Auflage wie bei Kalibrierung (W000)“).
- Ergebnis-Vorschau (n, Score, Status, Mittelwert, Std.-Abw.) vor dem Erzeugen.
- Button „Zertifikat erstellen“.
- Liste der zuletzt verarbeiteten Dateien mit Datum, Seriennummer, Score, Status; PDFs von dort öffnen.
- Einstellungsdialog.

## 5. Einstellungen

| Einstellung | Standard |
|---|---|
| A_VQC / K_VQC | 30 / 50 |
| A_KMM / K_KMM | 2,2 / 300 |
| Grenze Score | 95 % |
| Ausgabeordner | Ordner `Zertifikate` neben der EXE |
| Speicherort Einstellungen + Verlauf | neben der EXE |

## 6. Ausgabe

Zwei PDF-Dateien je Auswertung im Ausgabeordner:

| Datei | Inhalt |
|---|---|
| `<Seriennummer>_Prüfzertifikat.pdf` | Zertifikat im Layout des Excel-Blatts „Bericht“: Logo, Kopfdaten, Prüfaufgabe, erlaubte Abweichung, Ergebnis (n, Mittelwert, Std.-Abw., 1,96·s, Score, Status), Datum, Prüfer |
| `<Seriennummer>_Prüfzertifikat_Detail.pdf` | zusätzlich Tabelle nach Nennmaßbereichen und Streudiagramm Abweichung über Sollwert (mit Toleranzgrenzen) |

- Existiert einer der beiden Dateinamen bereits, wird für beide hochgezählt:
  `<Seriennummer>_Prüfzertifikat_2.pdf` und `<Seriennummer>_Prüfzertifikat_2_Detail.pdf`, dann `_3` usw.
- Detailbericht: Seite 1 Kopfdaten, Bewertungsgrundlage, Gesamtergebnis; Seite 2 Tabelle nach Nennmaßbereichen
  und Hinweise (Lesefehler, unsichere Nennmaß-Zuordnungen, abweichende Anzahl Messwerte);
  Seite 3 (quer) Streudiagramm mit Toleranzgrenzen und Mittelwert je Nennmaßbereich.
- Datum unten im Zertifikat = Erstellungsdatum; Prüfdatum = Datum aus der Quelldatei.
- Prüfaufgabe (fester Text): Lochrasterblech mit 40 × 25 Löchern, Rasterabstand 50 mm, Lochdurchmesser 10 mm.
  Messung aller möglichen Kombinationen von Lochmittelpunktabständen untereinander und Vergleich mit
  Messung mittels Koordinatenmessmaschine Zeiss ACCURA II.
- Der Text zur erlaubten Abweichung übernimmt die eingestellten Parameter.
