#import "@preview/cetz:0.4.2"
#import "@preview/cetz-plot:0.1.3": chart
#import "@local/elias:1.0.0" as my

#import "@preview/touying:0.6.1": *
#import themes.university: *
#import "@preview/fletcher:0.5.8" as fletcher: node, edge
#import "@preview/numbly:0.1.0": numbly
#import "@preview/theorion:0.3.2": *
#import cosmos.clouds: *

#set text(lang: "sv")

#show: show-theorion

#show link: it => {
  if type(it.dest) != label {
    set text(fill: rgb("#0000EE"))
    it
  } else {
    it
  }
}

#show cite: it => {
  set text(fill: color.eastern)
  if it.style != "apa" {
    super(it)
  } else {
    it
  }
}

#show figure: set text(size: 20pt)

// #show image: it => rect(it, inset: 0em, stroke: 5pt)

#show footnote.entry: it => {
  it
}

// #show footnote.entry: set text(size: 18pt)

// cetz and fletcher bindings for touying
#let cetz-canvas = touying-reducer.with(reduce: cetz.canvas, cover: cetz.draw.hide.with(bounds: true))
#let fletcher-diagram = touying-reducer.with(reduce: fletcher.diagram, cover: fletcher.hide)

#let piechart(data, scale: 1) = {
  let highlight-index = data.position(e => e.first().text.contains("vin"))
  
  cetz.canvas({
    let colors = gradient.linear(red, blue, green, yellow)
    chart.piechart(
      data,
      outset: highlight-index,
      label-key: 0,
      value-key: 1,
      radius: 2.0,
      stroke: none,
      slice-style: colors,
      inner-label: (content: "%", radius: 130%),
      outer-label: (content: none),
      legend: (
        position: "east",
        anchor: "west",
        orientation: ttb,
        offset: (1em, 0em),
      ),
    )
  })
}

#show: university-theme.with(
  aspect-ratio: "16-9",
  align: horizon,
  footer-a: self => "Grupp 1",
  // config-common(handout: true),
  config-common(new-section-slide-fn: none),
  config-common(show-notes-on-second-screen: right),
  config-common(
    frozen-counters: (theorem-counter,),
    // bibliography-as-footnote: bibliography(title: none, "bib.yml")
  ),  // freeze theorem counter for animation
  // config-common(bibliography-as-footnote: bibliography(title: none, "bib.yml")),
  config-info(
    title: [D0020E Projekt i datateknik],
    subtitle: [
      Nr. 8: Automated Frequency Sweep Using an Oscilloscope \
      Grupp 1
    ],
    authors: [
      #set text(size: 18pt)
      #grid(columns: 3, gutter: 4em,
      [
        Elias Olofsson \
        #link("mailto:oloeli-3@student.ltu.se")
      ],
      [
        Sami Vuorijärvi \
        #link("mailto:samvuo-3@student.ltu.se")
      ],
      [
        Mikael Baer \
        #link("mailto:mikbae-4@student.ltu.se")
      ],
    )
    ],
    date: datetime.today(),
    institution: [Luleå Tekniska Universitet],
  ),
)

#set heading(numbering: numbly("{1}.", default: "1.1"))

#speaker-note[
  Install #link("https://github.com/Cimbali/pympress")[pympress] that support
  these types of speaker notes: 
  - Arrow keys - change slide
  - P - pause timer
  - R - restart timer
  - B - turn off presentation view
  - S - swap windows for presentation and speaker view

  > _Play._

  Grupp 1 består av: Elias, Sami och Mikael.

  > _Double tap past content slide._
]

#title-slide()

== Contents <touying:hidden>

#speaker-note[
  > _Next slide immediately._
]

#components.adaptive-columns(outline(title: none, indent: 1em))

// #show heading.where(level: 1): set heading(numbering: none)
// #show heading.where(level: 2): set heading(numbering: x => x)

= Inledning

== Uppgiften

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Projektet som vi har tilldelats är:
  - Automatiserat frekvenssvep med hjälp av ett oscilloskop.

  Som många av oss har sett i elektroteknikkursen; så gäller det för bland annat
  filter och förstärkare, att de beter sig olika beroende på frekvensen.
  
  För att förstå hur de fungerar behöver mätning göras över ett intervall av
  frekvenser, och för respektive frekvens mäts amplitud och fas.
  
  Resultatet från mätningen presenteras ofta i ett så kallat Bode diagram.
]

#slide(composer: (1fr))[
  Automatiserat frekvenssvep m.h.a. ett oscilloskop.

  #figure(
    image("../shared/images/low_pass_bode_plot.png"),
  )
][
  #grid(rows: (1fr, auto), align: horizon + center,

  )
]

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  För själva mätningen används oscilloskop, vilken ställs in på att generera en
  utsignal, exempelvis en sinusfunktion med önskad amplitud och frekvens, som
  matas till kretsen som ska analyseras.
  
  Sedan mäts utsignalen från filtret med hjälp av oscilloskopets prober, och
  utsignalens värden kan avläsas från instrumentets display.

  Detta upprepas för ett antal olika frekvenser, där all avläst data noteras i
  exemeplvis ett kalkylark, för att sedan generera Bode diagrammet.

  Mycket av detta är manuellt, tidskrävande arbete, och den processen avser
  projektet att automatisera.
]

#slide(composer: (1fr, 270pt))[
  - Oscilloskopen vi använder i E0013E
   - Automation av det vi kommer göra i labb 4 imorgon
  - I dagsläget måste frekvens ställas in manuellt, avläsa utdata,
    och föra in det i ett kalkylark eller motsvarande, för att sedan generera
    Bode diagrammen.

][
  #grid(rows: (1fr, 1fr), align: horizon + center,
    image("../shared/images/rtb22_front.jpg", width: 100%),
    image("../shared/images/rtb22_back.jpg", width: 100%),
  )
]

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Vilken funktionalitet finns redan?

  Många oscilloskop har inbyggd funktionalitet för att utföra frekvenssvep,
  vilket också RTB22 instrumenten här på LTU har.

  Men funktionen för att generera Bode diagram verkar ofta vara ett tillägg som
  innebär en extra kostnad. RTB22 instrumenten här på LTU saknar den funktionen.

  Kommunikation med oscilloskopen är möjligt genom USB och Ethernet. SCPI som är
  "standardkommandon för programmerbara instrument".

]

#slide(composer: (1fr, 270pt))[
  - Vilken funktionalitet finns redan?
    - Finns inbyggt frekvenssvep i många oscilloskop, så även i RTB22 oscilloskopen
      här på LTU.
    - Bode plot funktionalitet ofta tillval mot extra kostnad. LTU:s RTB22 saknar
      Bode plot funktionalitet.
    - SCPI kommunikation via USB/Ethernet på baksidan
]



== Produktmål

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Produktmål:
  - Utveckla en mjukvaruapplikation som möjliggör automatiserade
    frekvenssvarsmätningar med hjälp av ett oscilloskop som har inbyggd
    signalgenerator.

  Applikationen ska:

  - Automatiskt generera signaler över ett användardefinierat
    frekvensintervall samt mäta amplitud och fas vid varje mätning.
]

#slide(composer: (1fr))[
  *Utveckla en mjukvaruapplikation som möjliggör automatiserade
  frekvenssvarsmätningar med hjälp av ett oscilloskop som har inbyggd
  signalgenerator.*

    Applikationen ska:

  - Automatiskt generera signaler över ett användardefinierat
    frekvensintervall samt mäta amplitud och fas vid varje mätning.
]

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Applikationen ska även:
  - Automatiskt beräkna brytfrekvens, passbandsförstärkning och
    passbandsrippel.
]

#slide(composer: (1fr))[
  Applikationen ska:

  - Automatiskt beräkna relevanta filterparametrar: brytfrekvenser,
    passbandsförstärkning och passbandsrippel.

    #figure(
      image("../shared/images/bandpass_bode_plot.png", width: 63%),
    )
]

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Slutligen ska applikationen:
  - Ha ett interaktivt användargränssnitt, där användaren kan visualisera och utforska vågformer vid olika frekvenser.
    - Exempelvis om man klickar på en frekvens i Bode diagrammet, ska tidsgrafen
      för den valda frekvensen visas.
]

#slide(composer: (1fr))[
  Applikationen ska:
    
  - Ha ett interaktivt grafiskt användargränssnitt där användaren kan visualisera
    och utforska vågformer vid valda frekvenser.

    #figure(
      image("../shared/images/time_domain_graph.png"),
    )
]








= Arkitektur

== Ramverk & Versioner

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Vi har valt att bygga projektet i senaste versionen av .NET med webb-ramverket
  Blazor, vilket innebär att C\# används som språk längs hela teknikstacken.
  Blazor stödjer rendering på serversidan, men också klientsidan via
  WebAssembly, men då offline-stöd inte är aktuellt för detta projekt har vi
  valt interaktiv rendering på serversidan, vilket innebär att ramverket
  upprättar en WebSocket anslutning mellan servern och varje webbläsarflik
  navigerad till appen. Detta möjliggör realtidskommunikation, vilket är
  nödvändigt för att servern ska kunna skicka instrument status uppdateringar
  till alla klienter.
  
  Vi delar upp projektet i 2 etapper, Enkel version och Avancerad version, för
  att öka våra chanser att nå resultat även om vi inte skulle hinna med allt.
]

#slide(composer: (1fr, 270pt))[
  - *Vald teknikstack*
    - Språk: .NET 11 med C\# 15
    - Ramverk: Interactive SSR med Blazor
    - Tvåvägskommunikation via WebSocket
  - *Projektet delas upp i 2 etapper*
    - Enkel version
      - Hostas lokalt #math.arrow En användare
      - Instrumentkommunikation via USB
    - Avancerad version
      - Hostas i moln #math.arrow Flera användare
      - Instrumentkommunikation via TCP
][
  #grid(rows: (1fr, 1.5fr, auto), align: horizon + center,
    image("../shared/images/dotnet_logo.svg"),
    image("../shared/images/blazor_logo.svg"),
    [Blazor Logotyp]
  )
]

== Enkel version

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  Den enkla versionen innebär att appen kompileras till en `.exe` fil som
  användaren får ladda ner och köra på sin egen dator. Webbappen är då isolerad
  till användarens dator och nås via en localhost port genom användarens
  webbläsare. Blazor håller en WebSocket anslutning öppen mot varje flik
  användaren har öppen för att möjliggöra realtidskommunikation, genom vilken
  servern skickar uppdateringar till webbläsarflikens DOM. Via .NET:s
  abstraktionslager för databas kommunikation, Entity Framework Core, lagras
  appens data i en SQLite databas i användarens filsystem. Kommunikation med
  oscilloskop sker via en direktansluten USB kabel till användarens dator.
  Förhoppningen är att användaren inte ska behöva installera något utöver appens
  `.exe` fil.
  
  // Men risk finns att USB anslutningen visar sig vara ett
  // problem.
]

#slide(composer: (1fr,))[
  #figure(
    image("../shared/images/simple_architecture.drawio.svg", width: 80%),
  )
]

== Avancerad version

#speaker-note[
  #set text(size: 23.5pt) // manual resizing of speaker note text in order to fit

  Om tid återstår vidareutvecklas webbappen, genom att flytta den till att
  hostas som en instans i en Docker container i LTU:s datacenter, istället för
  enskilda instanser på varje användares dator. Detta innebär att kommunikation
  med oscilloskopen behöver ske via TCP anslutning över Ethernet, men det
  betyder samtidigt att appen kan styra flera oscilloskop samtidigt, genom att
  koppla upp dem på LTU:s nätverk. Kommunikation mellan server och klienter
  förblir densamma, via WebSocket anslutning, med skillnaden att användare i
  detta utförande navigerar till en extern URL, samt att de kan se varandra då
  appen nu är online. Tack vare EF Core förblir även databaskommunikationen
  densamma, detta även om implementationen byts till en mer avancerad typ
  såsom Postgres i separat Docker container.
]

#slide(composer: (1fr,))[
  #figure(
    image("../shared/images/advanced_architecture_slides.drawio.svg"),
  )
]

= AI-användning och DoD

== Gruppens AI-användning

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Gruppen har i samråd med PO beslutat att använda "ganska mycket AI".
]

#slide(composer: (1fr))[
  Gruppen har i samråd med PO beslutat att använda "ganska mycket AI".
]

== Definition of Done

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit

  Definition of Done:
  
  - Granskad av en annan medlem.
  - Testerna passerar.
  - Körs i demomiljön utan felmeddelanden. 
]

#slide(composer: (1fr))[
  - Granskad av en annan medlem.
  - Testerna passerar.
  - Körs i demomiljön utan felmeddelanden.
]

= Planering av sprint 1

== Problem och risker

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  - Inget som hindrar arbetet just nu.

  - Problem/risker:
    - Avancerad version delvis beroende av andra parter än gruppen,
      eftersom oscilloskopen behöver kopplas upp mot LTU:s nätverk.
    - Systemet kan dock testas genom att själv skapa ett mindre nätverk
      med en switch.
]

#slide(composer: (1fr,))[
  - Hinder:
    - Inget som hindrar arbetet just nu.

  - Problem/risker:
    - Avancerade versionen delvis beroende av andra parter än gruppen,
      eftersom oscilloskopen behöver kopplas upp mot LTU:s nätverk.
    - Systemet kan dock testas genom att själv skapa ett mindre nätverk
      med en switch.
]

= Utvecklingsmiljö och kodrepo

== Körbar kod

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  - Hittills framtagen körbar kod:
    - Första test av kommunikation med oscilloskop utfört.
      - Vi har (m.h.a. AI-genererad kod) lyckats köra ett första frekvenssvep
        och fått ut värden.
      - Tyvärr ingen demonstration pga. avsaknad av oscilloskop.
  - Arbete med frontend påbörjat. Visas tillsammans med kodrepot och
    backlog.
]

#slide(composer: (1fr,))[
  - Hittills framtagen körbar kod:
    - Första test av kommunikation med oscilloskop utfört.
      - Vi har (m.h.a. AI-genererad kod) lyckats köra ett första frekvenssvep
        och fått ut värden.
      - Tyvärr ingen demonstration pga. avsaknad av oscilloskop.
    - Arbete med frontend påbörjat. Visas tillsammans med kodrepot och
      backlog.
]










//= Exempel från förr
//
//
//== Parameter tuning
//
//#speaker-note[
//  #set text(size: 24pt) // manual resizing of speaker note text in order to fit
//]
//
//#slide(composer: (1fr, 300pt, auto))[
//  - *k-NN*:
//    - k-value
//    - weights
//    
//  - *SVM*:
//    - kernel
//    - C-value
//    
//  - *RF*:
//      - $n$ estimators
//      - max. features
//      - max. depth
//][
//    - *DT*:
//      - max. depth
//      - min. samples (split)
//      - min. samples (leaf)
//      
//    - *MLP*:
//      - no. of HL, and neurons in each HL
//      - alpha
//      - activation function
//][
//  - *Bagging*:
//    - $n$ estimators
//    - max samples
//    
//  - *Boosting*:
//    - $n$ estimators
//    - learning rate
//]
//
//== Scoring
//
//#speaker-note[
//  #set text(size: 24pt) // manual resizing of speaker note text in order to fit
//]
//
//#show table.cell.where(y: 0): strong
//#show table: set text(size: 18pt)
//#set table(inset: 3pt, stroke: .5pt)
//
//#slide(composer: (1fr,))[
//  #figure(
//      table(columns: 4,
//      inset: 6pt,
//      table.header(
//        [Classifier], [F1-Macro], [Accuracy], [Tuned values of hyperparameters]
//      ),
//      [Random Forest], [0.7675], [0.8138], [`n=60, depth=10`],
//      [DT Boosting], [0.7133], [0.7640], [`n=200, learning_rate=1.0, depth=9`],
//      [MLP Bagging], [0.7078], [0.7525], [`n=10, max_samples=1.0`],
//      [k-NN Bagging], [0.7052], [0.7609], [`k=5, weights=distance, n=100, max_samples=0.7`],
//      [k-NN], [0.6875], [0.7533], [`k=9, weights=uniform`],
//      [MLP], [0.6822], [0.7111], [`hidden=(64,32), alpha=0.1, act=tanh`],
//      [SVM Boosting], [0.6614], [0.7349], [`n=1, learning_rate=0.1, kernel=linear, C=10`],
//      [SVM Bagging], [0.6313], [0.6828], [`kernel=poly, C=1, n=100, max_samples=1.0`],
//      [SVM], [0.6189], [0.6774], [`kernel=poly, C=1`],
//      [DT Bagging], [0.5908], [0.6345], [`n=10, depth=7, samples=0.7`],
//      [Decision Tree], [0.4635], [0.4881], [`depth=9, criterion=entropy, min_samples_split=2, min_samples_leaf=5`],
//      [MLP Boosting], [0.2899], [0.4284], [`n=300, lr=0.1`],
//      [k-NN Boosting], [N/A], [N/A], [N/A],
//    ),
//    caption: [
//      Scoreboard for trained classifiers, ordered by F1-Macro.
//    ]
//  )
//]
//
//== Winner: Random Forest
//
//#speaker-note[
//  #set text(size: 24pt) // manual resizing of speaker note text in order to fit
//]
//
//#slide(composer: (auto, 1fr))[
//  #figure(
//    table(columns: 5,
//      
//      table.header(
//        [Label], [Precision], [Recall], [F1-Score], [Support]
//      ),
//
//      [1], [1.000], [0.978], [0.989], [92],
//      [2], [0.688], [0.862], [0.765], [87],
//      [3], [0.606], [0.980], [0.749], [99],
//      [4], [0.816], [0.984], [0.892], [126],
//      [5], [0.811], [0.612], [0.698], [49],
//      [6], [0.990], [1.000], [0.995], [98],
//      [7], [1.000], [0.754], [0.860], [114],
//      [10], [1.000], [0.478], [0.647], [136],
//      [12], [0.927], [0.981], [0.953], [52],
//      [13], [0.854], [0.953], [0.901], [43],
//      [16], [0.935], [0.989], [0.961], [87],
//      [17], [0.683], [0.933], [0.789], [120],
//      [18], [0.000], [0.000], [0.000], [46],
//      [19], [0.704], [0.695], [0.699], [82],
//      [20], [0.469], [0.455], [0.462], [33],
//      [24], [1.000], [0.854], [0.921], [41],
//
//      table.hline(stroke: 1pt),
//
//      [*Acc.*], [], [], [0.814], [1305],
//      [*Macro*], [0.780], [0.782], [0.768], [1305],
//      [*Weight*], [0.815], [0.814], [0.796], [1305],
//    ),
//    caption: [
//      Classification report of winner.
//    ]
//  )
//][
//  #figure(
//    image("../shared/images/simple_architecture.drawio.svg"),
//    caption: [
//      Confusion matrix of winner.@algoritmer
//    ]
//  )
//]

// stuff for references slides

// #show: appendix // slides does not contribute to slide amount counter after this

// #set heading(numbering: none) // don't number reference headings

// = References <touying:unoutlined>

// == References <touying:unoutlined> 

// #show bibliography: set text(size: 17.8pt)

// #bibliography("../shared/bib.yml", style: "ieee", title: none)
