# 2026-11-30

## Frontend-idéer med AI
- Rutor med de olika instrumenten
	- Är de låsta?
	- Är de påslagna?
	- Klicka på mätresultat
		- Graf med frekvenssvep

## Hinder
- Lista med hinder skapad

## Kommunikation
	- USB krångligt för olika plattformar
	- TCP bättre
- Testa kommunikationen idag
- Köp in USB-nätverkskort

## Backlog
- Backlog skapad, men inte redo än
- Joakim sätter prioritet om ungefär 2 veckor

# 2026-11-23

- Labels
	- Basic/advanced interface
	- Urgent

- Visa bode plot
	- Amplitud
	- Fas

- Gränssnitt
	- Zoom
	- Klicka på frekvensgraf -> Visa tidsgraf
	- Tabell med överföringsfunktionsparametrar
		- Checkboxar för att pedagogsikt visa i graf

- Kolla SCPI-kommandon för Bodeplot

# 2026-11-11

## Plan
- Skapa produkt-backlog
- Identifiera olika beståndsdelar
- Flödesschema/UML-diagram
- Vilket/vilka språk/ramverk?
- Definera vad som krävs för att vara klar

## Aktivitetslogg
- Vad har hänt i veckan
- Transparent med AI-användning

## Backlog
- Joakim bestämmer prioritet på olika uppgifter

## Träffar
- Veckovisa möten
- Möten måndagar kl 9 från 23:e nov

## AI
- 3 AI spår
	- Ingen AI
	- Lite AI (1 av er)
	- Släppa loss AI (2 av er)

## Frågor
- Berätta om er själva
	- Programmeringsbakgrund?
	- Elektronikbakgrund?
		- E0013E parallellt
		- Elprogrammet på gymnasiet
	- Intressen?
		- Inbyggda system
		- Hårdvara

## Projektbeskrivning
- Automatiserat frekvenssvep med oscilloskop.
- Programmera oscilloskop med inbyggd signalgenerator att generera och mäta signaler (både fas och amplitud).
- Skapa användargränssnitt där man kan undersöka hur vågformen såg ut för de olika frekvenserna.
- Automatiskt räkna ut brytfrekvenser, passbandsförstärkning och passbandsrippel.
- Om tid finns kan mer komplicerade parametrar räknas ut, såsom fasmarginal och pedagogiskt illustreras i användargränssnittet.
- Det går även att komplicerade det hela genom att koppla in molntjänst och/eller visa data på mobilen.

## Info
- Oscilloskopsmodell: RTB22
- SCPI:    Standardsyntax för instrumentstyrning, textbaserat
- VXI-11:  Nätverksprotokoll för att skicka SCPI-kommandon
- USB TMC: USB-protokoll för att skicka SCPI-kommandon
- USB VCP: Virtuell com-port för att skicka SCPI-kommandon
- LTspice
- Analog filter wizard: https://tools.analog.com/en/filterwizard/
