# MERIDIAN STATION FOUNDATION 1.0

**Date:** 13 December 2026  
**Status:** DESIGN FOUNDATION / PHYSICAL LAYOUT AUDIT STARTED — no runtime implementation claimed  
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
4. **External docking complexes** — large vessels and heavy cargo ships.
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
