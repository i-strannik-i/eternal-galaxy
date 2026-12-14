# Lev — UTC workshop shift MVP

**Status:** IMPLEMENTED · серверные сценарии проверены в интеграционной ветке
**NPC:** NPC-NE-002 — Лев, мастер  
**Clock:** real UTC (server clock), selected for this MVP.

## Fixed daily schedule

- 08:00–12:00 UTC — first work period.
- 12:00–13:00 UTC — break; no production.
- 13:00–17:00 UTC — second work period.
- 17:00–08:00 UTC — off shift.

This is a technical MVP schedule, not a final global schedule for every New Eden resident. It deliberately uses UTC and does not read the phone's local clock or a client-side clock.

## Production rule

- The workshop has one eligible production slot on each 30-minute UTC boundary inside the two work periods.
- A batch consumes 2 units of district ore and adds 1 alloy to district stock.
- Партия требует активного назначения Льва (NPC-NE-002), хотя бы одного работника, положительного навыка, исправного рабочего места, задачи alloy-smelting, сырья и места на складе.
- Break and off-shift slots do not produce.
- Сервер автоматически продвигает экономику каждые 15 секунд и при запросах. После паузы события рынка и производства обрабатываются в том же порядке, что при регулярных тиках. На общей границе рынка и мастерской сначала учитывается расход запасов рынком.
- The existing persisted workshop tick remains the catch-up cursor. No client device clock controls production.

## Snapshot task states

- `UNSTAFFED` — Lev is not the assigned lead or staffing is zero.
- `OFF_SHIFT` — outside the two UTC work periods.
- `BREAK` — 12:00–13:00 UTC.
- `WAITING_FOR_ORE` — on shift, but fewer than 2 ore are available.
- `OUTPUT_STORAGE_FULL` — on shift, but alloy storage is full.
- `PRODUCING` — on shift and the workshop has inputs and output capacity.

`WorkshopOperational` is true only during a work period when the lead/staffing, input, and output conditions are satisfied.

- `WORKSTATION_UNAVAILABLE` — рабочее место отключено или назначена другая задача. Лев остаётся у мастерской без рабочей анимации.

## Explicit limitations

- No wages, fatigue, skills, hiring, attendance records, work-order queue, or machine wear yet.
- Unity's `ArrivalServer.EdenState` DTO reads the additive workshop fields from the authenticated New Eden snapshot.
- After character spawn, the client polls the New Eden snapshot every 30 seconds and passes the server's `workshopTaskStatus` to Lev's resident controller.
- During `PRODUCING`, Lev walks to the workshop entrance and plays a lightweight procedural work pose with subtle alternating arm/tool motion. During `WAITING_FOR_ORE` or `OUTPUT_STORAGE_FULL`, he remains at the workshop but idles. During `BREAK`, he walks to the nearby rest point. During `OFF_SHIFT` or `UNSTAFFED`, he returns to his home position.
- If the server is unavailable or the player is offline, the client does not invent an authoritative shift state; Lev retains the pre-existing local ambient routine until a valid server status arrives.
- Client movement is a presentation layer only. It does not complete jobs, consume materials, or determine production.
- UTC schedule is intentionally an MVP choice. A future unified game clock would require an explicit migration of schedule semantics and saved tick handling.
- Старые сохранения могут содержать workshopLeadNpcId / workshopLeadName либо workshopEmployeeNpcId / workshopEmployeeName. Сервер читает обе формы, сохраняет согласованные алиасы и при конфликте использует запись сотрудника.
