#import "@local/elias:1.0.0" as my
#import "@preview/codly:1.3.0": *
#import "@preview/codly-languages:0.1.10": *
#import "@preview/cntopo:0.1.0": fletcher-shapes
#import "@preview/fletcher:0.5.8" as fletcher: diagram, edge, node

#let (
  server,
  monitor,
  switch,
  router,
  l3-switch,
  cloud,
  w-dual-ap,
) = fletcher-shapes(
  fill: blue,
  fill-inner: white,
  stroke-inner: white,
  stroke: blue.lighten(50%) + 2pt,
  flat: false,
)
#let node = node.with(width: 4em, height: 4em)

#let get-nested-raw(elem) = {
  if elem.func() == raw {
    return elem
  }
  else if elem.has("children") {
    for child in elem.children {
      let res = get-nested-raw(child)
      if res != none {
        return res
      }
    }
    
  }
  else if elem.has("body") {
    return get-nested-raw(elem.body)
  }
  else if elem.has("child") {
    return get-nested-raw(elem.child)
  }
  else {
    return none
  }
}

#show: codly-init

#show figure: it => {
  let raw = get-nested-raw(it)
  if raw != none and raw.has("lang") and raw.lang != none {
    codly( // codly style when code block language is specified ```<lang>
      inset: 0.30em,
      fill: none,
      zebra-fill: luma(240),
      number-format: (number) => [ #number ],
      // languages: codly-languages,
    )
  } else {
    codly( // codly style when code block language is not specified ```
      inset: 0.30em,
      fill: luma(240),
      zebra-fill: none,
      number-format: none,
      // languages: codly-languages,
    )
  }
  it
}

// Utnyttjande av mall från mitt paket som konfigureras med grejer mest för
// framsidan. All "content" efter mallen placeras sedan mellan Beteckningar och
// Referenser, där sidorna numreras 1, 2, 3, ... n
#show: my.template.report.project.with(
  lang: "sv",
  subject: "Project i datateknik, D0020E",
  title: "Projektrapport",
  subtitle: "Nr. 8: Automated Frequency Sweep Using an Oscilloscope\nGroup 1",
  authors: (
    (
      name: "Elias Olofsson",
      email: "oloeli-3@student.ltu.se"
    ),
    (
      name: "Sami Vuorijärvi",
      email: "samvuo-3@student.ltu.se",
    ),
    (
      name: "Mikael Baer",
      email: "mikbae-4@student.ltu.se",
    ),
  ),
  guide: (
    name: "Ulf Bodin"
  ),
  
  // här skriver man sammanfattningen
  abstract: none,
  
  picture: none
  // rect(image("images/card_game.jpeg"),
  //   height: 1fr, // ta upp återstående utrymme av framsidan
  //   inset: 0%, // inget mellanrum mellan ram och bild
  //   stroke: 8pt, // ramens tjocklek
  //   radius: 1% // runda hörnen likt ett Magic the Gathering kort :D
  // )
  ,
  
  bib: bibliography("../shared/bib.yml")
)

// Rama in alla bilder i hela rapporten.
// #show image: it => rect(it, inset: 0%, stroke: 2pt)

// Skala bilder på nått sätt (jag har glömt)
#set image(width: 100%)

#let phi = math.phi.alt

= Inledning