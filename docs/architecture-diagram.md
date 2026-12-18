# Copilot Vibe Coded Architecture Diagram

This diagram describes the intended boundary between the circuit-scoped
`InstrumentManager`, the singleton `Monitor`, and the singleton
`InstrumentStateStore`. The store exists in the current code; the concrete
manager and monitor are proposed components and are not yet registered.

## Application Architecture

<!-- mermaid-checked: no \n, no em-dash/en-dash, no {} in labels, subgraphs are id["label"], arrows are -->|"label"|, all subgraphs closed by end, ids unique -->
```mermaid
flowchart TD
    subgraph ClientLayer["Client"]
        BrowserClient["Web browser"]
    end
    subgraph PresentationLayer["Presentation"]
        BlazorServer["Blazor Interactive Server"]
    end
    subgraph ApplicationLayer["Application services"]
        PageServices["Circuit scoped page services"]
        BackgroundServices["Hosted instrument monitoring"]
        SharedState["In-memory instrument state"]
    end
    subgraph DataLayer["Persistence"]
        EntityFramework["EF Core 11"]
        SqliteDb[("SQLite")]
    end
    subgraph HardwareLayer["Instrument boundary"]
        Hardware["TCP or USB instruments"]
    end

    BrowserClient -->|"interactive circuit over SignalR"| BlazorServer
    BlazorServer -->|"page calls"| PageServices
    PageServices -->|"state and subscriptions"| SharedState
    SharedState -->|"snapshot and updates"| PageServices
    PageServices -->|"page state updates"| BlazorServer
    BackgroundServices -->|"state subscription and reservations"| SharedState
    SharedState -->|"snapshot and changes"| BackgroundServices
    BackgroundServices -->|"reachability probes"| Hardware
    PageServices -->|"data access"| EntityFramework
    EntityFramework -->|"queries"| SqliteDb
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|---|---|---|---|
| Web application | ASP.NET Core and Blazor Interactive Server | .NET 11 | Hosts the app and interactive UI circuits |
| Application services | .NET dependency injection | .NET 11 | Scoped page operations and singleton shared state |
| Persistence | Entity Framework Core | 11.0.0 | Reads and writes application records |
| Database | SQLite | 11.0.0 provider | Persists users and measurement data |
| Instrument communication | RsInstrument package | 1.25.1 declared | Hardware communication dependency; monitor integration is pending |

### Data Storage & External Services

SQLite is accessed through EF Core for persisted application data. Instrument
runtime state is held separately in the in-memory singleton store and is
published to subscribers as snapshots and updates. There are no external APIs
in this flow. The project declares RsInstrument, but the proposed monitor and
its TCP or USB reachability checks are not yet implemented.

### Key Architectural Decisions

- Keep circuit and authentication concerns in the scoped `InstrumentManager`;
  the singleton `Monitor` and `InstrumentStateStore` remain circuit-agnostic.
- Use the store's snapshot-plus-update subscription for both the monitor and
  page-facing streams.
- Use reservations for state mutation. The monitor must not override an
  instrument in `InUse`; a measurement owner remains responsible for that state.

## Component Relationships

`InstrumentManager` is intended to be scoped per Blazor circuit. `Monitor` and
`InstrumentStateStore` are intended to be singletons. The diagram shows the
target collaboration; only the store and manager interface exist in the
current code.

<!-- mermaid-checked: no \n, no em-dash/en-dash, no {} in labels, subgraphs are id["label"], arrows are -->|"label"|, all subgraphs closed by end, ids unique -->
```mermaid
flowchart LR
    subgraph cPresentation["Presentation"]
        cPages["Instrument and measurement pages"]
    end
    subgraph cCircuitServices["Circuit scoped service"]
        cManager["InstrumentManager"]
    end
    subgraph cSingletonServices["Singleton services"]
        cMonitor["Monitor hosted service"]
        cStore["InstrumentStateStore"]
    end
    cPages -->|"operations and subscriptions"| cManager
    cManager -->|"insert, reserve, subscribe"| cStore
    cStore -->|"snapshot and ordered updates"| cManager
    cManager -->|"state updates over SignalR circuit"| cPages
    cMonitor -->|"subscribe and reserve updates"| cStore
    cStore -->|"snapshot and state changes"| cMonitor
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|---|---|---|---|
| Instrument pages | Presentation | Blazor components | Invoke page operations and render state updates |
| InstrumentManager | Application services | Scoped service, proposed | Handle page-facing operations and subscriptions; dispose circuit-owned subscriptions |
| Monitor | Application services | Hosted singleton, proposed | Observe instrument state, probe reachability, and publish status changes through reservations |
| InstrumentStateStore | Shared state | Singleton service | Own instrument state, atomic snapshots, ordered subscriber updates, and exclusive reservations |

### UML Class View

The class view makes the intended ownership and dependencies explicit. The
monitor's transport abstraction is proposed; it is not present in the current
source.

```plantuml
@startuml
skinparam classAttributeIconSize 0

interface IInstrumentManager
class InstrumentManager <<scoped>>
class Monitor <<hosted singleton>>
class InstrumentStateStore <<singleton>>
class InstrumentStateReservation <<nested lease>>
class Subscription <<snapshot and update stream>>
class InstrumentTransport <<proposed>>

InstrumentManager ..|> IInstrumentManager
InstrumentManager --> InstrumentStateStore : page operations and subscriptions
Monitor --> InstrumentStateStore : observes and updates state
Monitor --> InstrumentTransport : probes reachability
InstrumentStateStore *-- InstrumentStateReservation : issues exclusive leases
InstrumentStateStore --> Subscription : publishes snapshots and updates

note right of InstrumentStateStore
  ReserveAsync rejects InUse state.
  Active measurement owner holds its lease.
end note
@enduml
```

The manager should wrap `InstrumentStateStore.Subscribe()` for page use and keep
subscription lifetime scoped to the circuit. Store updates then flow through
the Blazor circuit to connected components. The monitor should subscribe once,
probe configured instruments, and update state only when it can acquire a
reservation; an `InUse` state is left to the measurement owner.
