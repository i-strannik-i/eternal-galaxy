# Инвентаризация исходного дерева

`2d635a0c7dee3c8146165b4554b30b1ab8d23136` · 885 tracked paths, 15 корневых областей.

| Корневой путь | Файлов |
| --- | ---: |
| .editorconfig | 1 |
| .gitignore | 1 |
| AGENTS.md | 1 |
| Art | 16 |
| Assets | 308 |
| CONTRIBUTING.md | 1 |
| DECISIONS.md | 1 |
| Documentation | 1 |
| Packages | 1 |
| ProjectSettings | 2 |
| README.md | 1 |
| Server | 49 |
| Server.Tests | 23 |
| docs | 466 |
| scripts | 13 |

## Unity сцены и префабы

| Asset | Скрипты по m_Script GUID |
| --- | --- |
| [Assets/Scenes/ArrivalTitle.unity](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scenes/ArrivalTitle.unity) | [Assets/Scripts/ArrivalTitle.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/ArrivalTitle.cs) |
| [Assets/Scenes/FlightPrototype.unity](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scenes/FlightPrototype.unity) | [Assets/Scripts/FlightPrototype.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/FlightPrototype.cs) |
| [Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity) | [Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs), [Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs), [Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs), [Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs) |
| [Assets/Scenes/NewEdenPlanetPreview.unity](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scenes/NewEdenPlanetPreview.unity) | [Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs) |
| [Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity) | [Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs), [Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs) |
| [Assets/Scenes/PlanetStart.unity](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scenes/PlanetStart.unity) | [Assets/Scripts/PlanetStart.cs](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Assets/Scripts/PlanetStart.cs) |

## HTTP registrations

| Source | Registration |
| --- | --- |
| [Server/AndroidUpdates.cs:14](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/AndroidUpdates.cs#L14) | `app.MapGet("/client/update", () =>` |
| [Server/ColonyChat.cs:24](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ColonyChat.cs#L24) | `var route = app.MapGroup("/characters/{id:guid}/chat");` |
| [Server/ColonyChat.cs:25](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ColonyChat.cs#L25) | `route.MapGet("", (Guid id, Guid? stream, long? after, HttpContext context, AccountStore store, TimeProvider time) =>` |
| [Server/ColonyChat.cs:32](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ColonyChat.cs#L32) | `route.MapPost("", (Guid id, Draft draft, HttpContext context, AccountStore store) =>` |
| [Server/EskinMarketEndpoints.cs:7](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/EskinMarketEndpoints.cs#L7) | `var route = app.MapGroup("/characters/{id:guid}/market");` |
| [Server/EskinMarketEndpoints.cs:8](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/EskinMarketEndpoints.cs#L8) | `route.MapGet("", (Guid id, HttpContext ctx, AccountStore store, TimeProvider time) =>` |
| [Server/EskinMarketEndpoints.cs:11](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/EskinMarketEndpoints.cs#L11) | `route.MapPost("/goods/listings", (Guid id, GoodsMarketListRequest request,` |
| [Server/EskinMarketEndpoints.cs:15](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/EskinMarketEndpoints.cs#L15) | `route.MapPost("/goods/listings/{listingId:guid}/purchase", (Guid id, Guid listingId,` |
| [Server/EskinMarketEndpoints.cs:19](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/EskinMarketEndpoints.cs#L19) | `route.MapPost("/goods/listings/{listingId:guid}/cancel", (Guid id, Guid listingId,` |
| [Server/LanPairing.cs:21](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/LanPairing.cs#L21) | `app.MapPost("/client/pair/start", (StartRequest request, HttpContext context) => Start(request, context));` |
| [Server/LanPairing.cs:22](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/LanPairing.cs#L22) | `app.MapPost("/client/pair/finish", (FinishRequest request, HttpContext context) => Finish(request, context));` |
| [Server/LanPairing.cs:23](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/LanPairing.cs#L23) | `app.MapGet("/client/pair/desktop", Desktop);` |
| [Server/Program.cs:116](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L116) | `app.MapGet("/system/helios", (HttpContext context, AccountStore store, HeliosSystemState system) =>` |
| [Server/Program.cs:125](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L125) | `app.MapGet("/health", (YandexLogin login) => Results.Ok(new` |
| [Server/Program.cs:129](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L129) | `app.MapPost("/auth/alpha/register", (AlphaRegistration entry, AccountStore store) =>` |
| [Server/Program.cs:139](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L139) | `app.MapPost("/auth/yandex/start", (YandexLogin login) =>` |
| [Server/Program.cs:148](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L148) | `app.MapGet("/auth/yandex/callback", async (string? state, string? code, string? error,` |
| [Server/Program.cs:158](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L158) | `app.MapPost("/auth/yandex/finish", (FinishLogin intent, YandexLogin login, AccountStore store) =>` |
| [Server/Program.cs:165](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L165) | `app.MapPost("/auth/logout", (HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:173](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L173) | `app.MapGet("/organizations", (HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:179](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L179) | `app.MapPost("/organizations", (OrganizationDraft draft, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:191](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L191) | `app.MapGet("/organizations/{id:guid}", (Guid id, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:199](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L199) | `app.MapGet("/characters", (HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:202](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L202) | `app.MapPost("/characters", (CharacterDraft draft, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:212](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L212) | `app.MapGet("/characters/{id:guid}", (Guid id, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:220](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L220) | `app.MapGet("/characters/{id:guid}/kern", (Guid id, HttpContext context, AccountStore store, TimeProvider clock) =>` |
| [Server/Program.cs:228](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L228) | `app.MapPost("/characters/{id:guid}/kern/claim", (Guid id, HttpContext context, AccountStore store, TimeProvider clock) =>` |
| [Server/Program.cs:236](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L236) | `app.MapPost("/characters/{id:guid}/kern/dispatch", (Guid id, KernDispatchRequest request, HttpContext context, AccountStore store, TimeProvider clock) =>` |
| [Server/Program.cs:245](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L245) | `app.MapGet("/characters/{id:guid}/ships", (Guid id, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:253](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L253) | `app.MapGet("/characters/{id:guid}/ships/{shipId:guid}", (Guid id, Guid shipId,` |
| [Server/Program.cs:263](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L263) | `app.MapGet("/characters/{id:guid}/shipyard/offers", (Guid id, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:270](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L270) | `app.MapPost("/characters/{id:guid}/shipyard/purchases", (Guid id,` |
| [Server/Program.cs:286](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L286) | `app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/docking", (Guid id, Guid shipId,` |
| [Server/Program.cs:308](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L308) | `app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/navigation", (Guid id, Guid shipId,` |
| [Server/Program.cs:324](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L324) | `app.MapGet("/characters/{id:guid}/ships/{shipId:guid}/navigation", (Guid id, Guid shipId,` |
| [Server/Program.cs:332](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L332) | `app.MapGet("/characters/{id:guid}/ships/{shipId:guid}/docking", (Guid id, Guid shipId,` |
| [Server/Program.cs:345](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L345) | `app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/docking/{orderId:guid}/cancel",` |
| [Server/Program.cs:362](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L362) | `app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/undocking", (Guid id, Guid shipId,` |
| [Server/Program.cs:378](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L378) | `app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/services/inspection", (Guid id,` |
| [Server/Program.cs:397](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L397) | `app.MapGet("/characters/{id:guid}/ships/{shipId:guid}/services", (Guid id,` |
| [Server/Program.cs:413](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L413) | `app.MapGet("/characters/{id:guid}/meridian/overview", (Guid id,` |
| [Server/Program.cs:424](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L424) | `app.MapGet("/characters/{id:guid}/meridian/logistics", (Guid id, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:431](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L431) | `app.MapPost("/characters/{id:guid}/meridian/logistics/outbound", (Guid id,` |
| [Server/Program.cs:447](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L447) | `app.MapPost("/characters/{id:guid}/meridian/logistics/{shipmentId:guid}/cancel", (Guid id, Guid shipmentId,` |
| [Server/Program.cs:459](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L459) | `app.MapPost("/characters/{id:guid}/meridian/logistics/inbound", (Guid id,` |
| [Server/Program.cs:476](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L476) | `app.MapGet("/characters/{id:guid}/new-eden",` |
| [Server/Program.cs:479](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L479) | `app.MapPost("/characters/{id:guid}/new-eden",` |
| [Server/Program.cs:482](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L482) | `app.MapGet("/characters/{id:guid}/new-eden/logistics", (Guid id, HttpContext context, AccountStore store) =>` |
| [Server/Program.cs:489](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L489) | `app.MapPost("/characters/{id:guid}/new-eden/logistics/cargo", (Guid id,` |
| [Server/Program.cs:506](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/Program.cs#L506) | `app.MapPost("/characters/{id:guid}/new-eden/logistics/dispatch", (Guid id,` |
| [Server/ShipFittingEndpoints.cs:9](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipFittingEndpoints.cs#L9) | `var routes = app.MapGroup("/characters/{id:guid}/ships/{shipId:guid}/fitting");` |
| [Server/ShipFittingEndpoints.cs:10](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipFittingEndpoints.cs#L10) | `routes.MapGet("", (Guid id, Guid shipId, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipFittingEndpoints.cs:16](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipFittingEndpoints.cs#L16) | `routes.MapPost("/install", (Guid id, Guid shipId, ShipModuleInstallRequest request,` |
| [Server/ShipFittingEndpoints.cs:19](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipFittingEndpoints.cs#L19) | `routes.MapPost("/remove", (Guid id, Guid shipId, ShipModuleRemoveRequest request,` |
| [Server/ShipFittingEndpoints.cs:22](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipFittingEndpoints.cs#L22) | `routes.MapPost("/hangar/load", (Guid id, Guid shipId, ShipHangarRequest request,` |
| [Server/ShipFittingEndpoints.cs:25](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipFittingEndpoints.cs#L25) | `routes.MapPost("/hangar/unload", (Guid id, Guid shipId, ShipHangarRequest request,` |
| [Server/ShipProductionEndpoints.cs:7](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L7) | `var routes = app.MapGroup("/characters/{id:guid}/ship-production");` |
| [Server/ShipProductionEndpoints.cs:8](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L8) | `routes.MapGet("/catalog", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:12](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L12) | `routes.MapGet("/blueprints", (Guid id, Guid? organizationId, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:15](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L15) | `routes.MapGet("/offers", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:17](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L17) | `routes.MapPost("/offers/purchase", (Guid id, BlueprintPurchaseRequest request,` |
| [Server/ShipProductionEndpoints.cs:20](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L20) | `routes.MapGet("/listings", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:27](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L27) | `routes.MapPost("/listings", (Guid id, BlueprintListRequest request, HttpContext ctx,` |
| [Server/ShipProductionEndpoints.cs:30](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L30) | `routes.MapPost("/listings/{listingId:guid}/cancel", (Guid id, Guid listingId,` |
| [Server/ShipProductionEndpoints.cs:34](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L34) | `routes.MapPost("/listings/{listingId:guid}/purchase", (Guid id, Guid listingId,` |
| [Server/ShipProductionEndpoints.cs:37](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L37) | `routes.MapGet("/preview", (Guid id, Guid blueprintId, string siteId,` |
| [Server/ShipProductionEndpoints.cs:41](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L41) | `routes.MapPost("/orders", (Guid id, BuildOrderRequest request, HttpContext ctx,` |
| [Server/ShipProductionEndpoints.cs:44](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L44) | `routes.MapGet("/orders", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:46](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L46) | `routes.MapGet("/orders/{orderId:guid}", (Guid id, Guid orderId, HttpContext ctx,` |
| [Server/ShipProductionEndpoints.cs:49](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L49) | `routes.MapPost("/orders/{orderId:guid}/cancel", (Guid id, Guid orderId,` |
| [Server/ShipProductionEndpoints.cs:53](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L53) | `routes.MapGet("/module-catalog", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:62](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L62) | `routes.MapPost("/module-orders", (Guid id, ModuleBuildRequest request, HttpContext ctx,` |
| [Server/ShipProductionEndpoints.cs:65](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L65) | `routes.MapGet("/module-orders", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:67](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L67) | `routes.MapGet("/module-orders/{orderId:guid}", (Guid id, Guid orderId, HttpContext ctx,` |
| [Server/ShipProductionEndpoints.cs:70](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L70) | `routes.MapPost("/module-orders/{orderId:guid}/cancel", (Guid id, Guid orderId,` |
| [Server/ShipProductionEndpoints.cs:74](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L74) | `routes.MapGet("/industry", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>` |
| [Server/ShipProductionEndpoints.cs:79](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L79) | `routes.MapPost("/industry/extract", (Guid id, NewEdenExtractRequest request, HttpContext ctx,` |
| [Server/ShipProductionEndpoints.cs:82](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/ShipProductionEndpoints.cs#L82) | `routes.MapPost("/industry/process", (Guid id, NewEdenProcessRequest request, HttpContext ctx,` |
| [Server/WorldReplication.cs:31](https://github.com/i-strannik-i/eternal-galaxy/blob/2d635a0c7dee3c8146165b4554b30b1ab8d23136/Server/WorldReplication.cs#L31) | `app.MapPost("/characters/{id:guid}/world/arrival", (Guid id, Input input, HttpContext context,` |

## Полное дерево

```text
.editorconfig
.gitignore
AGENTS.md
Art/Ships/Industrial/Kern/kern.blend
Art/Ships/Industrial/Kern/kern.glb
Art/Ships/Industrial/Kern/kern_livery.png
Art/Ships/Industrial/Kern/model.json
Art/Ships/Industrial/Kern/previews/01-bow-starboard.png
Art/Ships/Industrial/Kern/previews/02-stern-port.png
Art/Ships/Industrial/Kern/previews/03-drill-and-landing.png
Art/Ships/Industrial/Kern/previews/04-dorsal.png
Art/Ships/Patrol/Rubezh-R07/README.md
Art/Ships/Patrol/Rubezh-R07/model.json
Art/Ships/Patrol/Rubezh-R07/previews/01-rubezh-beam.png
Art/Ships/Patrol/Rubezh-R07/previews/02-rubezh-pulse.png
Art/Ships/Patrol/Rubezh-R07/previews/03-rubezh-vector.png
Art/Ships/Patrol/Rubezh-R07/previews/04-rubezh-shield-and-engines.png
Art/Ships/Patrol/Rubezh-R07/rubezh-r07.blend
Art/Ships/README.md
Assets/Art.meta
Assets/Art/NewEdenRegional.meta
Assets/Art/NewEdenRegional/NewEdenRegionMaterials.png
Assets/Art/NewEdenRegional/NewEdenRegionMaterials.png.meta
Assets/Data.meta
Assets/Data/World.meta
Assets/Editor.meta
Assets/Editor/World.meta
Assets/Editor/World/HeliosSurveyPlayModeValidation.cs
Assets/Editor/World/HeliosSurveyPlayModeValidation.cs.meta
Assets/Editor/World/NewEdenAndroidBuild.cs
Assets/Editor/World/NewEdenAndroidBuild.cs.meta
Assets/Editor/World/NewEdenFoliageProfile.cs
Assets/Editor/World/NewEdenFoliageProfile.cs.meta
Assets/Editor/World/NewEdenTerrainGridImporter.cs
Assets/Editor/World/NewEdenTerrainGridImporter.cs.meta
Assets/Editor/World/UnityValidation.cs
Assets/Editor/World/UnityValidation.cs.meta
Assets/Resources.meta
Assets/Resources/Arrival.meta
Assets/Resources/Arrival/NewEdenDawn.png
Assets/Resources/Arrival/NewEdenDawn.png.meta
Assets/Resources/Colonists.meta
Assets/Resources/Colonists/Eyes.png
Assets/Resources/Colonists/Eyes.png.meta
Assets/Resources/Colonists/Female.fbx
Assets/Resources/Colonists/Female.fbx.meta
Assets/Resources/Colonists/FemaleColor.png
Assets/Resources/Colonists/FemaleColor.png.meta
Assets/Resources/Colonists/Male.fbx
Assets/Resources/Colonists/Male.fbx.meta
Assets/Resources/Colonists/MaleColor.png
Assets/Resources/Colonists/MaleColor.png.meta
Assets/Resources/Colony.meta
Assets/Resources/Colony/AshSurface.jpg
Assets/Resources/Colony/AshSurface.jpg.meta
Assets/Resources/Colony/CelestialSky.cginc
Assets/Resources/Colony/CelestialSky.cginc.meta
Assets/Resources/Colony/ColonyRain.shader
Assets/Resources/Colony/ColonyRain.shader.meta
Assets/Resources/Colony/ColonySky.shader
Assets/Resources/Colony/ColonySky.shader.meta
Assets/Resources/Colony/ColonySurface.shader
Assets/Resources/Colony/ColonySurface.shader.meta
Assets/Resources/Colony/Concrete.jpg
Assets/Resources/Colony/Concrete.jpg.meta
Assets/Resources/Colony/DaySky.hdr
Assets/Resources/Colony/DaySky.hdr.meta
Assets/Resources/Colony/EdenCanopy.png
Assets/Resources/Colony/EdenCanopy.png.meta
Assets/Resources/Colony/EdenClouds.jpg
Assets/Resources/Colony/EdenClouds.jpg.meta
Assets/Resources/Colony/EdenSurface.jpg
Assets/Resources/Colony/EdenSurface.jpg.meta
Assets/Resources/Colony/EskinPortrait.jpg
Assets/Resources/Colony/EskinPortrait.jpg.meta
Assets/Resources/Colony/EskinPortraitBlink.jpg
Assets/Resources/Colony/EskinPortraitBlink.jpg.meta
Assets/Resources/Colony/GalacticSky.jpg
Assets/Resources/Colony/GalacticSky.jpg.meta
Assets/Resources/Colony/GranSurface.jpg
Assets/Resources/Colony/GranSurface.jpg.meta
Assets/Resources/Colony/Ground.jpg
Assets/Resources/Colony/Ground.jpg.meta
Assets/Resources/Colony/HeliosTerrain.shader
Assets/Resources/Colony/HeliosTerrain.shader.meta
Assets/Resources/Colony/KernSafetyField.shader
Assets/Resources/Colony/KernSafetyField.shader.meta
Assets/Resources/Colony/MeridianHangar.shader
Assets/Resources/Colony/MeridianHangar.shader.meta
Assets/Resources/Colony/MeridianHull.shader
Assets/Resources/Colony/MeridianHull.shader.meta
Assets/Resources/Colony/NewEdenRiver.shader
Assets/Resources/Colony/NewEdenRiver.shader.meta
Assets/Resources/Colony/OrbitSky.shader
Assets/Resources/Colony/OrbitSky.shader.meta
Assets/Resources/Colony/OrbitalAtmosphere.shader
Assets/Resources/Colony/OrbitalAtmosphere.shader.meta
Assets/Resources/Colony/OrbitalBody.shader
Assets/Resources/Colony/OrbitalBody.shader.meta
Assets/Resources/Colony/PlanetFlightSurface.shader
Assets/Resources/Colony/PlanetFlightSurface.shader.meta
Assets/Resources/Colony/RouteMarkers.shader
Assets/Resources/Colony/RouteMarkers.shader.meta
Assets/Resources/Colony/SelenaSurface.jpg
Assets/Resources/Colony/SelenaSurface.jpg.meta
Assets/Resources/Colony/StellarLighting.cginc
Assets/Resources/Colony/StellarLighting.cginc.meta
Assets/Resources/Colony/ValleyBranchAtlas.png
Assets/Resources/Colony/ValleyBranchAtlas.png.meta
Assets/Resources/Colony/ValleyFoliage.shader
Assets/Resources/Colony/ValleyFoliage.shader.meta
Assets/Resources/Ships.meta
Assets/Resources/Ships/Kern.meta
Assets/Resources/Ships/Kern/Kern.fbx
Assets/Resources/Ships/Kern/Kern.fbx.meta
Assets/Resources/Ships/Kern/KernLivery.png
Assets/Resources/Ships/Kern/KernLivery.png.meta
Assets/Resources/World.meta
Assets/Resources/World/HeliosOfflineEpoch.json
Assets/Resources/World/HeliosOfflineEpoch.json.meta
Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json
Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json.meta
Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json
Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json.meta
Assets/Resources/World/NewEdenNavigationLabels_0_3.json
Assets/Resources/World/NewEdenNavigationLabels_0_3.json.meta
Assets/Resources/World/NewEdenNavigationMap_0_3.png
Assets/Resources/World/NewEdenNavigationMap_0_3.png.meta
Assets/Resources/World/new_eden_city_registry_0_1.json
Assets/Resources/World/new_eden_city_registry_0_1.json.meta
Assets/Scenes.meta
Assets/Scenes/ArrivalTitle.unity
Assets/Scenes/ArrivalTitle.unity.meta
Assets/Scenes/FlightPrototype.unity
Assets/Scenes/FlightPrototype.unity.meta
Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity
Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity.meta
Assets/Scenes/NewEdenPlanetPreview.unity
Assets/Scenes/NewEdenPlanetPreview.unity.meta
Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity
Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity.meta
Assets/Scenes/PlanetStart.unity
Assets/Scenes/PlanetStart.unity.meta
Assets/Scripts.meta
Assets/Scripts/AlphaDevice.cs
Assets/Scripts/AlphaDevice.cs.meta
Assets/Scripts/ArrivalClientUpdate.cs
Assets/Scripts/ArrivalClientUpdate.cs.meta
Assets/Scripts/ArrivalLanDiscovery.cs
Assets/Scripts/ArrivalLanDiscovery.cs.meta
Assets/Scripts/ArrivalRequest.cs
Assets/Scripts/ArrivalRequest.cs.meta
Assets/Scripts/ArrivalServer.Market.cs
Assets/Scripts/ArrivalServer.Market.cs.meta
Assets/Scripts/ArrivalServer.cs
Assets/Scripts/ArrivalServer.cs.meta
Assets/Scripts/ArrivalTitle.cs
Assets/Scripts/ArrivalTitle.cs.meta
Assets/Scripts/CharacterCreator.cs
Assets/Scripts/CharacterCreator.cs.meta
Assets/Scripts/ColonistAppearance.cs
Assets/Scripts/ColonistAppearance.cs.meta
Assets/Scripts/FlightPrototype.cs
Assets/Scripts/FlightPrototype.cs.meta
Assets/Scripts/HeliosBodyModels.cs
Assets/Scripts/HeliosBodyModels.cs.meta
Assets/Scripts/HeliosStarlight.cs
Assets/Scripts/HeliosStarlight.cs.meta
Assets/Scripts/HeliosSurvey.cs
Assets/Scripts/HeliosSurvey.cs.meta
Assets/Scripts/KernNetwork.cs
Assets/Scripts/KernNetwork.cs.meta
Assets/Scripts/KernOfflineService.cs
Assets/Scripts/KernOfflineService.cs.meta
Assets/Scripts/KernSafetyField.cs
Assets/Scripts/KernSafetyField.cs.meta
Assets/Scripts/KernVisual.cs
Assets/Scripts/KernVisual.cs.meta
Assets/Scripts/LanPairingCode.cs
Assets/Scripts/LanPairingCode.cs.meta
Assets/Scripts/LanServerProof.cs
Assets/Scripts/LanServerProof.cs.meta
Assets/Scripts/MeridianHangarInterior.cs
Assets/Scripts/MeridianHangarInterior.cs.meta
Assets/Scripts/MeridianStationVisual.cs
Assets/Scripts/MeridianStationVisual.cs.meta
Assets/Scripts/MeridianVisualMesh.cs
Assets/Scripts/MeridianVisualMesh.cs.meta
Assets/Scripts/NewEdenRiverReflection.cs
Assets/Scripts/NewEdenRiverReflection.cs.meta
Assets/Scripts/NicknameInput.cs
Assets/Scripts/NicknameInput.cs.meta
Assets/Scripts/PlanetStart.Academy.cs
Assets/Scripts/PlanetStart.Academy.cs.meta
Assets/Scripts/PlanetStart.Architecture.cs
Assets/Scripts/PlanetStart.Architecture.cs.meta
Assets/Scripts/PlanetStart.Celestial.cs
Assets/Scripts/PlanetStart.Celestial.cs.meta
Assets/Scripts/PlanetStart.Chat.cs
Assets/Scripts/PlanetStart.Chat.cs.meta
Assets/Scripts/PlanetStart.Conversations.cs
Assets/Scripts/PlanetStart.Conversations.cs.meta
Assets/Scripts/PlanetStart.Eden.cs
Assets/Scripts/PlanetStart.Eden.cs.meta
Assets/Scripts/PlanetStart.Eskin.cs
Assets/Scripts/PlanetStart.Eskin.cs.meta
Assets/Scripts/PlanetStart.EskinMarket.cs
Assets/Scripts/PlanetStart.EskinMarket.cs.meta
Assets/Scripts/PlanetStart.FlightHud.cs
Assets/Scripts/PlanetStart.FlightHud.cs.meta
Assets/Scripts/PlanetStart.FlightSchool.cs
Assets/Scripts/PlanetStart.FlightSchool.cs.meta
Assets/Scripts/PlanetStart.FlightViewMenu.cs
Assets/Scripts/PlanetStart.FlightViewMenu.cs.meta
Assets/Scripts/PlanetStart.HudLayout.cs
Assets/Scripts/PlanetStart.HudLayout.cs.meta
Assets/Scripts/PlanetStart.Kern.cs
Assets/Scripts/PlanetStart.Kern.cs.meta
Assets/Scripts/PlanetStart.KernOverflight.cs
Assets/Scripts/PlanetStart.KernOverflight.cs.meta
Assets/Scripts/PlanetStart.Landscape.cs
Assets/Scripts/PlanetStart.Landscape.cs.meta
Assets/Scripts/PlanetStart.MeridianHangar.cs
Assets/Scripts/PlanetStart.MeridianHangar.cs.meta
Assets/Scripts/PlanetStart.Navigation.cs
Assets/Scripts/PlanetStart.Navigation.cs.meta
Assets/Scripts/PlanetStart.OfflineSky.cs
Assets/Scripts/PlanetStart.OfflineSky.cs.meta
Assets/Scripts/PlanetStart.Orbit.cs
Assets/Scripts/PlanetStart.Orbit.cs.meta
Assets/Scripts/PlanetStart.PlanetCruise.cs
Assets/Scripts/PlanetStart.PlanetCruise.cs.meta
Assets/Scripts/PlanetStart.PlanetMap.cs
Assets/Scripts/PlanetStart.PlanetMap.cs.meta
Assets/Scripts/PlanetStart.Settlement.cs
Assets/Scripts/PlanetStart.Settlement.cs.meta
Assets/Scripts/PlanetStart.SpaceTargets.cs
Assets/Scripts/PlanetStart.SpaceTargets.cs.meta
Assets/Scripts/PlanetStart.Spaceport.cs
Assets/Scripts/PlanetStart.Spaceport.cs.meta
Assets/Scripts/PlanetStart.SpeedSelection.cs
Assets/Scripts/PlanetStart.SpeedSelection.cs.meta
Assets/Scripts/PlanetStart.Survey.cs
Assets/Scripts/PlanetStart.Survey.cs.meta
Assets/Scripts/PlanetStart.ValleyFlight.cs
Assets/Scripts/PlanetStart.ValleyFlight.cs.meta
Assets/Scripts/PlanetStart.VisualDevelopment.cs
Assets/Scripts/PlanetStart.VisualDevelopment.cs.meta
Assets/Scripts/PlanetStart.Weather.cs
Assets/Scripts/PlanetStart.Weather.cs.meta
Assets/Scripts/PlanetStart.Woodland.cs
Assets/Scripts/PlanetStart.Woodland.cs.meta
Assets/Scripts/PlanetStart.WorldReplication.cs
Assets/Scripts/PlanetStart.WorldReplication.cs.meta
Assets/Scripts/PlanetStart.cs
Assets/Scripts/PlanetStart.cs.meta
Assets/Scripts/SettlementQuests.cs
Assets/Scripts/SettlementQuests.cs.meta
Assets/Scripts/World.meta
Assets/Scripts/World/Cities.meta
Assets/Scripts/World/Cities/CityDefinition.cs
Assets/Scripts/World/Cities/CityDefinition.cs.meta
Assets/Scripts/World/Orbital.meta
Assets/Scripts/World/Orbital/NewEdenKernCourier.cs
Assets/Scripts/World/Orbital/NewEdenKernCourier.cs.meta
Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs
Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs.meta
Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs
Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs.meta
Assets/Scripts/World/Orbital/NewEdenOrbitalSettlements.cs
Assets/Scripts/World/Orbital/NewEdenOrbitalSettlements.cs.meta
Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs
Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs.meta
Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs
Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs.meta
Assets/Scripts/World/Orbital/NewEdenPlanetFlight.Woodland.cs
Assets/Scripts/World/Orbital/NewEdenPlanetFlight.Woodland.cs.meta
Assets/Scripts/World/Orbital/NewEdenPlanetFlight.cs
Assets/Scripts/World/Orbital/NewEdenPlanetFlight.cs.meta
Assets/Scripts/World/Orbital/NewEdenRegionalStructures.cs
Assets/Scripts/World/Orbital/NewEdenRegionalStructures.cs.meta
Assets/Scripts/World/Orbital/NewEdenRegionalTerrain.cs
Assets/Scripts/World/Orbital/NewEdenRegionalTerrain.cs.meta
Assets/Scripts/World/Orbital/NewEdenRegionalView.cs
Assets/Scripts/World/Orbital/NewEdenRegionalView.cs.meta
Assets/Scripts/World/Orbital/NewEdenStreetLife.cs
Assets/Scripts/World/Orbital/NewEdenStreetLife.cs.meta
Assets/Scripts/World/Population.meta
Assets/Scripts/World/Population/PopulationAccounting.cs
Assets/Scripts/World/Population/PopulationAccounting.cs.meta
Assets/Scripts/World/Population/PopulationLedger.cs
Assets/Scripts/World/Population/PopulationLedger.cs.meta
Assets/Scripts/World/Topology.meta
Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs
Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs.meta
Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs
Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs.meta
Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs
Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta
Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs
Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs.meta
Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs
Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs.meta
Assets/Scripts/World/Topology/NewEdenTerrainGridAsset.cs
Assets/Scripts/World/Topology/NewEdenTerrainGridAsset.cs.meta
Assets/Scripts/World/Topology/NewEdenTopologyMaskData.cs
Assets/Scripts/World/Topology/NewEdenTopologyMaskData.cs.meta
Assets/Shaders.meta
Assets/Shaders/NewEdenOrbital.meta
Assets/Shaders/NewEdenOrbital/NewEdenRegional.shader
Assets/Shaders/NewEdenOrbital/NewEdenRegional.shader.meta
Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader
Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader.meta
Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader
Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader.meta
Assets/Shaders/NewEdenOrbital/OrbitalLand.shader
Assets/Shaders/NewEdenOrbital/OrbitalLand.shader.meta
Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader
Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader.meta
Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc
Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc.meta
Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader
Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader.meta
Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc
Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc.meta
Assets/link.xml
Assets/link.xml.meta
CONTRIBUTING.md
DECISIONS.md
Documentation/Development/UNITY_SCENE_REPAIR_1_1_REPORT.md
Packages/manifest.json
ProjectSettings/EditorBuildSettings.asset
ProjectSettings/ProjectVersion.txt
README.md
Server.Tests/EskinMarketTests.cs
Server.Tests/EternalGalaxy.Server.Tests.csproj
Server.Tests/HeliosSystemEphemerisTests.cs
Server.Tests/KernServiceTests.cs
Server.Tests/MeridianAcquisitionNavigationTests.cs
Server.Tests/MeridianBootstrapTests.cs
Server.Tests/MeridianDockingTests.cs
Server.Tests/MeridianLedgerAccountStoreTests.cs
Server.Tests/MeridianNpcFleetBootstrapTests.cs
Server.Tests/MeridianOperationsTests.cs
Server.Tests/MeridianShipClassCatalogTests.cs
Server.Tests/MeridianShipRegistryTests.cs
Server.Tests/NewEdenApiIntegrationTests.cs
Server.Tests/NewEdenEconomyTests.cs
Server.Tests/NewEdenIndustryTests.cs
Server.Tests/NewEdenLogisticsTests.cs
Server.Tests/NewEdenNpcRegistryTests.cs
Server.Tests/ResourceLedgerLegacyAdapterTests.cs
Server.Tests/ResourceLedgerMigrationGateTests.cs
Server.Tests/ResourceLedgerMigrationTests.cs
Server.Tests/ResourceLedgerTests.cs
Server.Tests/ShipModuleFittingProductionTests.cs
Server.Tests/ShipProductionTests.cs
Server/AccountStore.Blueprints.cs
Server/AccountStore.EskinMarket.cs
Server/AccountStore.KernCargo.cs
Server/AccountStore.KernService.cs
Server/AccountStore.MeridianTypedCargo.cs
Server/AccountStore.ModuleProduction.cs
Server/AccountStore.NewEdenIndustry.cs
Server/AccountStore.ShipFitting.cs
Server/AccountStore.ShipProduction.cs
Server/AccountStore.cs
Server/AndroidUpdates.cs
Server/ColonyChat.cs
Server/CorporateSystem.cs
Server/Data/helios_triad_v4_1.json
Server/Data/new_eden_kern_alpha_rc.json
Server/EskinMarketCatalog.cs
Server/EskinMarketEndpoints.cs
Server/EternalGalaxy.Server.csproj
Server/HeliosSystemEphemeris.cs
Server/LanPairing.cs
Server/LanTestServer.cs
Server/MeridianAcquisitionNavigation.cs
Server/MeridianBootstrap.cs
Server/MeridianDocking.cs
Server/MeridianNpcFleet.cs
Server/MeridianNpcFleetBootstrap.cs
Server/MeridianOperations.cs
Server/MeridianShipClassCatalog.cs
Server/MeridianStationServices.cs
Server/ModuleProductionState.cs
Server/NewEdenEconomy.cs
Server/NewEdenIndustry.cs
Server/NewEdenKernProfile.cs
Server/NewEdenLogistics.cs
Server/NewEdenNpcRegistry.cs
Server/Program.cs
Server/Properties/AssemblyInfo.cs
Server/ResourceLedger.cs
Server/ResourceLedgerLegacyAdapter.cs
Server/ResourceLedgerMigration.cs
Server/ResourceLedgerMigrationGate.cs
Server/ShipFittingCatalog.cs
Server/ShipFittingEndpoints.cs
Server/ShipModuleCatalog.cs
Server/ShipProductionCatalog.cs
Server/ShipProductionEndpoints.cs
Server/ShipProductionState.cs
Server/WorldReplication.cs
Server/YandexLogin.cs
docs/01_PRODUCT/PROJECT_OVERVIEW.md
docs/01_PRODUCT/ROADMAP.md
docs/02_GAMEPLAY/ACCOUNT_ENTRY.md
docs/02_GAMEPLAY/CORPORATE_SYSTEM.md
docs/02_GAMEPLAY/EGO_MENU_HIERARCHY_0_1.md
docs/02_GAMEPLAY/EGO_MENU_PROTOTYPE_0_1.html
docs/02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md
docs/02_GAMEPLAY/KERN_PLANETARY_BOOTSTRAP_0_1.md
docs/02_GAMEPLAY/MERIDIAN_CONSOLIDATED_BASELINE_0_1.md
docs/02_GAMEPLAY/MERIDIAN_NPC_FLEET_AND_ORBITAL_ROUTE_0_1.md
docs/02_GAMEPLAY/MERIDIAN_NPC_FLEET_BOOTSTRAP_CONFIGURATION_0_1.md
docs/02_GAMEPLAY/MERIDIAN_SERVER_BOOTSTRAP_CONFIGURATION_0_1.md
docs/02_GAMEPLAY/MERIDIAN_SHIPYARD_AND_NAVIGATION_0_1.md
docs/02_GAMEPLAY/MERIDIAN_SHIP_REGISTRY_0_1.md
docs/02_GAMEPLAY/MINING_AND_INDUSTRY_RESOURCE_CATALOG_1_0.md
docs/02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md
docs/02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_MIGRATION_AUDIT_1_0.md
docs/02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md
docs/02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_AUDIT_0_2.md
docs/02_GAMEPLAY/PLANETARY_MINING_UI_REFERENCE_0_1.md
docs/02_GAMEPLAY/PLANET_START.md
docs/02_GAMEPLAY/SHIP_BLUEPRINT_RESOURCE_AUDIT_0_1.md
docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.json
docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.md
docs/02_GAMEPLAY/SHIP_FITTING_LIMITS_AND_HANGARS_0_1.md
docs/02_GAMEPLAY/SHIP_MODEL_BLUEPRINT_BINDINGS_0_1.md
docs/02_GAMEPLAY/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1.md
docs/02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md
docs/02_GAMEPLAY/SPACE_COMBAT_SCENE_REFERENCE_0_1.md
docs/02_GAMEPLAY/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md
docs/02_GAMEPLAY/UNIFIED_SHIP_FITTING_0_1.md
docs/02_GAMEPLAY/references/planetary-mining/01-planet-selection.png
docs/02_GAMEPLAY/references/planetary-mining/02-resource-yield.png
docs/02_GAMEPLAY/references/planetary-mining/03-drill-allocation.png
docs/02_GAMEPLAY/references/planetary-mining/04-active-extraction.png
docs/02_GAMEPLAY/references/space-combat/01-enemy-ships.png
docs/02_GAMEPLAY/references/space-combat/02-enemy-wrecks.png
docs/03_WORLD/HELIOS_SYSTEM.md
docs/03_WORLD/NEW_EDEN/ALPHA_RULES.md
docs/03_WORLD/NEW_EDEN/ATLAS.md
docs/03_WORLD/NEW_EDEN/BIOMES.md
docs/03_WORLD/NEW_EDEN/BIOME_DISTRIBUTION_PROPOSAL_0_1.md
docs/03_WORLD/NEW_EDEN/CITIES_AND_REGIONAL_NETWORK_0_1.md
docs/03_WORLD/NEW_EDEN/CITY_POPULATION_FRAMEWORK_0_1.md
docs/03_WORLD/NEW_EDEN/CITY_SETTLEMENT_SPATIAL_CONNECTIVITY_0_1.md
docs/03_WORLD/NEW_EDEN/CITY_SITE_SCREENING_AND_REFINEMENT_0_1.md
docs/03_WORLD/NEW_EDEN/COASTAL_BOUNDARY_RECONCILIATION_0_7.md
docs/03_WORLD/NEW_EDEN/COASTAL_TOPOLOGY_AUDIT_0_4.md
docs/03_WORLD/NEW_EDEN/COASTAL_TOPOLOGY_PROPOSAL_0_2.md
docs/03_WORLD/NEW_EDEN/CONTINENTAL_LAYOUT_PROPOSAL_0_1.md
docs/03_WORLD/NEW_EDEN/DRAINAGE_BASINS_AND_FLOODPLAIN_PRIORITIES_0_1.md
docs/03_WORLD/NEW_EDEN/DRAINAGE_BASINS_AND_FLOODPLAIN_PRIORITIES_0_2.md
docs/03_WORLD/NEW_EDEN/EDEN_MAIN_RIVER_VALLEY_PHYSICAL_REFINEMENT_0_1.md
docs/03_WORLD/NEW_EDEN/EDEN_RIVER_LOCAL_TOPOGRAPHY_MAPPING_SPEC_0_1.md
docs/03_WORLD/NEW_EDEN/EDEN_RIVER_REGION_SPATIAL_HYDROLOGY_AUDIT_0_1.md
docs/03_WORLD/NEW_EDEN/ELEVATION_BATHYMETRY_GRID_0_1.md
docs/03_WORLD/NEW_EDEN/GEODESIC_AREA_AND_DEM_RECONCILIATION_AUDIT_0_1.md
docs/03_WORLD/NEW_EDEN/GEOGRAPHY.md
docs/03_WORLD/NEW_EDEN/GEOGRAPHY_CONSISTENCY_REVIEW_0_1.md
docs/03_WORLD/NEW_EDEN/GOVERNMENT_CITIES_HELIOS_LOGISTICS_1_0.md
docs/03_WORLD/NEW_EDEN/HYDROGRAPHY_DESIGN_PROPOSAL_0_1.md
docs/03_WORLD/NEW_EDEN/HYDROGRAPHY_GEOMETRY_AND_RIVER_PROFILES_0_2.md
docs/03_WORLD/NEW_EDEN/HYDROGRAPHY_TOPOLOGY_AND_WATER_MASKS_0_3.md
docs/03_WORLD/NEW_EDEN/ISLAND_DEM_RECONCILIATION_AUDIT_0_5.md
docs/03_WORLD/NEW_EDEN/ISLAND_GROUPS_TOPOLOGY_AND_DEM_RECONCILIATION_0_4.md
docs/03_WORLD/NEW_EDEN/LAND_WATER_PARTITION_CANDIDATE_0_3.md
docs/03_WORLD/NEW_EDEN/LAND_WATER_PARTITION_PREPARATION_0_1.md
docs/03_WORLD/NEW_EDEN/LAN_INTEGRATION_TEST_REPORT.md
docs/03_WORLD/NEW_EDEN/NEW_EDEN_CITIES_AND_SETTLEMENTS_0_1.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_CITY_NETWORK_MASTERPLAN_1_0.md
docs/03_WORLD/NEW_EDEN/NEW_EDEN_COASTAL_TOPOLOGY_PROPOSAL_0_2.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASINS_PROPOSAL_0_1.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASIN_RASTER_1DEG_0_1.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_GIS_HYDROLOGY_VALIDATION_1_0.md
docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_3.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_4.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_5.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_6.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_MAP_COORDINATES_0_3.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_OFFLINE_PLANET_TEST_0_1.md
docs/03_WORLD/NEW_EDEN/NEW_EDEN_PHYSICAL_MAP_0_3.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_RIVER_LONGITUDINAL_PROFILES_0_1.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_SETTLEMENTS_CANDIDATE_0_1.geojson
docs/03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_0_2.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv
docs/03_WORLD/NEW_EDEN/NEW_EDEN_WATER_MASK_0_1.csv
docs/03_WORLD/NEW_EDEN/NPC/CIVILIZATION_ECONOMY.md
docs/03_WORLD/NEW_EDEN/NPC/ECONOMY_SIMULATION.md
docs/03_WORLD/NEW_EDEN/NPC/SOCIAL_LIFE.md
docs/03_WORLD/NEW_EDEN/NPC/STARTING_ROSTER.md
docs/03_WORLD/NEW_EDEN/PHYSICAL_GEOGRAPHY_MAP_BRIEF_0_1.md
docs/03_WORLD/NEW_EDEN/PHYSICAL_LOGISTICS_1_0.md
docs/03_WORLD/NEW_EDEN/PHYSICAL_MAP_0_3_COORDINATE_GEOMETRY.md
docs/03_WORLD/NEW_EDEN/PHYSICAL_MAP_SPATIAL_SKELETON_0_2.md
docs/03_WORLD/NEW_EDEN/PHYSICAL_RELIEF_PROPOSAL_0_1.md
docs/03_WORLD/NEW_EDEN/PLANET_READINESS_AUDIT.md
docs/03_WORLD/NEW_EDEN/RASTER_ALIGNED_ISLANDS_AND_COASTAL_RECONCILIATION_0_6.md
docs/03_WORLD/NEW_EDEN/SETTLEMENTS_INFRASTRUCTURE.md
docs/03_WORLD/NEW_EDEN/SETTLEMENT_REGIONAL_REQUIREMENTS_0_1.md
docs/03_WORLD/NEW_EDEN/SETTLEMENT_SITE_SCREENING_0_1.md
docs/03_WORLD/NEW_EDEN/SPECIES_CATALOG.md
docs/03_WORLD/NEW_EDEN/TARGON_ISLAND_GROUP_5_TOPOLOGY_AUDIT_0_1.md
docs/03_WORLD/NEW_EDEN/TARGON_REGIONAL_DATA_READINESS_1_0.md
docs/03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_GRID_0_2.md
docs/03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_GRID_1DEG_0_1.md
docs/03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_VALIDATION_0_2.md
docs/03_WORLD/NEW_EDEN/VISUAL/VISUAL_BIBLE.md
docs/03_WORLD/NEW_EDEN/VISUAL/VISUAL_DEVELOPMENT.md
docs/03_WORLD/README.md
docs/03_WORLD/SOCIAL/REPUTATION_SYSTEM.md
docs/04_TECHNICAL/AUTHENTICATION_ALPHA_BETA_1_0.md
docs/04_TECHNICAL/CORPORATE_REGISTRY_IMPLEMENTATION_0_1.md
docs/04_TECHNICAL/LEV_UTC_SHIFT_MVP.md
docs/04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md
docs/04_TECHNICAL/UNITY_VISUAL_AUDIT.md
docs/05_TESTING/ALPHA_TEST.md
docs/ACCOUNT_ENTRY.md
docs/ALPHA_TEST.md
docs/ETERNAL_GALAXY_PROJECT_RU.md
docs/INDEX.md
docs/NEW_EDEN.md
docs/NEW_EDEN_UNITY_VISUAL_AUDIT_0.1_RU.md
docs/PLANET_START.md
docs/PROJECT_MANAGEMENT/INTEGRATION_AUDIT_1_0.md
docs/PROJECT_MANAGEMENT/NEW_EDEN_TOPOLOGY_VALIDATION_1_0.md
docs/PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md
docs/PROJECT_MANAGEMENT/REPOSITORY_BRANCH_AUDIT_1_0.md
docs/PROJECT_MANAGEMENT/REPOSITORY_CLEANUP_REPORT_1_0.md
docs/PROJECT_MANAGEMENT/UNITY_COMPILATION_REPORT_1_0.md
docs/PROJECT_MANAGEMENT/UNITY_PROJECT_AUDIT_1_0.md
docs/PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_1_2_REPORT.md
docs/PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_REPORT_1_0.md
docs/PROJECT_MANAGEMENT/UNITY_VALIDATION_FINAL_REPORT_1_0.md
docs/ROADMAP.md
docs/STATUS.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_00_BASELINE_AND_RECONCILIATION.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_01_HELIOS_MERIDIAN_ACCEPTANCE.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_02_ISSUE_62_KERN_PROFILE.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_02_NEW_EDEN_INDUSTRY_AND_FIRST_KERN.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_03_FIRST_KERN_ROUTE_AND_CARGO_ACCEPTANCE.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_03_ISSUE_62_KERN_CARGO.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_03_ISSUE_62_KERN_RETURN.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_04_NEW_EDEN_VISUAL_AND_MAP_ACCEPTANCE.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_05_UNITY_ANDROID_RC_BUILD.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_06_ISSUE_62_WORLD_REPLICATION.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_06_MULTIPLAYER_SECURITY_OPERATIONS.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_07_ALPHA_RC_FINAL_GO_NO_GO.md
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-00/10-docking-action-missing.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-00/24-helios-refocus.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-00/28-freight-receipt-lioren.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-00/29-unity-academy-kern.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-00/git-inventory.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-00/github-open.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/capacity.py
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/capacity.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/helios-snapshot.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/matrix-fixed.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/matrix.py
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/probe-snapshot.py
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc-exact-build.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc-exact-restore.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc-exact-test.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc-exact.trx
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc60-dock-complete.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc60-dock-departing.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc60-dock-released.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc60-dock-request.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/rc60-dock-reserved.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/release-build.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/restore.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/server-stage01.trx
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/server-stage01.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/smoke-final.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/smoke.py
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01/station-after-departure.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-02/industry.log
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-02/issue-62-kern-profile-api.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-02/issue-62-production-ledger.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-02/issue-62-release.log
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-02/production-ledger.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-03/cargo-ledger.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-03/industry.log
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-03/issue-62-kern-cargo-ledger.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-03/issue-62-kern-round-trip.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-03/issue-62-release.log
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-03/issue-62-round-trip-release.log
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/01-arrival.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/01-woodland-overflight.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/02-riverbank.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/03-aerial.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/03-on-foot.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/05-academy-kern.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/06-ridge-low-flight.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/profile-before-issue58.csv
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/profile-high-flight.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/profile-issue58-stage06.csv
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/profile-rc.csv
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/rc60-local-map-zoom.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/rc60-local-map.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/rc60-planet-map.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-04/ridge-before-issue58.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/adb-devices.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/apk-identity.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/meridian-docking-bluestacks.mp4
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/rc60-character.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/rc60-colony.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/rc60-orbital-flight.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/rc60-reconnect-character.jpg
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/starter-kern-trip.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/unity-android-build.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-05/unity-play-mode.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/Issue62LocalAcceptance.cs.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/Issue62LocalBuild.cs.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-a-disconnected.png
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-a-movement.png
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-a-reconnected.png
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-b-dispatch.png
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-b-movement.png
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-b-return-reconnected.png
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-release.log
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-unity-build.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-unity-runtime.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/issue-62-world-replication.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/operations-receipt.json
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/probe-operations.py
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-06/recovery-tests.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-07/https-repeat.txt
docs/reports/ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-07/verification.json
docs/reports/ANDROID_FLIGHT_TEST_APK_0_1_REPORT.md
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16.md
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/00-preexisting-map.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/01-network-apk-title.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/02-character-creation.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/03-online-landing.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/04-map-projection.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/05-ego-online.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/06-cargo-orbital-view.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/07-meridian-inspection.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/08-cargo-delivered.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/09-new-eden-from-orbit.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/10-docking-action-missing.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/11-relogin-saved-character.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/12-cargo-after-client-restart.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/13-navigator-quest-marker.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/14-left-world-and-districts.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/15-navigator-zoom.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/16-quest-journal.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/17-available-contracts.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/18-contract-route.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/19-helios-map.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/20-eskin-navigation.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/21-eskin-small-bodies.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/22-helios-comet-focus.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/23-helios-cargo-focus.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/24-helios-refocus.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/25-helios-return-orbit.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/26-planetary-cargo-focus.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/27-eskin-quests-in-flight.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/28-freight-receipt-lioren.jpg
docs/reports/BLUESTACKS_WORLD_ACCEPTANCE_2026-12-16/29-unity-academy-kern.jpg
docs/reports/CONSUMABLE_SHIP_BLUEPRINTS_0_2_REPORT.md
docs/reports/DAILY_ACCEPTANCE_2026-12-15.md
docs/reports/DAILY_ACCEPTANCE_2026-12-15/00-baseline-0.2.12.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/01-baseline-helios-small-font.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/02-baseline-planet-orbit.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/03-baseline-asterion-street.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/04-baseline-kern-terminal.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/05-baseline-orbital-flight.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/06-baseline-meridian-hangar.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/07-baseline-eskin-mail.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/10-ground-map.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/11-helios.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/12-orbit.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/13-near-orbit-clear.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/14-settlements.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/15-asterion-street.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/16-kern-terminal.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/17-valley.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/18-planet-throttle.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/19-planet-nature.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/20-braking.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/21-landed.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/22-disembarked.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/23-walking.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/24-pace-label-clipping.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/unity-0.2.17-kern-field-contact.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/unity-0.2.17-kern-hull.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/unity-0.2.17-kern-overflight.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/unity-0.2.19-fast-flight.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/unity-0.2.19-ridge.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/unity-woodland-0.2.16.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/user-tree-1.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/user-tree-2.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/windows-04-helios.jpg
docs/reports/DAILY_ACCEPTANCE_2026-12-15/windows-07-longest-region.jpg
docs/reports/ESKIN_HUD_0_2_9.md
docs/reports/ESKIN_HUD_0_2_9/01-compact-eskin.jpg
docs/reports/ESKIN_HUD_0_2_9/02-eskin-overview.jpg
docs/reports/ESKIN_HUD_0_2_9/03-eskin-assets.jpg
docs/reports/ESKIN_HUD_0_2_9/04-eskin-flight.jpg
docs/reports/ESKIN_HUD_0_2_9/06-android-compact.jpg
docs/reports/ESKIN_HUD_0_2_9/07-android-overview.jpg
docs/reports/ESKIN_HUD_0_2_9/08-android-flight.jpg
docs/reports/ESKIN_HUD_0_2_9/09-android-docking-notice.jpg
docs/reports/ESKIN_HUD_0_2_9/10-android-hangar.jpg
docs/reports/ESKIN_MARKET_AUDIT_2026-12-16.md
docs/reports/FLIGHT_MODULE_INTEGRATION_2026-12-15.md
docs/reports/FULL_PROJECT_AUDIT_2026-12-15.md
docs/reports/FULL_PROJECT_AUDIT_2026-12-15/01-bluestacks-0.2.19-helios.jpg
docs/reports/FULL_PROJECT_AUDIT_AND_RECONCILIATION_2026-12-14.md
docs/reports/HELIOS_MERIDIAN_COMPLETION_0_1_REPORT.md
docs/reports/HELIOS_MERIDIAN_WORKING_SYSTEM_0_1_REPORT.md
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2.md
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/01-helios-map.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/02-alpha-triadis-a.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/03-aegis.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/04-selena-ii.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/05-meridian.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/06-ceres-ii.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/07-new-eden.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/08-targon.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/09-veres.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/10-auris.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/11-eden.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/12-helios-ab.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/13-patroclus-iii.png
docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2/14-aegis-trojan-clouds.png
docs/reports/HELIOS_OFFLINE_SCALE_0_2_10.md
docs/reports/HELIOS_OFFLINE_SCALE_0_2_10/01-offline-meridian.jpg
docs/reports/HELIOS_OFFLINE_SCALE_0_2_10/02-inner-ab.jpg
docs/reports/HELIOS_OFFLINE_SCALE_0_2_10/03-new-eden-neighborhood.jpg
docs/reports/HELIOS_OFFLINE_SCALE_0_2_10/04-full-system.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6.md
docs/reports/HELIOS_STARLIGHT_0_2_6/00-helios-map.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/01-helios-a.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/02-aegis.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/03-selena.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/04-new-eden.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/05-aegis-and-star.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/android-aegis-phase.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/android-aegis.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/android-helios-a.jpg
docs/reports/HELIOS_STARLIGHT_0_2_6/android-new-eden.jpg
docs/reports/HELIOS_TRIAD_STELLAR_SYSTEM_1_0_REPORT.md
docs/reports/INDUSTRIAL_KERN_1_0_REPORT.md
docs/reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md
docs/reports/ISSUE_51_KERN_PLANETARY_BOOTSTRAP_AUDIT_REPORT.md
docs/reports/KERN_FOLLOWUP_0_1_REPORT.md
docs/reports/MERIDIAN_DOCUMENTATION_RECONCILIATION_0_1.md
docs/reports/MERIDIAN_EGO_STATION_OVERVIEW_API_0_1.md
docs/reports/MERIDIAN_HANGAR_0_2_5.md
docs/reports/MERIDIAN_HANGAR_0_2_5/01-ship-in-hangar.jpg
docs/reports/MERIDIAN_HANGAR_0_2_5/02-hangar-alternate-view.jpg
docs/reports/MERIDIAN_HANGAR_0_2_5/03-bluestacks-hangar.png
docs/reports/MERIDIAN_HANGAR_0_2_5/04-bluestacks-ego.png
docs/reports/MERIDIAN_HANGAR_0_2_5/05-bluestacks-mail.png
docs/reports/MERIDIAN_HANGAR_0_2_5/06-bluestacks-rotated.png
docs/reports/MERIDIAN_NPC_FLEET_BOOTSTRAP_IMPLEMENTATION_0_1.md
docs/reports/MERIDIAN_ROADMAP_STATUS_RECONCILIATION_0_1.md
docs/reports/MERIDIAN_SERVER_BOOTSTRAP_IMPLEMENTATION_0_1.md
docs/reports/MERIDIAN_SERVER_READINESS_AUDIT_0_1.md
docs/reports/MERIDIAN_SHIPYARD_NAVIGATION_IMPLEMENTATION_0_1.md
docs/reports/MERIDIAN_STATION_FOUNDATION_1_0.md
docs/reports/MERIDIAN_VISUAL_0_2_4.md
docs/reports/MERIDIAN_VISUAL_0_2_4/01-meridian-overview.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/02-command-core.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/03-hangar.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/04-hangar.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/05-hangar.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/06-hangar.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/07-training-flight.jpg
docs/reports/MERIDIAN_VISUAL_0_2_4/08-bluestacks-overview.png
docs/reports/MERIDIAN_VISUAL_0_2_4/09-bluestacks-command.png
docs/reports/MERIDIAN_VISUAL_0_2_4/10-bluestacks-hangar01.png
docs/reports/MERIDIAN_VISUAL_0_2_4/11-bluestacks-hangar02.png
docs/reports/MERIDIAN_VISUAL_0_2_4/12-bluestacks-hangar03.png
docs/reports/MERIDIAN_VISUAL_0_2_4/13-bluestacks-hangar04.png
docs/reports/MINING_AND_INDUSTRY_RESOURCE_CATALOG_1_0_REPORT.md
docs/reports/MINING_INDUSTRY_PROCESSING_MIGRATION_1_0_REPORT.md
docs/reports/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2_REPORT.md
docs/reports/MODULE_PRODUCTION_FIXES_0_2_REPORT.md
docs/reports/MODULE_PRODUCTION_FULL_AUDIT_0_2_REPORT.md
docs/reports/MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md
docs/reports/MODULE_PRODUCTION_RELEASE_VALIDATION_0_2_REPORT.md
docs/reports/MODULE_PRODUCTION_TESTS_0_2_REPORT.md
docs/reports/NEW_EDEN_CITY_NETWORK_MASTERPLAN_1_0_REPORT.md
docs/reports/NEW_EDEN_ECONOMY_LOGISTICS_COMPLETION_0_1_REPORT.md
docs/reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2.md
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/02-new-eden-arrival.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/03-new-eden-orbital.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/04-new-eden-near-orbit.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/05-helios-live.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/06-meridian-view.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/07-helios-star-a.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/08-ego-live-registry.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/09-world-map-final.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/10-meridian-second-view.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/11-rubin-and-orbits.png
docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2/12-hephaestus-belt.png
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8.md
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/01-planetary-courier.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/02-asterion.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/03-asterion-street.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/04-system-courier.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/05-offline-free-flight.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-helios.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-manual.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-meridian.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-replacement.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-route.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-selena.jpg
docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8/android-street.jpg
docs/reports/NEW_EDEN_MERIDIAN_PROJECT_AUDIT_0_1.md
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3.md
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/02-catalogue.png
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/03-new-eden-city.png
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/06-river.png
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/NE-CITY-001.jpg
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/NE-CITY-005-wide.jpg
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/NE-CITY-007-wide.jpg
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/NE-SET-001-wide.jpg
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/NE-SET-003.jpg
docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3/NE-SET-005.jpg
docs/reports/NEW_EDEN_VALLEY_NATURE_0_2_7.md
docs/reports/NEW_EDEN_VALLEY_NATURE_0_2_7/01-arrival.jpg
docs/reports/NEW_EDEN_VALLEY_NATURE_0_2_7/02-riverbank.jpg
docs/reports/NEW_EDEN_VALLEY_NATURE_0_2_7/03-aerial.jpg
docs/reports/NEW_EDEN_VALLEY_NATURE_0_2_7/04-rain.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12.md
docs/reports/PLANETARY_FLIGHT_0_2_12/01-past-valley.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12/02-interregional.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12/03-asterion.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12/04-bluestacks-launch.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12/05-bluestacks-manual.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12/06-bluestacks-en-route.jpg
docs/reports/PLANETARY_FLIGHT_0_2_12/07-bluestacks-asterion.jpg
docs/reports/PLANET_SURFACE_0_2_14.md
docs/reports/PLANET_SURFACE_0_2_14/01-woodland-overflight.jpg
docs/reports/PLANET_SURFACE_0_2_14/02-landed-kern.jpg
docs/reports/PLANET_SURFACE_0_2_14/03-on-foot.jpg
docs/reports/PROJECT_COMPLETION_AND_NEXT_STEPS_0_1.md
docs/reports/RESOURCE_LEDGER_BACKUP_RESTORE_MIGRATION_GATE_0_1_REPORT.md
docs/reports/RESOURCE_LEDGER_COMPAT_ADAPTER_0_1_REPORT.md
docs/reports/RESOURCE_LEDGER_CORE_0_1_REPORT.md
docs/reports/RESOURCE_LEDGER_LOGISTICS_WRITE_PATH_0_1_TASK.md
docs/reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md
docs/reports/SHIP_BLUEPRINT_RESOURCE_AUDIT_0_1.md
docs/reports/SHIP_MODEL_BLUEPRINT_REGISTRATION_2026-12-16.md
docs/reports/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1_REPORT.md
docs/reports/TARGON_DOCUMENTATION_CORRECTION_1_0_REPORT.md
docs/reports/TARGON_REGIONAL_DATA_READINESS_1_0_REPORT.md
docs/reports/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md
docs/reports/UNITY_SCENES_FLIGHT_INTEGRATION_0_1_REPORT.md
docs/reports/VALLEY_FLIGHT_0_2_11.md
docs/reports/VALLEY_FLIGHT_0_2_11/01-houses.jpg
docs/reports/VALLEY_FLIGHT_0_2_11/02-woodland.jpg
docs/reports/VALLEY_FLIGHT_0_2_11/03-ascent.jpg
docs/reports/VALLEY_FLIGHT_0_2_11/04-orbital-approach.jpg
docs/reports/VALLEY_FLIGHT_0_2_11/05-meridian.jpg
docs/reports/evidence/eskin-market/02-restored.png
docs/reports/evidence/eskin-market/03-confirmed.png
docs/reports/evidence/eskin-market/05-orders.png
docs/tasks/ALPHA_LAUNCH_READINESS_MASTER_TASKMAP_0_1.md
scripts/Publish-AndroidUpdate.ps1
scripts/Start-EternalGalaxy-Server.cmd
scripts/world/audit_new_eden_topology_connectivity.py
scripts/world/audit_targon_island_group_5.py
scripts/world/build_new_eden_group5_relocation_candidate.py
scripts/world/build_new_eden_navigation_map.py
scripts/world/build_new_eden_topology_mask.py
scripts/world/test_audit_new_eden_topology_connectivity.py
scripts/world/test_audit_targon_island_group_5.py
scripts/world/test_build_new_eden_group5_relocation_candidate.py
scripts/world/test_build_new_eden_topology_mask.py
scripts/world/test_validate_new_eden_topology.py
scripts/world/validate_new_eden_topology.py
```
