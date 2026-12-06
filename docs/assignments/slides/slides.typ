#import "@preview/cetz:0.4.2"
#import "@preview/cetz-plot:0.1.3": chart
#import "@local/elias:1.0.0" as my

#import "@preview/touying:0.6.1": *
#import themes.university: *
#import "@preview/fletcher:0.5.8" as fletcher: node, edge
#import "@preview/numbly:0.1.0": numbly
#import "@preview/theorion:0.3.2": *
#import cosmos.clouds: *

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
  footer-a: self => "Group 16",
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
    institution: [Luleå University of Technology],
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
  
  Group 16 is me, Elias, as well as Sami and we have chosen PAMAP2 Physical Activity
  Monitoring as our dataset.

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

= Introduction

== Origin & purpose of classifier training

#speaker-note[
  #set text(size: 23.6pt) // manual resizing of speaker note text in order to fit
  
  The dataset originates from a project called PAMAP, supported by the funding
  initiative AAL. As part of the project, the researchers had 9 people wear
  monitoring equipment while performing 18 different physical activities.

  The equipment was 1 heart rate monitor and 3 inertial measurement units, or
  IMU:s pictured on the slide. These where worn over the wrist, chest and ankle,
  collecting acceleration, rotation and orientation data of each respective
  unit.

  The researchers had the subjects follow multiple schedules in order to
  classify the activities for separate occasions, but for simplicity, we are
  treating the recordings as one dataset, classifying all activities in one go.
]

#slide(composer: (1fr, 270pt))[
  - Test reference@algoritmer

  - Activity monitoring using sensors
    - 1 heart rate monitor
    - 3 inertial measurement units (IMU)
      - On wrist, chest and ankle
      - Measures:
        - Acceleration, gyro, magnetic field

  - *Objective:*
    - *Classify activity using sensor data*
][
  #grid(rows: (1fr, auto), align: horizon + center,
    image("../shared/images/local_architecture.svg"),
    image("../shared/images/local_architecture.svg"),
  )
]
== Activity distribution

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  The decision for 2 test subjects come from this plot, that show unbalance
  between activities and that each activity has not been performed by every
  subject.

  In order to get full activity coverage, while at the same time reserving
  around 20% of the data for testing, orange subject 2 and gray subject 8
  were selected for testing.

  Activity 9 and 11, which have only been performed by one subject, cannot be
  tested using our subject grouped method of testing and is therefore removed
  from the dataset in the cleaning step of preprocessing.

  And now, I will stop sharing for Sami to take over.
]

#slide(composer: (1fr,))[
  #figure(
    image("../shared/images/local_architecture.svg"),
    caption: [
      Duration each subject performed each activity
    ]
  )
]

= Training Classifiers

== Parameter tuning

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  We tuned the hyperparameters of each classifier as shown on this slide.
  
  We used GridSearchCV from `scikit-learn`, which performs an exhaustive
  search over a specified set of parameter values for each estimator.
  
  For the ensemble classifiers, we tuned both the base model’s hyperparameters
  and the ensemble’s own hyperparameters. The only exception is when MLP was
  the base model; in that case we only tuned the ensemble level,
  because the full joint search was too time-consuming.
]

#slide(composer: (1fr, 300pt, auto))[
  - *k-NN*:
    - k-value
    - weights
    
  - *SVM*:
    - kernel
    - C-value
    
  - *RF*:
      - $n$ estimators
      - max. features
      - max. depth
][
    - *DT*:
      - max. depth
      - min. samples (split)
      - min. samples (leaf)
      
    - *MLP*:
      - no. of HL, and neurons in each HL
      - alpha
      - activation function
][
  - *Bagging*:
    - $n$ estimators
    - max samples
    
  - *Boosting*:
    - $n$ estimators
    - learning rate
]

= Results

== Scoring

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  After tuning and training, all models were evaluated on the held-out test set.
  
  We used the F1-macro score as the primary metric. Which is the preferred metric
  for imbalanced data, which is what we have in this project. With F1-macro,
  every activity class contributes equally to the final score, regardless
  of how common or rare it is. This prevents the model from simply being rewarded
  for predicting only the most frequent classes and ignoring the rare ones.
]

#show table.cell.where(y: 0): strong
#show table: set text(size: 18pt)
#set table(inset: 3pt, stroke: .5pt)

#slide(composer: (1fr,))[
  #figure(
      table(columns: 4,
      inset: 6pt,
      table.header(
        [Classifier], [F1-Macro], [Accuracy], [Tuned values of hyperparameters]
      ),
      [Random Forest], [0.7675], [0.8138], [`n=60, depth=10`],
      [DT Boosting], [0.7133], [0.7640], [`n=200, learning_rate=1.0, depth=9`],
      [MLP Bagging], [0.7078], [0.7525], [`n=10, max_samples=1.0`],
      [k-NN Bagging], [0.7052], [0.7609], [`k=5, weights=distance, n=100, max_samples=0.7`],
      [k-NN], [0.6875], [0.7533], [`k=9, weights=uniform`],
      [MLP], [0.6822], [0.7111], [`hidden=(64,32), alpha=0.1, act=tanh`],
      [SVM Boosting], [0.6614], [0.7349], [`n=1, learning_rate=0.1, kernel=linear, C=10`],
      [SVM Bagging], [0.6313], [0.6828], [`kernel=poly, C=1, n=100, max_samples=1.0`],
      [SVM], [0.6189], [0.6774], [`kernel=poly, C=1`],
      [DT Bagging], [0.5908], [0.6345], [`n=10, depth=7, samples=0.7`],
      [Decision Tree], [0.4635], [0.4881], [`depth=9, criterion=entropy, min_samples_split=2, min_samples_leaf=5`],
      [MLP Boosting], [0.2899], [0.4284], [`n=300, lr=0.1`],
      [k-NN Boosting], [N/A], [N/A], [N/A],
    ),
    caption: [
      Scoreboard for trained classifiers, ordered by F1-Macro.
    ]
  )
]

== Winner: Random Forest

#speaker-note[
  #set text(size: 24pt) // manual resizing of speaker note text in order to fit

  Out of all the classifiers that we implemented and tested, Random Forest was
  the overall winner, achieving the highest F1-macro.
  
  However, if we look at the confusion matrix, we can see it still struggles with
  activities that are very similar to each other: those that occupy overlapping
  regions in the feature space.
  
  This has actually been a recurring issue throughout the project;
  where most of the other models also struggled with these similar-activity
  confusions.
]

#slide(composer: (auto, 1fr))[
  #figure(
    table(columns: 5,
      
      table.header(
        [Label], [Precision], [Recall], [F1-Score], [Support]
      ),

      [1], [1.000], [0.978], [0.989], [92],
      [2], [0.688], [0.862], [0.765], [87],
      [3], [0.606], [0.980], [0.749], [99],
      [4], [0.816], [0.984], [0.892], [126],
      [5], [0.811], [0.612], [0.698], [49],
      [6], [0.990], [1.000], [0.995], [98],
      [7], [1.000], [0.754], [0.860], [114],
      [10], [1.000], [0.478], [0.647], [136],
      [12], [0.927], [0.981], [0.953], [52],
      [13], [0.854], [0.953], [0.901], [43],
      [16], [0.935], [0.989], [0.961], [87],
      [17], [0.683], [0.933], [0.789], [120],
      [18], [0.000], [0.000], [0.000], [46],
      [19], [0.704], [0.695], [0.699], [82],
      [20], [0.469], [0.455], [0.462], [33],
      [24], [1.000], [0.854], [0.921], [41],

      table.hline(stroke: 1pt),

      [*Acc.*], [], [], [0.814], [1305],
      [*Macro*], [0.780], [0.782], [0.768], [1305],
      [*Weight*], [0.815], [0.814], [0.796], [1305],
    ),
    caption: [
      Classification report of winner.
    ]
  )
][
  #figure(
    image("../shared/images/local_architecture.svg"),
    caption: [
      Confusion matrix of winner.
    ]
  )
]

// stuff for references slides

#show: appendix // slides does not contribute to slide amount counter after this

#set heading(numbering: none) // don't number reference headings

= References <touying:unoutlined>

== References <touying:unoutlined> 

#show bibliography: set text(size: 17.8pt)

#bibliography("../shared/bib.yml", style: "ieee", title: none)
