# MERIDIAN STATION FOUNDATION 1.0

**Date:** 13 December 2026  
**Status:** SERVER LOGICAL IMPLEMENTATION IN PROGRESS / BUILD AND RUNTIME VALIDATION PENDING — Unity integration reserved for final stage  
**Branch:** `design/meridian-station-foundation-1-0`  
**Scope:** add the approved Meridian station work to the canonical roadmap and define the first station-design stage without changing the existing Helios body catalog or inventing physical dimensions.

## 1. Roadmap update

The New Eden local orbital layer remains the planetary transport gate. Meridian is explicitly recorded as required infrastructure for completing the New Eden transport/economic loop, not as a decorative model or a later optional station expansion.

The roadmap now breaks this work into:
1. station architecture and physical layout;
2. functional docking core;
3. NPC station operations;
4. station services and logistics;
5. EGO integration and end-to-end acceptance.

The later expansion of the wider Helios system remains behind the existing roadmap gates. This update does not authorize multiplying stations or implementing full-system orbital mechanics.

## 2. Approved station requirements

The following user-approved requirements are treated as project constraints:

- Meridian is a stationary toroidal megastation. No rotating residential ring.
- Target maximum capacity: **up to 1,000 ships simultaneously across the entire station**, including all internal and external docking complexes. This is a maximum, not a target occupancy.
- The station must support small, medium and large vessels, including frigates, cruisers, heavy cargo ships, capital-tonnage ships (КБТ), carriers and dreadnoughts.
- Large vessels require suitable heavy-duty berths. No berth quotas or per-class slot counts are approved yet.
- NPC station services perform dispatch, docking operations, cargo handling, technical service and security. NPC vessels must be able to arrive, dock, receive service, load/unload and depart autonomously.
- Dock assignment, reservations, queues, approach and docking completion must be server-authoritative. Busy, faulty or reserved berths cannot be double-assigned. State must survive reconnect and server restart.
- The player remains aboard a ship. Changing ships is requested through EGO; no walking through station interiors is required.
- EGO is the player's primary task interface. It interprets requests, evaluates current world state, plans and reports actions, and requests confirmation where appropriate. Authoritative game services and NPC operations execute the actual transactions.
- The first implementation should be deliberately simple and extensible. Detailed interior walking, rotating habitats, per-container rigid-body simulation and high-fidelity simulation of every NPC are not first-version requirements.
- A future social area may be supported by the architecture, but it is not part of the first implementation.

## 3. Existing repository evidence

Source inspected: `Assets/Scripts/PlanetStart.Orbit.cs` on the base design snapshot.

- `OrbitalDestinations[]` already contains Meridian as a transport/trade destination.
- `BuildOrbit()` invokes `BuildStation()`.
- `BuildStation()` constructs a visible station from primitive Unity geometry: central modules, panels, structural elements and solar wings.
- The existing implementation is a visual scene object. The inspected method does not establish a functional berth registry, class-compatible docking, traffic controller, queue, server authority, persistence, station NPC services, cargo operations or a verified 1,000-ship capacity.
- The current model does not yet demonstrate the approved stationary toroidal megastation layout. It must be treated as an existing visual starting point, not as a proven physical layout or as a final design.

No source code, Unity scene, body catalog, orbital coordinate or runtime behavior was changed in this documentation task.

## 4. Stage 5.1 — physical architecture and layout audit

The first design task is to produce a dimensioned or parametrically dimensionable station layout based on explicit ship-envelope assumptions, safety clearances and traffic separation. Do not select arbitrary dimensions before collecting those inputs.

The layout must account for these functional zones:

1. **Central command core** — station command, traffic control and shared service systems.
2. **Stationary toroidal structural body** — the primary fixed megastructure; no rotating ring.
3. **Internal docking complex** — small and medium ships, with controlled arrival/departure flow.
4. **Internal large-vessel docking halls** — large vessels and heavy cargo ships, fully enclosed within the station's structural envelope.
5. **Dedicated heavy berths** — КБТ, carriers and dreadnoughts, physically separated from small-ship traffic.
6. **Cargo terminals and storage** — receiving, sorting, temporary holding, loading and unloading.
7. **Technical service complex** — inspection, repair, refuelling and maintenance.
8. **Power and utilities** — power generation/distribution and station-wide life-support/service infrastructure at the appropriate abstraction level.
9. **NPC operational services and security** — work areas and functional service ownership, without requiring fully explorable interiors in v1.
10. **Future expansion interfaces** — optional social area and additional modules without forcing a redesign of the core.

The design must demonstrate how up to 1,000 ships can be accommodated in aggregate. It must not simply multiply a generic docking-slot count. The capacity study must use vessel classes/envelopes and distinguish physical berth capacity from traffic throughput. No per-class berth allocation is approved; derive candidate allocations only as clearly labeled alternatives for later user review.

## 5. EGO and station service contract

The station should expose authoritative, queryable operations and state to EGO, including:
- station identity, service availability and access restrictions;
- current berth availability, compatibility, reservations and queue estimates;
- ship identity/class/size and docking state;
- cargo manifests, storage capacity and handling status;
- service quotes, repair/refuelling status and completion estimates;
- market quotes, trade restrictions, fees and delivery/route estimates;
- operation progress, failures and recovery state.

EGO is not the authority for inventory, prices, berth ownership or physical state. It plans and coordinates; server-side services validate and commit; NPC station systems execute operational work. High-value or irreversible operations require player confirmation according to the project's confirmation policy.

## 6. Open design inputs — do not invent

The following remain unresolved and must be obtained from repository evidence, calculations or explicit user approval:
- reference ship dimensions/envelopes for each supported class;
- safety clearances and approach corridors;
- exact torus major/minor radii, structural thickness and station scale;
- total berth count and per-class allocation;
- number and geometry of heavy berths;
- cargo throughput and storage volumes;
- station population and NPC staffing numbers;
- power, fuel and maintenance budgets;
- exact station orbit/keeping model and local approach reference frame.

The 1,000-ship total is approved as a maximum capacity. It does not imply 1,000 berths of one common size or permanent full occupancy.

## 7. First-stage deliverables and acceptance

Stage 5.1 is ready for review when it contains:
- an audit of the existing Unity station hierarchy and geometry;
- a proposed top-level physical layout showing all functional zones and traffic separation;
- a vessel-class envelope matrix with clearly sourced or explicitly provisional assumptions;
- a capacity calculation demonstrating a plausible aggregate ceiling of up to 1,000 simultaneous ships;
- a distinction between internal berths, external berths and heavy berths;
- an expansion strategy that preserves the stationary toroidal form;
- an explicit list of unresolved values requiring user approval.

Acceptance of the layout is a separate user decision. No code implementation, station dimensions, class quotas or final berth counts are approved by this report.

## 8. Verification limits

This is a documentation and source-inspection task only. No Unity Editor session, C# compilation, Play Mode, Windows Player build, Android build, server simulation or performance/capacity test was run. The station is **not** claimed to be physically implemented or operational.


## 9. Initial physical layout candidate 0.1 — for review, not approved

The first layout candidate uses the approved stationary toroidal form as the main structural and circulation body. It is intentionally expressed as functional adjacency, not as a dimensioned engineering drawing.

### 9.1 Top-level arrangement

- **Central axis / core:** command, station coordination, communications and shared control services. The core is connected to the toroidal body through structural/service connections; it is not a rotating habitat.
- **Toroidal body:** primary fixed station structure. It carries the general station circulation, common services and the internal docking complex.
- **Inner-side docking sector:** candidate location for small and medium ships. It should use multiple independently controlled docking groups so arrivals and departures do not block the entire inner circulation path.
- **Outer-side docking sector:** candidate location for large frigates, cruisers and heavy cargo vessels. Berths are separated into independently controlled groups.
- **Heavy-vessel extensions:** candidate external arms or dedicated docking platforms outside the main torus envelope for КБТ, carriers and dreadnoughts. These must have isolated approach/departure corridors and must not cross the small-ship approach lanes.
- **Cargo and industrial sector:** cargo terminals, staging storage, loading/unloading interfaces and freight transfer. Place it adjacent to large-vessel cargo berths and connect it to station storage without routing freight through passenger/small-ship docking flows.
- **Technical service sector:** repair, refuelling and maintenance interfaces placed near appropriate berth groups. Heavy-vessel service access must be possible without occupying ordinary small-ship berths.
- **Power and utilities:** distributed service nodes along the toroidal body with protected trunk connections to the central core and high-demand docking/industrial sectors.
- **NPC service/control locations:** dispatch, berth operations, cargo, technical service and security are assigned to functional station systems and NPC roles. These do not require explorable crew interiors in v1.

### 9.2 Traffic separation

1. Small/medium ship traffic uses its own approach, holding and docking lanes.
2. Large ship traffic uses a separate outer approach and dedicated berth groups.
3. КБТ, carriers and dreadnoughts use heavy-vessel corridors and dedicated external berths.
4. Freight transfer routes connect cargo berths to storage/terminals without crossing passenger transfer flows.
5. The station traffic service reserves berths before a ship commits to final approach. A ship without a valid reservation remains in a controlled holding state.
6. Emergency, disabled-ship and security response paths must remain clear of routine traffic.

### 9.3 Capacity principle

The 1,000-ship ceiling is an aggregate occupancy constraint across all berth groups. Capacity must be calculated from actual vessel envelopes, required clearance, berth geometry, safe approach paths, service access and traffic throughput. The layout must not assume 1,000 equal-sized berths. No numerical berth distribution is proposed in this candidate.

### 9.4 Questions for the next design pass

- Confirm whether the heavy-vessel external platforms should be connected by fixed structural arms or be arranged as independent dock modules attached to the torus.
- Determine reference envelopes for each ship class from existing ship specifications before setting dimensions.
- Audit whether the current station mesh can be retained as a central-core/visual seed or should be rebuilt around the toroidal body.

This candidate is a starting arrangement for review. It does not change the approved toroidal form, but its exact sector positions and heavy-dock attachment method remain provisional.

## 10. User-approved physical layout decision — all ships dock inside

**APPROVED by the user on 13 December 2026:** all ships, including КБТ, carriers and dreadnoughts, are accommodated **inside the station**. There are no external docking platforms or exposed heavy-vessel berths in the approved concept. This is intended to simplify the station's overall construction.

This decision supersedes the earlier candidate in sections 9.1–9.4 wherever it proposed external heavy-vessel arms/platforms or external docking sectors. Those proposals are not approved and must not be carried forward as the target layout.

Updated design constraints:
- Keep the stationary toroidal megastation form.
- Integrate all docking and hangar volumes into the station's enclosed structural envelope.
- Provide differentiated internal docking halls/berths for small, medium, large and heavy vessels. "Inside" does not mean one universal hangar or equal-sized berths.
- Heavy ships require internal halls and access openings sized for the largest supported vessel, with dedicated internal maneuvering and service clearances.
- Separate traffic by vessel class inside the station; prevent heavy-vessel movements from blocking small/medium docking and cargo flows.
- Approach and entry geometry must allow ships to pass through the station's controlled access interfaces and reach their assigned internal berth. The exact entry arrangement, hangar geometry, dimensions and internal traffic topology remain to be established by the physical-layout audit.
- Preserve the approved aggregate maximum of up to 1,000 simultaneously docked ships across the whole station. No class quotas or berth counts are implied by this decision.

The simplification is structural: docking capacity is housed within one integrated station envelope rather than relying on separate external dock structures. It does **not** remove the need to calculate ship envelopes, clearances, internal maneuvering volumes, structural spans, access openings, emergency routes, cargo/service access or actual capacity.

The user clarified on 13 December 2026 that ship models do not exist yet. Therefore, a model-based ship-envelope audit cannot be performed at this stage. The next design pass must establish a **parametric ship-class envelope framework** (small, medium, large, КБТ, carrier, dreadnought) and define which dimensions and clearance values must be supplied when ship design begins. Until those inputs are approved, do not invent numerical ship or station dimensions. The current Meridian mesh may be assessed separately as a visual starting point, but it cannot be validated against nonexistent ship models.


## 11. Ship-model availability clarification

**User clarification, 13 December 2026:** ship models are not available yet.

Consequences for Stage 5.1:
- Do not block station concept design waiting for finished ship meshes.
- Do not pretend that ship dimensions can be extracted from models.
- First define a parametric envelope specification for every supported ship class. It should include at minimum overall length, width, height, maneuvering clearance, access-opening envelope, berth envelope, service-access envelope and any class-specific handling constraints.
- Keep numerical values unset until supported by approved ship design data or an explicit design decision.
- The station's internal docking halls should be designed to accept later replacement of placeholder envelope values with final ship specifications without changing the station's basic topology.
- Capacity remains a target ceiling of up to 1,000 ships in aggregate; a credible numeric capacity proof must wait until the class envelopes and internal geometry are defined.

This is a documentation clarification only. No ship model, station mesh or runtime code was created or modified.


## 12. Internal station structure — approved design direction, parametric concept 0.1

The user approved proceeding with the internal station structure before ship models exist. The design must therefore be based on class-level parametric envelopes, not mesh measurements.

### 12.1 Structural principle

The station remains one stationary toroidal megastructure. All ships dock **inside its enclosed structure**. No external docking platforms, exposed heavy berths or detached dock modules are part of the target design.

The torus is treated as a multi-level enclosed structure divided into independently controlled sectors. Docking halls are built into the toroidal body; the central void is not itself counted as a berth area. The central command core remains a separate coordination element connected to the torus through protected structural/service links.

### 12.2 Functional zoning concept

The following is a parametric layout direction, not a dimensioned or finally approved engineering drawing:

- **Small-ship hangar sectors:** enclosed bays for fighters, scouts, interceptors and other small vessels. Multiple bays can be grouped around internal service corridors.
- **Medium-ship docking sectors:** enclosed halls with their own approach/holding volumes, berth assignment and service access.
- **Large-ship halls:** larger enclosed chambers for frigates, cruisers and heavy cargo ships. Their movement paths must not cross small-ship hangar traffic.
- **Capital/heavy-ship halls:** dedicated, fully enclosed internal volumes for КБТ, carriers and dreadnoughts. These are integrated into reinforced/thickened station sectors rather than attached as external platforms.
- **Internal approach and transfer corridors:** controlled passages from external space through station access apertures into the relevant hangar/docking sector. Access apertures and corridors must be sized from the eventual maximum vessel envelope; no numerical dimensions are assigned yet.
- **Cargo and industrial zone:** internal cargo terminals, staging/storage and handling systems connected to relevant docking sectors through freight corridors.
- **Technical service zone:** repair, refuelling, inspection and maintenance access adjacent to the berth groups they serve.
- **Command, traffic and NPC operations:** dispatch and traffic control in the command core, with local operational services in the corresponding docking/cargo/technical sectors.
- **Utilities and emergency infrastructure:** distributed power, life-support/service trunks, isolation boundaries, fire/pressure containment abstraction and emergency access routes.

### 12.3 Traffic and containment principles

1. A vessel receives a compatible berth reservation before entering its final station approach.
2. External-space approach is separated from internal movement. A ship crosses a controlled access aperture only after clearance and route assignment.
3. Each class group has an internal holding and maneuvering area appropriate to its envelope.
4. Heavy-vessel routes are isolated from small/medium traffic and do not pass through occupied berth volumes.
5. Hangar access boundaries can close independently to isolate a damaged, depressurized or restricted sector.
6. Cargo transfer routes do not cross passenger/small-ship movement corridors.
7. Disabled-vessel handling and emergency egress remain possible without closing the entire station.
8. The player remains aboard the ship; ship changes and station services continue to be requested through EGO.

### 12.4 Parametric design inputs

For each class, the future ship specification must supply: maximum length, width and height; mass/handling category where relevant; maneuvering envelope; minimum clearance; entry-aperture envelope; berth envelope; service-access envelope; and cargo-handling interface where applicable.

These values remain unset. No arbitrary dimensions, berth counts, class quotas, deck counts or station radii are introduced by this concept.

### 12.5 Capacity and scale gate

The approved ceiling remains up to 1,000 simultaneously docked ships across the whole station. This concept does not yet prove that capacity. A valid capacity calculation requires:
- approved class envelopes;
- internal hall and corridor geometry;
- structural volume and access-aperture constraints;
- berth and service clearances;
- maneuvering/holding volumes;
- traffic throughput and emergency isolation constraints.

Capacity must be reported separately as (a) physical berth occupancy and (b) sustainable arrival/departure and service throughput. The station must not be designed around a permanently full 1,000-ship population.

### 12.6 Next design work

1. Define the class-envelope schema and placeholder parameters without numerical assumptions.
2. Create a topological plan of the torus: sectors, internal halls, corridors, access apertures, service and emergency routes.
3. Check whether the existing visual station-building function can serve as a visual seed or whether the station silhouette must be rebuilt. Its current geometry is not evidence of internal volume or capacity.
4. Present the plan for user approval before any Unity implementation.


## 13. Meridian internal topology plan — concept 0.2

**Status: design proposal for user review; not a dimensioned engineering drawing.** This plan resolves the relationships between station functions and movement paths while deliberately leaving dimensions, sector count and berth allocation unset.

### 13.1 Top view — toroidal sector logic

Schematic only; the ring is shown as a circle for readability. It does not specify orientation, angular spans or the number of physical sectors.

```text
                         EXTERNAL SPACE
                  controlled access apertures
                              ↓
             ┌─────────────────────────────────┐
          ┌──┘   A. SMALL / MEDIUM SHIP ARC    └──┐
        ┌─┘   small bays · medium halls          └─┐
       │   independent approach / holding lanes    │
       │                                             │
       │  B. LARGE-SHIP ARC          C. HEAVY ARC    │
       │  frigates / cruisers        КБТ / carriers  │
       │  heavy cargo                dreadnoughts    │
       │  large internal halls       large enclosed │
       │  isolated movement          halls + routes │
       │                                             │
       │        ┌─────────────────────────┐          │
       │        │ CENTRAL COMMAND CORE   │          │
       │        │ traffic / NPC control  │          │
       │        │ EGO service interface  │          │
       │        └─────────────────────────┘          │
       │                                             │
       │  D. CARGO + INDUSTRIAL ARC                  │
       │  terminals · staging · storage · freight   │
        └─┐  connected to large/heavy service halls ┌─┘
          └────────────────────────────────────────┘

        Technical service and utility trunks are distributed
        along the ring and branch into each docking sector.
        Emergency/isolation routes are independent of routine traffic.
```

**Important interpretation:** A–D are functional neighborhoods, not four approved equal-sized quadrants. Their final positions and boundaries must follow structural analysis and traffic demand. Cargo/industrial functions may share boundaries with large/heavy docking sectors, but freight movement must use its own controlled corridors. Small/medium traffic must not pass through heavy-ship halls.

### 13.2 Radial section — how a ship gets inside

```text
             OUTSIDE / OPEN SPACE
                     │
          controlled outer access aperture
                     │
          ┌──────────▼───────────┐
          │ isolation / safety   │  boundary technology TBD
          ├──────────────────────┤
          │ internal entry lane  │
          │ and clearance volume │
          ├──────────────────────┤
          │ holding / maneuver   │
          │ volume               │
          ├─────────────┬────────┤
          │ enclosed    │ berth  │
          │ docking hall│ group  │
          ├─────────────┴────────┤
          │ service access       │
          │ repair / refuel      │
          ├──────────────────────┤
          │ utility / freight    │  separated routes
          │ trunks as required   │
          └──────────────────────┘
             INNER TORUS STRUCTURE
                     │
              CENTRAL VOID
```

This is a functional sequence, not a claim that every class uses identical stacked layers. Heavy-vessel halls may require a larger continuous cross-section and dedicated adjacent service volumes. Small-ship bays may be grouped more densely. No deck count or radial depth is assigned.

### 13.3 Internal circulation model

The station has four distinct movement networks:

1. **Ship approach network:** from external space to a controlled class-compatible access aperture, then into a class-specific internal route.
2. **Docking network:** holding volume → maneuvering corridor → assigned berth. A ship does not traverse another class's occupied hall as a shortcut.
3. **Freight network:** cargo berth interfaces ↔ cargo handling ↔ staging/storage ↔ industrial/service interfaces. It is physically or operationally segregated from ship maneuvering corridors.
4. **Service/emergency network:** maintenance access, rescue/tow response, utilities and emergency egress. It must remain available when an individual hangar sector is isolated.

The traffic controller reserves both the destination berth and the route segment sequence before granting entry. A reservation is released only after confirmed departure or an authoritative recovery action. A closed or isolated sector is excluded from new routing.

### 13.4 Class-envelope matrix — no numerical values assigned

| Ship class | Envelope profile required | Internal facility topology | Special checks |
|---|---|---|---|
| Small — fighters, scouts, interceptors | max L/W/H; swept turning volume; entry and service clearance | grouped enclosed bays; short independent lanes | launch/recovery flow; rapid turnaround; prevent bay-to-bay conflicts |
| Medium | max L/W/H; swept turning volume; berth and service envelope | dedicated medium halls and holding pockets | simultaneous arrivals; service access without blocking adjacent berths |
| Large — frigates, cruisers, heavy cargo | max L/W/H; mass/handling profile; turning and stopping envelope | large enclosed halls with dedicated corridors | long swept path; cargo handling; tug/assist access if later required |
| КБТ | class-specific max envelope; mass/handling and propulsion constraints | dedicated capital-vessel hall(s) fully inside the torus | structural loads; very large entry aperture; emergency extraction |
| Carrier | carrier envelope plus embarked craft / launch-recovery interface | dedicated enclosed carrier hall and protected internal support zone | aircraft/craft handling separated from main ship route; servicing and replenishment |
| Dreadnought | dreadnought-specific envelope and handling profile | dedicated largest-scale enclosed hall and isolated route | structural reinforcement; turning feasibility; damaged-ship containment |

Each class profile must ultimately include:
- overall maximum length, width and height, including protrusions;
- bounding envelope and swept volume during entry, turning, braking and berth alignment;
- mass and center-of-mass range where relevant to handling;
- minimum safe clearances and movement tolerances;
- entry aperture and internal corridor envelope;
- berth envelope and restraint/anchoring interface;
- service-access envelope for repair, refuelling and inspection;
- cargo or embarked-craft interface where applicable;
- disabled-vessel recovery envelope.

КБТ, carrier and dreadnought remain distinct profiles. They must not be collapsed into one generic “large ship” envelope.

### 13.5 Operational sequence through EGO and NPC services

1. Player tells EGO the intended action (for example, request docking at Meridian).
2. EGO queries the authoritative station service for access, ship-class compatibility, service availability and current restrictions.
3. NPC traffic control offers a compatible internal route and berth, or returns queue/hold status.
4. Server reserves berth and route resources atomically; duplicate reservations are rejected.
5. The ship follows the assigned approach and enters through the cleared access aperture.
6. NPC docking operators / automated station systems guide the ship through the internal corridor and berth alignment.
7. Server confirms docking and persists berth occupancy. Cargo, repair, refuelling and trade become available only when their preconditions are met.
8. For departure, NPC traffic control reserves a clear route outward, service operations are safely closed, and the berth is released only after confirmed exit.

The player stays aboard. EGO remains the command and status interface; station NPCs and authoritative services execute and validate operations.

### 13.6 Structural and safety rules

- Every docking hall is a contained, independently isolatable operational volume.
- Access apertures are normally controlled; opening/closure and pressure or field containment technology remain engineering choices, not assumptions in this concept.
- Heavy-vessel structural loads and support requirements are handled in reinforced station sectors.
- No ship route may require passage through an occupied berth or through a closed/isolated sector.
- A disabled ship must be recoverable or isolatable without making the whole station unavailable.
- Freight handling must not obstruct emergency routes or ship maneuvering volumes.
- Central command coordinates the station but is not a physical bottleneck through which all ships or cargo must pass.

### 13.7 Decisions intentionally left open

No numeric dimensions, ring radii, structural thickness, deck count, access-aperture count, berth count, class quotas, staffing numbers or energy budgets are assigned. No specific propulsion, force-field or pressure-door technology is assumed. The existing Unity station mesh remains a visual reference only until its hierarchy and silhouette are audited against this topology.

### 13.8 Acceptance questions for the next review

The next review should validate the topology itself:
- Are the four functional neighborhoods (small/medium, large, heavy, cargo/industrial) acceptable as a starting arrangement?
- Should large and heavy docking occupy adjacent but independently isolated arcs, as shown, or be separated by a buffer/service sector?
- Should the central command core connect to the torus through multiple independent service links, rather than one shared choke point?

After topology approval, the next design artifact should be a class-envelope data schema and a station-sector interface specification. Unity implementation remains on hold until the user approves the physical topology.


## 14. User approval — internal topology 0.2

**APPROVED by the user on 13 December 2026:**
1. The four functional neighborhoods are accepted as the starting arrangement: small/medium docking, large-ship halls, heavy-ship halls and cargo/industrial functions.
2. Large and heavy docking occupy adjacent but independently isolated sectors/routes. No shared traffic corridor that allows one class to block the other.
3. The central command core connects to the toroidal structure through multiple independent links, avoiding a single structural/service choke point.

This approves the topology direction, not dimensions, angular placement, sector counts, berth counts or engineering implementation. The four neighborhoods are not required to occupy equal portions of the torus. All ship docks remain inside the station envelope.

## 15. Ship-class envelope schema 0.1

This schema defines the data that future ship designs must provide. It is intentionally value-free: no placeholder dimensions or guessed clearances are inserted.

| Field | Meaning | Required for |
|---|---|---|
| `class_id` | Stable class identifier | All classes |
| `variant_id` | Variant/subtype identifier where geometry differs | All classes where applicable |
| `overall_length`, `overall_width`, `overall_height` | Maximum external dimensions including protrusions | All |
| `reference_frame` | Origin and axis convention used by the ship model | All |
| `bounding_envelope` | Conservative static envelope | All |
| `swept_envelope` | Volume occupied during approach, turning, braking and alignment | All |
| `mass_profile` | Mass range and handling characteristics | All where station handling depends on it |
| `clearance_profile` | Required safety clearance around the vessel | All |
| `approach_profile` | Allowed approach directions, speed/turning constraints and stopping envelope | All |
| `entry_aperture_profile` | Minimum clear opening envelope and orientation constraints | All |
| `corridor_profile` | Minimum internal transit cross-section and turning envelope | All |
| `berth_profile` | Required docking volume and securing interface | All |
| `service_profile` | Access volume for inspection, repair, refuelling and maintenance | All |
| `cargo_interface` | Cargo transfer connection and handling envelope | Cargo-capable classes |
| `embarked_craft_profile` | Internal craft capacity and launch/recovery interface | Carrier |
| `recovery_profile` | Envelope and attachment points for disabled-vessel recovery | All |
| `operational_constraints` | Class-specific movement, containment and service restrictions | All |

### 15.1 Class-specific additions

- **Small:** launch/recovery cycle, rapid turnaround and bay grouping constraints.
- **Medium:** simultaneous service access and independent holding pocket requirements.
- **Large:** long swept path, braking distance and heavy cargo transfer interface where applicable.
- **КБТ:** capital-vessel structural load profile, propulsion/handling constraints and emergency extraction envelope.
- **Carrier:** embarked craft handling, launch/recovery interface and replenishment access.
- **Dreadnought:** largest-class structural and containment profile, isolated recovery and damage-control requirements.

A class profile is not considered complete until its ship-design owner supplies the geometry and handling data and the station-design owner confirms that the values are internally consistent. Ship models can later provide geometry, but operational and clearance metadata still require explicit specification.

## 16. Station-sector interface contract 0.1

The station topology is decomposed into independently addressable sectors. The contract is functional and does not prescribe software classes or Unity scene hierarchy.

Each sector exposes:
- stable `sector_id` and `sector_type`;
- supported ship classes and accepted envelope limits;
- access aperture(s) and connected route segments;
- internal holding, maneuvering and berth resources;
- isolation state and access restrictions;
- service capabilities and service-resource state;
- cargo interfaces where applicable;
- emergency access and recovery capability;
- local NPC service ownership and operational status.

### 16.1 Required sector types

- `SMALL_MEDIUM_DOCK`
- `LARGE_DOCK`
- `HEAVY_DOCK`
- `CARGO_INDUSTRIAL`
- `TECHNICAL_SERVICE`
- `UTILITY`
- `COMMAND_LINK`
- `EMERGENCY_ROUTE`

A sector may provide more than one compatible service, but its movement routes, safety boundaries and berth resources must remain explicitly identifiable.

### 16.2 Route-segment contract

Every internal route segment requires:
- stable identifier and directed connectivity;
- compatible ship-envelope limits;
- reserved/occupied/closed/isolated state;
- conflict rules against crossing or opposing traffic;
- safe holding or abort behavior;
- emergency clearance and recovery policy.

A route is reserved as a sequence of segments. Entry authorization is granted only when the complete route and destination berth can be reserved without conflict.

### 16.3 Berth-resource contract

Every berth record requires:
- stable berth and sector identifiers;
- accepted class/envelope constraints;
- operational state (available, reserved, occupied, disabled, isolated);
- reservation owner and expiry/recovery metadata;
- ship identity and confirmed docking state;
- service-access and cargo-interface availability;
- authoritative transition history.

A berth cannot be assigned solely because it is visually empty. Server state is authoritative.

### 16.4 Command-core redundancy

The central command core uses multiple independent structural/service links to the torus. The links are separately addressable and isolatable. Traffic coordination must continue under a defined degraded mode if one link is unavailable; the exact failover policy and link count remain to be engineered. No single link is assumed to carry every ship, cargo or service flow.

### 16.5 Design gates before implementation

1. Obtain actual ship-class envelope data.
2. Define sector and route graph from the approved topology.
3. Verify access, maneuvering, service and emergency envelopes against each ship class.
4. Calculate berth capacity and traffic throughput separately.
5. Define server-authoritative state transitions and persistence.
6. Only then derive Unity geometry and implementation tasks.

No numerical geometry or implementation code is introduced by this specification.

## 17. Internal room arrangement — simple layout candidate 0.3

This is the next-level arrangement of the already approved four-zone topology. It is a design candidate, not a final engineering drawing.

### 17.1 Four main areas

- **Small and medium ships:** enclosed hangars grouped together, with a direct controlled entrance, a short holding area and clear access to their berths.
- **Large ships:** a separate enclosed docking hall with its own entrance and maneuvering route.
- **Heavy ships (КБТ, carriers and dreadnoughts):** a neighboring but independently isolated hall. Its entrance and route do not pass through the large-ship hall.
- **Cargo and industry:** cargo berths, loading/unloading, staging and storage grouped together. Freight movement uses its own passages and does not cross ship maneuvering routes.

The four areas do not have to occupy equal portions of the torus. All hangars and berths remain inside the station shell.

### 17.2 Shared support spaces

- **Technical service:** repair, refuelling and inspection access connected to the docking areas through controlled service passages.
- **Utilities:** power and station services distributed to the areas they support.
- **Command core:** monitors and coordinates all areas through multiple independent links. Ships and cargo do not need to pass through the core.
- **Emergency access:** independent routes and access points allow response to a local incident without routing through an occupied hangar.

### 17.3 Basic movement

A ship follows one simple sequence: controlled entrance → holding area → its class-specific hall → assigned berth. Departure uses the cleared route in reverse.

Cargo follows a separate sequence: cargo berth → handling area → storage or industrial service. It does not use ship maneuvering passages.

Service crews use service passages. Emergency teams use emergency access. These flows must not depend on a single shared corridor.

### 17.4 What remains open

Exact positions, dimensions, number of entrances, number of halls and berths, deck arrangement, and ship capacity by class are not set. They depend on future ship dimensions and engineering checks. The total station target remains up to 1,000 ships simultaneously; this has not yet been geometrically verified.

The existing Unity station mesh has not been audited against this arrangement. No Unity geometry or code is changed in this design step.

**Status:** CANDIDATE 0.3 — ready for user review; not yet approved.

## 18. User approval — internal room arrangement 0.3

The user approved the simple internal room arrangement candidate 0.3.

Approved as the station's functional arrangement:
- grouped internal hangars for small and medium ships;
- a separate large-ship docking hall;
- a neighboring but independently isolated heavy-ship hall for КБТ, carriers and dreadnoughts;
- a grouped cargo and industrial area;
- technical service access;
- a central command core coordinating all areas;
- independent emergency access/routes.

All ship berths and hangars remain inside the toroidal station shell. Ship, freight, service and emergency movement remain separated. Player interaction continues through EGO; the player does not leave their ship to walk around the station.

This approval confirms the functional arrangement only. It does not approve numerical dimensions, deck count, exact angular placement, entrance count, berth count, class quotas, or a verified 1,000-ship capacity. Those remain open until ship-class envelopes and engineering checks are available.

The existing Unity station mesh remains unaudited against this arrangement. No Unity implementation is implied by this design approval.

**Status:** APPROVED AS FUNCTIONAL ARRANGEMENT 0.3.

## 19. Visual architecture — exterior concept 0.4

This section translates the approved functional arrangement into a readable exterior concept. It is a visual direction, not a dimensioned engineering design and not a claim that the existing Unity mesh already matches it.

### 19.1 Overall silhouette

- A large, stationary toroidal megastation remains the dominant silhouette.
- The torus reads as one continuous structural body, not a thin decorative ring.
- The central command core is visibly distinct from the ring and connected to it by several substantial structural links.
- The ring has a clear outer armored/structural skin and a readable inner opening. Functional sectors are integrated into the body rather than attached as external docking platforms.
- No rotating habitat ring, external berths or exposed docking arms are introduced.

### 19.2 Visible functional sectors

- **Small/medium sector:** repeated smaller enclosed access bays grouped into a coherent band or cluster. Their scale and repetition communicate frequent traffic.
- **Large-ship sector:** fewer, visibly larger enclosed access openings integrated into the torus.
- **Heavy-ship sector:** a neighboring but visually and operationally separate group of the largest access openings. Its own structural framing makes the heavy-duty role legible; it does not share an entrance throat with the large-ship sector.
- **Cargo/industrial sector:** recognizable cargo transfer interfaces, enclosed logistics passages and storage/industrial modules integrated into the station shell. Cargo handling remains separate from ship maneuvering.
- **Technical service and utilities:** secondary service hatches, protected conduits, radiator/thermal-control surfaces and maintenance access distributed along the structure. Their exact technology and placement remain open.
- **Command core:** a clear central landmark with redundant links to the torus; it coordinates the station but is not a traffic bottleneck.

### 19.3 Visual language

The station should look like a functioning industrial megastructure: strong structural ribs, reinforced access frames, layered armor, service panels, controlled lighting and visible separation between civilian traffic, heavy-vessel infrastructure and freight operations. Details should explain function rather than serve as random decoration.

The station is not required to expose every internal room. Exterior openings indicate controlled access to sealed internal halls; the internal dock volumes remain inside the toroidal shell.

### 19.4 Simple schematic — not to scale

```text
                 [ CENTRAL COMMAND CORE ]
                    /       |       \
             redundant structural/service links
                  /         |         \
       =================================================
      /   SMALL + MEDIUM   |  LARGE  | HEAVY | CARGO     \
     |   enclosed bays    |  hall   | hall  | industry  |
     |   inside torus     | isolated|isolated| logistics|
      \=================================================/
                stationary toroidal body

       All ship halls are internal. No external docking arms.
```

The diagram is a functional silhouette only. It does not define angular sector positions, proportions, dimensions, deck count, access count or internal geometry.

### 19.5 Visual acceptance boundaries

The concept is acceptable for the next visual review if:
- the toroidal megastation is immediately recognizable;
- all ship docking is clearly understood to occur inside the shell;
- small/medium, large and heavy access areas are visually distinguishable;
- large and heavy sectors remain adjacent but independently isolatable;
- cargo/industrial handling reads as a separate flow;
- the central core has multiple visible structural links;
- no external docking platforms or rotating ring are shown.

The existing Unity station mesh has not yet been audited against this concept. Before modifying it, inspect its current hierarchy, silhouette and materials and compare them with the approved requirements. Do not silently discard or rebuild it.

**Status:** VISUAL ARCHITECTURE CANDIDATE 0.4 — awaiting user review. No dimensions, ship sizes, berth counts or verified 1,000-ship capacity are claimed. No Unity code or scene has been changed.

## 20. Existing Unity station mesh — source audit 0.1

Inspected `Assets/Scripts/PlanetStart.Orbit.cs` at blob `7a7782b3277ce5cee1ee2bfb29f69918dd5a537e`, specifically `BuildStation()` and its helper geometry.

### Confirmed in source

- `BuildStation()` creates one station assembly at the existing Meridian orbital destination.
- The visible model is assembled from primitive cylinders, spheres, panels and beams.
- The current silhouette is a compact central structure with lateral structures/wings and repeated small surface details.
- Solar-panel-like wings are built as separate child assemblies.
- Some small repeated panel details are present, but they are not documented or implemented as functional ship access apertures.
- The source contains no visible toroidal ring construction, no four internal docking neighborhoods, no large/heavy internal dock halls, no cargo/industrial hall layout and no multiple command-core links corresponding to the approved concept.
- `BuildStation()` contains no berth registry, docking reservation, ship traffic, NPC operations, freight simulation or station-capacity implementation.

### Result against approved station direction

**NOT MATCHED — substantial redesign is required before this mesh can represent the approved Meridian megastation.**

The current model may be retained as a historical visual reference or mined for reusable surface details/material language. It must not be treated as a compliant base mesh, and the current primitive geometry does not prove that the approved station architecture exists in Unity.

This was a static source inspection only. No Unity Editor, scene opening, Play Mode, compilation, build, rendered screenshot or geometric measurement was performed. No source code or scene was changed.

**Next practical step:** create a new visual blockout of the stationary toroidal shell, central command core and multiple structural links, then place the four approved functional neighborhoods within the shell. Keep all ship halls internal. Use placeholder geometry only; do not claim class fit or 1,000-ship capacity until ship envelopes and dimensions exist.

**Status:** SOURCE AUDIT COMPLETE; EXISTING MESH DOES NOT MATCH THE APPROVED VISUAL DIRECTION. UNITY VALIDATION NOT PERFORMED.


## 21. Internal dock-hall architecture concept 0.5

This step develops the approved interior arrangement into a simple, buildable architectural concept. It is a design specification only: no Unity code, scene geometry, ship models or engineering dimensions are introduced.

### 21.1 Shared construction principle

All ship halls are enclosed volumes built **inside the stationary toroidal shell**. The station's outer structural/armored skin remains continuous around the halls except for controlled, closable access portals on the inner-facing side. No external docking arms, external berths or exposed hangars are permitted.

Each hall is treated as an independently isolatable compartment. Its basic construction is:
- primary structural frame tied into the torus;
- reinforced outer and sector-dividing bulkheads;
- a continuous docking floor/deck with local berth foundations;
- overhead structural deck carrying utilities and station systems;
- side service galleries for maintenance access;
- sealed entrance gate and a separate inner isolation boundary;
- local emergency systems and controlled utility shutoffs.

The overhead and side service spaces are service infrastructure, not player corridors. The player remains aboard the ship and interacts through EGO. NPC station services and system-level station operations use these service spaces.

### 21.2 Standard ship-hall access sequence

The normal ship path is represented by the following sequence:

`central void / approach lane → controlled inner portal → isolation vestibule → hall maneuvering volume → assigned internal berth`

The entrance assembly contains:
- an outer traffic-control gate, normally closed when not authorized;
- a protected isolation vestibule;
- an inner hall gate;
- local traffic-control and safety equipment.

The two gates must not be open as an uncontrolled through-passage. The station controller and NPC traffic service authorize each transition. The ship is not considered docked until the authoritative berth service confirms the assigned berth and completes the docking state transition.

The vestibule is a conceptual safety compartment. Its eventual pressure, atmosphere and vacuum-handling behavior must be selected according to the final ship and station engineering specification; this document does not assume that every hall is permanently pressurized.

### 21.3 Hall-specific construction

- **Small/medium hall groups:** repeated compact enclosed bays connected to their own maneuvering and service galleries. Repetition supports frequent traffic without turning the area into one unrestricted shared hangar.
- **Large-ship hall:** a separate enclosed volume with a reinforced entrance frame, clear maneuvering envelope and local service gallery.
- **Heavy-ship hall:** adjacent to the large-ship hall but separated by its own reinforced bulkheads, entrance throat, gate control and maneuvering/service route. It must not depend on the large-ship hall remaining clear.
- **Cargo/industrial complex:** a separate enclosed logistics volume with cargo reception, transfer deck, staging/storage areas and service access. Container movement does not use ship maneuvering lanes.

No exact hall count, deck count, berth count, class quota or dimensions are set.

### 21.4 Deck and utility arrangement

Use a small number of understandable functional layers rather than a maze:
1. **Docking deck:** ship berths, local maneuvering space and docking interfaces.
2. **Service layer:** repair, inspection, refueling and maintenance interfaces, reached from protected service galleries.
3. **Utility layer:** power, life-support where required, data, cooling and emergency distribution, routed through protected trunks above or beside the halls.
4. **Cargo transfer layer:** dedicated to freight movement and storage within the industrial sector; it remains independent from ship approach and docking circulation.

These are functional layers, not a commitment to a specific number of physical floors. Exact vertical stacking and local connections remain open until ship envelopes and engineering requirements exist.

### 21.5 Isolation and emergency behavior

- Each hall can be isolated without shutting down neighboring sectors.
- Large and heavy halls have independent entrance control, local utility isolation and emergency routes.
- Emergency/service routes are separated from normal ship and freight movement.
- Cross-sector emergency links, if required by later engineering, remain normally sealed and cannot become routine shared traffic corridors.
- A local incident must not force traffic through another class's berth or entrance throat.
- The station's redundant links to the central command core are retained; the core is not a single physical traffic choke point.

### 21.6 EGO and NPC operating boundary

The player does not walk through the station. The player asks EGO to request docking, change ships, obtain service, move cargo or depart. EGO plans and tracks the task; authoritative station services reserve the berth and update state; NPC dispatch, dock, cargo and technical services execute their operational responsibilities. The interior architecture supports those services without requiring individually simulated staff or a walkable player interior in the first implementation.

### 21.7 Conceptual acceptance checklist

- All ship halls remain inside the toroidal shell.
- Each hall has controlled access and can be sealed independently.
- Small/medium, large and heavy halls remain distinct.
- Large and heavy halls are adjacent but do not share an entrance throat or routine maneuvering route.
- Cargo has its own transfer volume and route.
- Docking, service and utility spaces are distinct functional layers.
- Emergency access does not create a routine shared choke point.
- The player remains aboard the ship and uses EGO for station operations.
- No unsupported dimensions, class quotas or 1,000-ship capacity claim is introduced.

**Status:** INTERNAL ARCHITECTURE CONCEPT 0.5 — DESIGN DEFINITION ONLY. It is not a validated engineering layout, Unity implementation or proof of ship clearance/capacity.

## 22. Server docking core 0.1 — first functional slice

A first server-side docking state machine has been added in `Server/MeridianDocking.cs` and persisted through `AccountStore`.

### Implemented in source

- A server-owned berth catalog with stable berth IDs, functional zone labels, accepted ship-class categories and operational/out-of-service state.
- Supported broad ship categories: `SMALL`, `MEDIUM`, `LARGE`, `CAPITAL`, `CARRIER`, `DREADNOUGHT`. Heavy cargo vessels are represented by the `LARGE` category in this first logical layer; cargo handling itself remains a separate station service.
- Idempotent docking requests. Repeating the same request ID and payload returns the existing order; reusing the ID with a different payload is rejected.
- One active station flow per ship ID.
- Automatic assignment to a free compatible berth. Busy, reserved and out-of-service berths are not assigned.
- FIFO waiting with class-aware promotion: a blocked heavy-class queue does not prevent an independent small/medium berth from serving its own queue.
- State transitions: `QUEUED → RESERVED → APPROACHING → DOCKED → DEPARTING → DEPARTED`; queued or reserved requests can be cancelled.
- Berth release and waiting-queue promotion after departure or cancellation.
- A station-wide logical active-ship ceiling of 1,000. It is an upper bound, not a berth count or proof of physical capacity.
- Shared station state is serialized in the existing server store. AccountStore wrappers validate character ownership and require a trusted server-side vessel identity before creating a docking request.
- Maintenance state can disable an unused berth; restoring it promotes eligible waiting traffic.

### Deliberate integration boundary

The current repository does not yet contain an authoritative owned-ship registry that maps a player's ship ID to its owner and ship class. Therefore this first slice does **not** expose a public HTTP docking endpoint and does not trust a client-supplied ship class. The internal request accepts a trusted server-side vessel identity only. The public EGO/player command path must wait until ship ownership and inventory are authoritative.

The code records logical berth compatibility by class category only. It does not claim geometric fit, dimensions, swept envelopes, berth counts by class or validated 1,000-ship physical capacity. No actual berth catalog has been populated because the approved design does not yet define the number or class distribution of berths.

NPC arrival and departure automation, flight-path execution, traffic-control NPC roles, station services, EGO command parsing and client presentation remain later integration stages.

### Verification status

- Source files and tests were added; tests cover compatibility, idempotency, queueing, class-independent queue promotion, berth maintenance/recovery, state transitions, duplicate ship protection, account/character ownership boundary and persistence across AccountStore restart.
- Tests were **not executed** in this environment. No passing test result is claimed.
- No GitHub Actions workflow was triggered.
- No Unity Editor, scene, Play Mode, Windows Player or Android build was run.
- This is a server-side logical foundation, not a complete player-facing docking feature.

**Status:** SERVER DOCKING CORE 0.1 — IMPLEMENTED IN SOURCE; AUTOMATED TEST EXECUTION AND SHIP-REGISTRY/EGO INTEGRATION PENDING.

## 23. Ship class dimensions 0.1 — baseline assigned

A baseline dimensional specification was added at `docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.md`, with a matching machine-readable catalog at `docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.json`.

### Covered hull classes

The specification assigns metre-based L × W × H envelopes to all hull types already listed in `PROJECT_OVERVIEW.md`: shuttle, fighter, interceptor, corvette, frigate, destroyer, cruiser, heavy cruiser, battleship, carrier/dreadnought, transporter, miner, explorer, science, engineering and industrial ships. It also distinguishes the heavy-tonnage vessel (КБТ) as its own heavy hull class.

### Station interface values

For each class the document defines:
- standard maximum hull envelope in docking configuration;
- clear entrance aperture derived from 1.5 × hull width and 1.5 × hull height;
- minimum berth volume derived from 1.25 × hull length and 1.5 × width/height;
- a preliminary maneuvering reserve of 2L × 2W × 2H;
- assignment to the already approved small/medium, large or heavy internal station zone.

The cargo/industrial zone remains a freight-handling function, not an additional ship-size class. Large and heavy ship halls remain independent and internally accessed.

### Important limits

These are assigned standard design envelopes for future ship models; no ship models currently exist to measure. They do not define ship mass, acceleration, thrust, turn radius, braking distance, container dimensions or the number of berths. Individual variants require explicit variant profiles. The 1,000-ship station target remains a logical upper bound, not a geometrically verified capacity.

The value-free schema in section 15 remains the metadata contract; this section now supplies its initial class values. It supersedes the earlier statement that class dimensions had not yet been assigned.

**Status:** SHIP CLASS DIMENSIONS 0.1 — 18-CLASS BASELINE AND JSON CATALOG WRITTEN; USER REVIEW AND GEOMETRIC VALIDATION PENDING.


## 24. Canonical ship-class runtime catalog 0.1

The 18-class baseline from section 23 is now represented in server code by `Server/MeridianShipClassCatalog.cs`.

### Implemented

- Added 18 canonical class IDs: `SHUTTLE`, `FIGHTER`, `INTERCEPTOR`, `CORVETTE`, `FRIGATE`, `DESTROYER`, `CRUISER`, `HEAVY_CRUISER`, `BATTLESHIP`, `TRANSPORTER`, `MINER`, `EXPLORER`, `SCIENCE`, `ENGINEERING`, `INDUSTRIAL`, `KBT`, `CARRIER`, `DREADNOUGHT`.
- Runtime profiles contain hull envelope, clear entrance aperture, minimum berth volume, preliminary maneuvering reserve and approved internal station zone.
- Entrance and berth values are derived using the same round-up-to-5-metre rules recorded in `SHIP_CLASS_DIMENSIONS_0_1.md`; maneuvering reserve is 2L × 2W × 2H.
- Dock configuration accepts canonical IDs only and rejects unknown/legacy category labels.
- A berth definition is rejected if its declared station zone does not match the zone assigned to any accepted class.
- Docking requests now validate and persist the canonical class ID. The trusted vessel identity names this field `ShipClassId`.
- Existing state-machine behavior remains: reservation, queueing, idempotency, state transitions, maintenance and persistence.

### Tests added or updated

- Existing docking tests now use canonical class IDs rather than broad categories.
- New catalog tests cover all 18 unique IDs, the 11/4/3 class-zone split, derived dimensions for fighter and dreadnought, case-insensitive lookup, rejection of the old `CAPITAL` alias, and invalid zone/class combinations.
- The occupied-berth reconfiguration test uses a valid alternate heavy-zone definition so it reaches the intended `berth-in-use` guard.

### Boundaries

- This catalog is a runtime mirror of the JSON specification, not measured data from ship models; no ship models exist yet.
- It does not configure actual berth dimensions, create berth counts or class quotas, simulate ship movement, or prove that any hull can physically pass through a station entrance.
- The 1,000 simultaneous-ship figure remains a logical upper bound, not a geometrically demonstrated capacity.
- The authoritative owned-ship registry still does not exist. The public player/EGO endpoint remains blocked until the server can resolve ship ownership and class from authoritative inventory data.
- NPC traffic, flight-path execution, station services and EGO command orchestration remain later stages.

### Verification status

- Source and documentation were statically reviewed against the 18 entries in the JSON specification.
- The C# automated tests were **not executed** in this environment. No build or passing test result is claimed.
- No GitHub Actions workflow was triggered.
- No Unity Editor, scene, Play Mode, Windows Player or Android build was run.
- Changes are isolated to the new feature branch; no PR or merge was created.

**Status:** CANONICAL 18-CLASS RUNTIME CATALOG 0.1 — IMPLEMENTED IN SOURCE; AUTOMATED TEST EXECUTION AND OWNED-SHIP REGISTRY INTEGRATION PENDING.



## 25. Authoritative ship registry 0.1

Added a persistent server-side registry in `Server/MeridianDocking.cs` and `AccountStore.StoreData`, documented in `docs/02_GAMEPLAY/MERIDIAN_SHIP_REGISTRY_0_1.md`.

### Implemented

- Each registered ship has a stable ship ID, owner account ID, owner character ID, canonical class ID, opaque location ID/kind, operational status, station-presence state, active docking order ID and timestamps.
- Trusted internal registration validates the owning account/character and canonical ship class; duplicate ship IDs are rejected.
- Trusted internal location/condition updates validate allowed state values and cannot move or mutate a ship while a station flow is active.
- Owner-scoped ship list and get operations are available inside AccountStore.
- Player docking requests now accept only account, character, ship ID and idempotency request ID. AccountStore resolves the registered ship, checks ownership, requires SPACE + OPERATIONAL, and obtains class ID from the registry. The caller cannot provide or override ship class, owner or location.
- Docking lifecycle updates are persisted with the registry: QUEUED, RESERVED, APPROACHING, DOCKED, DEPARTING, then NONE on DEPARTED/CANCELLED.
- Registry and station docking orders share the same serialized AccountStore snapshot, so their state transitions are written together.
- Same-request retries remain idempotent. A different request while the ship has an active flow is rejected by the docking core.

### Tests added/updated

- Updated docking persistence and ownership tests to register a ship in the authoritative registry before requesting docking.
- Added tests for canonical class registration, invalid class rejection, server-side class resolution, operational/in-space gating, full station-presence lifecycle, restart persistence, owner-scoped queries and movement-update protection during station flow.
- Added a test that a ship cannot open a second active station flow.

### Boundaries

- The registry is a server-side authority foundation, not a complete ship inventory/shipyard workflow. No public ship registration, ownership transfer, corporation custody, rental, insurance recovery or player mutation endpoint is implemented.
- No public EGO/player docking API is exposed in this step.
- Location IDs are opaque and are not rewritten during docking; a navigation/movement service must later own precise location and physical movement.
- No autopilot, approach corridor execution, NPC ship provisioning or NPC traffic simulation is implemented.
- No physical berth geometry, swept-volume validation, class quotas or demonstrated 1,000-ship physical capacity is claimed.

### Verification status

- Static source review confirms the client-facing internal docking operation no longer accepts a vessel identity/class payload; it resolves the ship by ID from persisted server records.
- Tests were added but **not executed**. No compile/build or passing test result is claimed.
- No GitHub Actions workflow was triggered.
- No Unity Editor, scene, Play Mode, Windows Player or Android build was run.
- Changes are isolated to `feature/meridian-authoritative-ship-registry-0-1`; no PR or merge was created.

**Status:** AUTHORITATIVE SHIP REGISTRY 0.1 — IMPLEMENTED IN SOURCE; AUTOMATED TEST EXECUTION, SHIPYARD/INVENTORY PROVISIONING AND EGO/API INTEGRATION PENDING.



## 26. EGO docking API 0.1 — authenticated player command boundary

### Implemented in source

Added authenticated routes in `Server/Program.cs`:
- `GET /characters/{id}/ships` lists the authenticated character's registered ships.
- `GET /characters/{id}/ships/{shipId}` reads one owned ship.
- `POST /characters/{id}/ships/{shipId}/docking` accepts only an idempotency `requestId` and creates/retrieves the authoritative docking order.
- `GET /characters/{id}/ships/{shipId}/docking` returns the active order so EGO can poll queue/reservation/progress state.

Every route requires the existing Bearer session and verifies that the route character belongs to the authenticated account. Ship ownership is checked again by AccountStore. The API does not accept ship class, dimensions, owner, location, station zone, operational status, berth ID or a requested state transition from the client. Those values remain server-owned.

Added an owner-scoped AccountStore lookup for the active docking order and a read-only query in the docking core. The client cannot call BEGIN_APPROACH, COMPLETE_DOCKING, BEGIN_DEPARTURE or COMPLETE_DEPARTURE; those remain trusted server/NPC operations.

### Operational contract

EGO selects a registered ship, generates one requestId for the intent, submits POST, then polls GET using the same character and ship. On a network retry it must reuse the original requestId; generating a new ID represents a new intent and is rejected while a flow is active. The response exposes the current logical order state.

### Boundaries and verification

- This is an HTTP command/query boundary suitable for an EGO client to call; Unity UI, natural-language intent resolution and client-side EGO orchestration are not wired in this change.
- The server world ticker now advances logical docking/undocking transitions under NPC dispatcher/dock-operator IDs (see section 27). There is still no physical Unity approach controller, navigation corridor, braking or berth-alignment controller.
- No station berth inventory is fabricated. A request requires at least one configured compatible berth; otherwise it returns a conflict.
- Ship provisioning still depends on trusted server systems; there is no player shipyard/inventory creation endpoint.
- Source changes were statically inspected. C# tests, build, HTTP integration tests, Unity, Android and CI were not run. No runtime success is claimed.

**Status:** EGO DOCKING API 0.1 — AUTHENTICATED SHIP QUERY + IDEMPOTENT DOCKING REQUEST + ACTIVE ORDER POLLING IMPLEMENTED IN SOURCE; RUNTIME VALIDATION AND NPC/AUTOPILOT EXECUTION PENDING.


## 27. Meridian NPC operations and New Eden orbital freight 0.1

### Documentation reconciliation
Implementation was checked against:
- `docs/01_PRODUCT/ROADMAP.md`, Meridian stages 5.2–5.5;
- `docs/03_WORLD/NEW_EDEN/GOVERNMENT_CITIES_HELIOS_LOGISTICS_1_0.md`, sections 5.1–5.4 and 6–8;
- existing `Server/NewEdenLogistics.cs`, which already owns quarry → workshop cargo, NPC carrier dispatch, warehouse stock and persistent cargo batches.

The planet-to-orbit link therefore extends the existing material ledger rather than replacing it or creating resources.

### NPC-controlled docking
Added `Server/MeridianOperations.cs` and connected it to `AccountStore.AdvanceWorld`.
- Logical NPC roles have stable IDs for traffic dispatch, dock operations, cargo dispatch, orbital freight, technical service and security.
- The trusted world ticker advances a reserved docking request to approach, then to docked. A player EGO undocking request starts departure; the next world tick releases the berth and completes departure.
- The ship's previous logical orbital location is persisted and restored after departure.
- NPC dispatcher and dock operator IDs are stored on the docking order and returned in EGO polling snapshots.
- Added authenticated undocking API: `POST /characters/{id}/ships/{shipId}/undocking`.

**Important boundary:** this implements server-side logical operational progression. It does not execute a physical Unity transform, navigation corridor, braking or berth-alignment controller. NPC-owned autonomous ship arrivals/departures are not yet implemented because an authoritative NPC ship fleet and its vessel provisioning/berth setup are not present. Technical service, refuelling and security workflows remain future work.

### Planet ↔ Meridian freight
Added persistent `MeridianLogisticsState` and cargo shipment workflow in `Server/MeridianOperations.cs`, stored in the same AccountStore snapshot as New Eden inventories and Meridian docking.
- Outbound: `NEW_EDEN_WORKSHOP_WAREHOUSE → NEW_EDEN_REGIONAL_AIR_LOGISTICS_CENTER → NEW_EDEN_MAIN_SPACEPORT → NEW_EDEN_ORBITAL_CARGO_TERMINAL → MERIDIAN_CARGO_TERMINAL`.
- Inbound: reverse route.
- The regional air-logistics hub is a logical routing node only. Its exact physical placement is not approved and was not invented.
- Outbound shipment reservation deducts actual `WorkshopWarehouseOre`; inbound reservation deducts actual Meridian station ore stock. Delivery credits only the destination inventory after route hand-offs. No goods are created.
- Requests are idempotent by request ID and bind to the character, direction and quantity.
- Each world tick advances at most one logical route hand-off. This is a deterministic MVP state machine, not a claim about actual planetary or orbital travel duration.
- Meridian warehouse capacity is a nullable configuration. It intentionally remains unset rather than inventing a capacity; outbound shipments reach the station terminal and wait at `ARRIVED_AWAITING_STATION_CAPACITY` until configured. The existing New Eden workshop warehouse capacity is reused for inbound deliveries.

Added authenticated APIs:
- `GET /characters/{id}/meridian/logistics`
- `POST /characters/{id}/meridian/logistics/outbound`
- `POST /characters/{id}/meridian/logistics/inbound`

### Tests and remaining gates
Added `Server.Tests/MeridianOperationsTests.cs` for:
- dispatcher-driven RESERVED → APPROACHING → DOCKED;
- EGO-requested DEPARTING → DEPARTED and restoration of the previous orbital location;
- NPC assignment IDs;
- planet-to-station and station-to-planet cargo;
- idempotency and waiting for configured station warehouse capacity.

The C# tests, build, HTTP smoke tests and server runtime were not executed. No GitHub Actions workflow was triggered. No Unity Editor/scene/Play Mode/Player or Android build was run.

**Status:** SERVER LOGICAL NPC DISPATCH + EGO UNDOCKING + PERSISTENT PLANET/ORBIT/MERIDIAN ORE ROUTE IMPLEMENTED IN SOURCE; PHYSICAL AUTOPILOT, NPC FLEET, STATION CAPACITY CONFIGURATION AND RUNTIME VALIDATION PENDING.


## 28. Meridian NPC fleet and physical orbital route foundation 0.1

**Status:** DESIGN FOUNDATION / IMPLEMENTATION PENDING. This section does not claim that NPC ships or physical Unity movement have been implemented.

Created `docs/02_GAMEPLAY/MERIDIAN_NPC_FLEET_AND_ORBITAL_ROUTE_0_1.md` after reconciling the current server state, the approved planetary logistics direction and the existing `PlanetStart.Orbit.cs` references.

The specification establishes:
- NPC vessels must have an explicit NPC ownership identity; they must not be represented by fabricated player accounts or character IDs.
- NPC and player vessels must share the same authoritative berth inventory, compatibility rules, queue and station-wide logical ceiling.
- NPC vessel registration/state changes remain trusted server operations; player EGO endpoints must remain owner-scoped.
- The NPC lifecycle is scheduler → route validation → berth request → dispatcher assignment/queue → physical approach → server docking confirmation → service/cargo work → cleared departure → server release.
- The first physical orbital route must use the existing local scene references in `Assets/Scripts/PlanetStart.Orbit.cs`: New Eden approach `(70, 5, 392)`, Meridian station reference `(0, 9, 305)`, current docking approach reference `(0, 9, 281)`, freight buoy M-02 `(55, 11, 236)`, and existing orbit gates. These are local Unity coordinates, not physical orbital elements or real-world distances.
- The current `DockPoint` is only an approach reference until an actual station aperture and internal berth are identified and validated.
- The existing planet-to-Meridian ORE shipment ledger remains authoritative. Regional air hub, main spaceport and orbital cargo terminal remain logical nodes until physical positions are approved and built.

No fleet population, ship-class allocation, service duration, route duration, fuel use, cargo capacity or warehouse capacity was invented. The existing orbital freight NPC role is not treated as proof that a vessel is already provisioned.

**Not implemented in this slice:** NPC ship registry ownership discriminator, NPC ship provisioning, autonomous NPC docking/departure, Unity autopilot, physical station entry/berth geometry, collision/swept-volume validation, or physical planetary terminal placement. No C# tests, build, Unity Editor, scene, Play Mode, Windows Player, Android build or CI run was performed.

**Next implementation slice:** add explicit NPC ownership and trusted vessel provisioning to the authoritative registry, then schedule NPC arrivals/service/departures through the shared docking core. After that, connect server-approved orders to Unity movement using the existing orbital references and a validated station entry path.


## 29. NPC-owned Meridian vessel lifecycle 0.1 — source implementation

**Status:** SERVER SOURCE IMPLEMENTED / BUILD AND RUNTIME VALIDATION PENDING.

Implemented in this slice:
- Added `OwnerKind` (`PLAYER` / `NPC`), `OwnerNpcId`, mission ID/state and mission diagnostic fields to the authoritative ship registry record. Existing persisted records default to `PLAYER`.
- Docking orders now persist owner kind and NPC owner ID; idempotency is scoped to the full owner identity.
- Added trusted `AccountStore.ProvisionMeridianNpcVesselFromTrustedSystem`. Provisioning accepts known registered NPC/service identities, an existing canonical ship class, a unique ship ID and the currently supported `ROUND_TRIP` mission profile. No public client endpoint provisions NPC vessels.
- Added `MeridianNpcFleet.Advance` to schedule NPC docking through the same `MeridianDocking.Request` used by players. The fleet lifecycle progresses through `ARRIVAL_REQUESTED`, `DOCKING`, `SERVICE_HANDOFF`, `DEPARTURE_REQUESTED`, `DEPARTING` and `COMPLETE`.
- NPC and player vessels contend for the same berth inventory, compatibility filters, queue and logical station-wide ceiling.
- Player list/get/docking/undocking methods now explicitly reject NPC-owned ships. NPC vessel state is available only through a trusted internal server snapshot method.
- The shared world ticker advances both NPC docking operations and the NPC mission scheduler. NPC logical location is set to Meridian on docking and restored after departure.

Added four tests covering: full NPC logical round-trip and berth release; player EGO ownership isolation; NPC/player contention for one berth; and trusted NPC provisioning plus persistence across AccountStore restart.

**Boundaries:** `SERVICE_HANDOFF` currently does not perform repair, refuelling, cargo transfer or security work. No NPC fleet count or class allocation is preconfigured. No Unity transform movement, physical approach corridor, station entry aperture, geometric hull clearance or real-time client/server movement synchronization is implemented. No build, test, HTTP smoke test, Unity Editor, scene, Play Mode, Player build, Android build or CI workflow was run.

**Next gate:** validate server compilation and tests; then establish the actual station entry/berth geometry and movement protocol before implementing a Unity proxy-hull autopilot. The existing `DockPoint` remains an approach reference only.

**Superseded note:** the generic service hand-off described here was subsequently replaced by the persistent technical-inspection/security-clearance workflow in section 30 and the player EGO inspection API in section 31.


## 30. Persistent NPC station inspection and departure clearance 0.2

**Status:** SERVER SOURCE IMPLEMENTED / BUILD AND RUNTIME VALIDATION PENDING.

Added `Server/MeridianStationServices.cs` and connected it to the persistent AccountStore world tick. When an NPC vessel reaches DOCKED and enters `SERVICE_HANDOFF`, the scheduler creates exactly one service work order bound to that docking order. The service sequence is:

`QUEUED → TECHNICAL_INSPECTION → SECURITY_CLEARANCE → READY_FOR_DEPARTURE`.

The technical service role (`NPC-MERIDIAN-TECH-01`) is assigned to inspection; the security role (`NPC-MERIDIAN-SECURITY-01`) is assigned to departure clearance. Every active work step verifies owner identity, docking-order identity and DOCKED state, exact berth occupancy/ownership, berth operational state and vessel OPERATIONAL state. If any invariant fails, the work order becomes BLOCKED and the NPC vessel does not depart or release the berth. The service work order and role assignments persist across AccountStore restart. The fleet scheduler now waits in `WAITING_FOR_SERVICES` and only moves to `DEPARTURE_REQUESTED` after READY_FOR_DEPARTURE.

The NPC round-trip test was extended to assert the two service stages, role assignments, restart persistence during inspection, final departure clearance and berth release. This test has not been executed.

**Scope boundary:** this implements technical inspection and departure clearance only. It does not repair damaged ships, add fuel, load/unload cargo, change ship inventory or simulate detailed security/law enforcement. No service durations, rates, costs or material quantities were invented. No Unity route, physical entry geometry, proxy hull, or client/server transform synchronization was added. Unity remains the final integration stage per the user's instruction.


## 31. Player EGO inspection API 0.3

**Status:** SERVER SOURCE IMPLEMENTED / BUILD AND RUNTIME VALIDATION PENDING.

Added authenticated EGO-facing endpoints:
- `POST /characters/{id}/ships/{shipId}/services/inspection` — accepts an idempotency request ID and creates or returns a service work order.
- `GET /characters/{id}/ships/{shipId}/services` — returns work orders filtered to the authenticated account, character and ship.

The AccountStore verifies character/account ownership, player ownership of the vessel, and an authoritative DOCKED station order before accepting the request. Repeating the same request ID for the same owner/ship returns the existing work order; conflicting reuse is rejected. Player work orders use the same NPC technical inspection and security-clearance service roles as NPC fleet turnarounds. On READY_FOR_DEPARTURE the player ship remains docked; only a separate player/EGO undocking request begins departure. One new automated test covers the docked precondition, idempotency, ownership isolation, service progression and explicit player-controlled departure. It has not been run.

**Boundary:** this does not add natural-language EGO parsing, Unity EGO UI, repair, refuelling, cargo loading/unloading or a detailed security simulation. Those remain later server/client slices; Unity stays the final stage.


## 32. EGO departure safety gate 0.3.1

The AccountStore now checks for a service work order associated with the active docking order before accepting a player undocking request. If an inspection was requested, departure is rejected with `station-service-incomplete` until the work order reaches `READY_FOR_DEPARTURE`, or `station-service-blocked` if it failed. A ship with no requested inspection retains the existing direct undocking path. The check is ownership-scoped and bound to the exact active docking order; it does not release a berth on failure. The player EGO inspection test now asserts that departure is rejected before clearance and accepted after clearance. Test/build execution remains pending.


## 33. Persistent Meridian cargo dispatcher work orders 0.4

**Status:** SERVER SOURCE IMPLEMENTED / BUILD AND RUNTIME VALIDATION PENDING.

Extended the existing MeridianLogisticsState with persistent cargo work orders. Planet → Meridian shipments now require a station UNLOAD operation before station warehouse stock is credited. Meridian → planet shipments require a station LOAD operation before the route starts. Work orders are assigned to NPC-MERIDIAN-CARGO-01, bound to shipment and character, and exposed only in that character's logistics snapshot. State progression is QUEUED → IN_PROGRESS → COMPLETED; a capacity failure does not create inventory and returns the shipment to a capacity-wait state for a later retry.

The existing ORE source and destination ledgers remain authoritative: planetary workshop stock is reserved on outbound request; Meridian stock is reserved on inbound request; delivery is credited only after the station cargo operation and destination capacity check. No resources are created by the new work orders. No ship capacity, container size, carrier class, route time, fuel rate or physical terminal coordinate was invented.

Updated tests cover outbound unload, inbound load, dispatcher assignment, work-order progression and warehouse-capacity waiting. Tests/build were not run. These are server-side logical operations; no physical cargo actors, NPC flight or Unity animation are implemented. Unity remains the final stage.


## 34. Meridian berth clear-envelope validation 0.1

**Status:** SERVER SOURCE IMPLEMENTED / BUILD AND RUNTIME VALIDATION PENDING.

Extended trusted berth configuration with an optional explicit clear interior envelope in metres (length × width × height). When supplied, all three dimensions must be positive and the envelope must meet or exceed the derived berth-clear dimensions for every accepted ship class. A berth configured for multiple classes must fit the largest accepted class in every axis. Otherwise configuration is rejected with `berth-clear-envelope-too-small`.

The authoritative docking request and queue-promotion paths now filter explicitly dimensioned berths through the same three-axis fit check. Berth snapshots expose the envelope so dispatch/EGO-facing consumers can distinguish configured geometry. Legacy logical berth records with a null envelope remain compatible for source-level transition, but are explicitly **UNVERIFIED** for physical fit and must not be treated as evidence of safe geometry.

Added four tests covering an undersized dreadnought berth, exact dreadnought clearance, a mixed-class berth that fails its largest accepted hull, and legacy null-envelope visibility. Tests have not been run.

**Limits:** this validates axis-aligned clear envelopes only. It does not validate swept volumes, turning radius, approach corridors, aperture placement, structural thickness, adjacent-berth interference or the station's aggregate 1,000-ship physical capacity. No berth counts, class quotas or station geometry were invented. Unity remains deferred until the final stage.
