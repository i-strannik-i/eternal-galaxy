using System.Collections.Generic;
using UnityEngine;
using Place = EternalGalaxy.SettlementQuests.Place;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float InteractionRange = 2.8f;
        private static readonly Color Ink = new Color32(16, 29, 42, 244);
        private static readonly Color Aqua = new Color32(117, 230, 209, 255);
        private static readonly Color PlantBlue = new Color32(54, 185, 225, 255);
        private static readonly Color Trunk = new Color32(108, 78, 70, 255);
        private static readonly Color Leaf = new Color32(67, 117, 88, 255);
        private string deviceClock;
        private float nextDeviceClockRefresh;
        private static readonly Rect InteractionButton = new Rect(578, 415, 224, 41);
        private static readonly Color HudSurface = new Color32(16, 29, 42, 235);
        private static readonly Color HudRule = new Color32(59, 87, 100, 255);
        private static readonly Color HudMuted = new Color32(181, 200, 206, 255);
        private static readonly string[] CompassDirections = { "С", "В", "Ю", "З" };

        private readonly SettlementQuests quests = new SettlementQuests();
        private readonly List<Site> sites = new List<Site>();
        private readonly List<MeshRenderer> facilityLabels = new List<MeshRenderer>();
        private readonly Dictionary<Transform, ResidentMotion> residents = new Dictionary<Transform, ResidentMotion>();
        private SettlementQuests.Dialogue activeDialogue;
        private GUIStyle dialogueText;
        private GUIStyle dialogueTitle;
        private GUIStyle hudCaption;
        private GUIStyle compassCardinal;
        private GUIStyle compassTitle;
        private GUIStyle hudButtonText;
        private GUIStyle hudPrimaryText;
        private GUIStyle hudSmall;
        private GUIStyle hudSiteName;
        private Texture2D joystickDisc;
        private bool questProgressSyncPending;
        private bool questProgressSyncFailed;
        private bool questProgressWriteRunning;
        private bool firstContractBusy;
        private int firstContractReward;
        private ArrivalServer.NewEdenFirstContract firstContract;
        private bool FirstContractInProgress => firstContract != null && string.IsNullOrEmpty(firstContract.receiptId);
        private readonly Queue<int> queuedQuestProgress = new();

        private sealed class Site
        {
            public readonly Place Place;
            public readonly string Name;
            public readonly string Verb;
            public readonly Transform Anchor;
            public readonly float LabelHeight;

            public Site(Place place, string name, string verb, Transform anchor, float labelHeight)
            {
                Place = place;
                Name = name;
                Verb = verb;
                Anchor = anchor;
                LabelHeight = labelHeight;
            }
        }

        private void BuildSettlement(Transform outpost)
        {
            var plaza = new Color32(131, 146, 151, 255);
            Part(outpost, PrimitiveType.Cube, new Vector3(0, 0.065f, 14), new Vector3(10, 0.06f, 9.5f),
                plaza, false, concreteTexture, 0.43f);
            Part(outpost, PrimitiveType.Cube, new Vector3(-9.5f, 0.04f, 14.2f),
                new Vector3(16, 0.05f, 2.6f), plaza, false, concreteTexture, 0.8f);
            Part(outpost, PrimitiveType.Cube, new Vector3(4.6f, 0.04f, 3.4f),
                new Vector3(8.7f, 0.05f, 2.2f), plaza, false, concreteTexture, 0.8f);

            BuildClinic(outpost);

            // Duty loops stay local to the arrival lane and avoid the clinic / workshop footprints.
            AddResident(outpost, Place.Mira, "Мира", new Vector3(1.05f, 0, -7.5f), true,
                new Color32(39, 130, 126, 255), new Vector3(0.0f, 0, 3.0f));
            AddResident(outpost, Place.Lev, "Лев", new Vector3(7.7f, 0, 2.4f), false,
                new Color32(176, 97, 52, 255), new Vector3(-2.0f, 0, 0.6f));
            AddResident(outpost, Place.Medic, "Ада", new Vector3(-7.3f, 0, 19.7f), true,
                new Color32(156, 179, 183, 255), new Vector3(-0.8f, 0, 2.0f));

            var relayAnchor = new GameObject("Relay interaction").transform;
            relayAnchor.SetParent(outpost, false);
            relayAnchor.localPosition = Relay;
            sites.Add(new Site(Place.Relay, "Ретранслятор", "Осмотреть", relayAnchor, 5.85f));

            BuildWetland(outpost);
            AddSample(outpost, Place.SampleOne, new Vector3(-16.4f, 0, 14.1f));
            AddSample(outpost, Place.SampleTwo, new Vector3(-20.3f, 0, 13.2f));
            AddSample(outpost, Place.SampleThree, new Vector3(-23.3f, 0, 17.4f));
        }

        private void BuildClinic(Transform outpost)
        {
            Transform root = Building(outpost, "Clinic · arrivals medical", new Vector3(-8.8f, 0, 24.9f));
            var stripe = new Color32(181, 84, 78, 255);
            Part(root, PrimitiveType.Cube, Vector3.up * 1.41f, new Vector3(6.8f, 2.82f, 4.75f),
                Ceramic, true, concreteTexture, 0.47f);
            Panel(root, new Vector3(0, 2.88f, 0), new Vector3(7.21f, 0.24f, 5.05f), Alloy);
            Panel(root, new Vector3(0, 1.25f, -2.44f), new Vector3(1.59f, 2.48f, 0.20f), Frame);
            Panel(root, new Vector3(0, 1.13f, -2.56f), new Vector3(1.30f, 2.16f, 0.06f), Glass, gloss: 0.4f);
            Panel(root, new Vector3(0, 2.47f, -3.2f), new Vector3(3.6f, 0.20f, 1.76f), Ceramic);
            Panel(root, new Vector3(0, 2.34f, -3.77f), new Vector3(2.78f, 0.065f, 0.08f), Safety, glow: 0.44f);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(root, new Vector3(side * 2.04f, 1.54f, -2.46f), new Vector3(1.78f, 0.88f, 0.17f), Frame);
                Panel(root, new Vector3(side * 2.04f, 1.54f, -2.56f), new Vector3(1.58f, 0.69f, 0.06f),
                    Glass, gloss: 0.5f);
                Panel(root, new Vector3(side * 1.58f, 1.18f, -3.96f), new Vector3(0.13f, 2.34f, 0.22f), Alloy);
                Panel(root, new Vector3(side * 2.28f, 0.71f, -2.44f), new Vector3(1.94f, 0.17f, 0.13f), stripe);
            }
            Panel(root, new Vector3(-2.61f, 2.73f, -2.6f), new Vector3(0.20f, 0.61f, 0.11f), stripe);
            Panel(root, new Vector3(-2.61f, 2.73f, -2.61f), new Vector3(0.61f, 0.20f, 0.11f), stripe);
            // Ceramic entrance fins and inset medical-red light strips establish a consistent facility facade language.
            for (int fin = -1; fin <= 1; fin += 2)
            {
                Panel(root, new Vector3(fin * 1.03f, 1.56f, -2.72f), new Vector3(0.16f, 2.26f, 0.31f), Ceramic);
                Panel(root, new Vector3(fin * 1.03f, 1.56f, -2.90f), new Vector3(0.045f, 1.72f, 0.045f), stripe, glow: 0.10f);
            }
            // Low-profile rooftop filtration units read as medical infrastructure without changing the building silhouette substantially.
            for (int unit = -1; unit <= 1; unit += 2)
            {
                float x = unit * 1.82f;
                Panel(root, new Vector3(x, 3.10f, 0.52f), new Vector3(1.02f, 0.18f, 1.22f), Frame);
                Panel(root, new Vector3(x, 3.22f, 0.52f), new Vector3(0.83f, 0.08f, 1.02f), Alloy);
                for (int grille = 0; grille < 3; grille++)
                    Panel(root, new Vector3(x, 3.27f, 0.22f + grille * 0.28f), new Vector3(0.67f, 0.025f, 0.035f), Safety);
            }
            Panel(root, new Vector3(3.47f, 1.55f, 0.34f), new Vector3(0.12f, 0.62f, 1.18f), Frame);
            Panel(root, new Vector3(3.55f, 1.57f, 0.34f), new Vector3(0.035f, 0.38f, 0.82f), Glass, gloss: 0.42f);
            AddFacilitySign(root, new Vector3(0, 2.86f, -2.65f), "МЕДПУНКТ", stripe);
        }

        private void AddFacilitySign(Transform outpost, Vector3 position, string text, Color accent)
        {
            Part(outpost, PrimitiveType.Cube, position, new Vector3(3.1f, 0.49f, 0.15f), Ink, false);
            Part(outpost, PrimitiveType.Cube, position + new Vector3(0, -0.21f, -0.083f),
                new Vector3(3.02f, 0.035f, 0.012f), accent, false);
            var labelObject = new GameObject(text);
            labelObject.transform.SetParent(outpost, false);
            labelObject.transform.localPosition = position + new Vector3(0, 0.025f, -0.09f);
            var buildingLabel = labelObject.AddComponent<TextMesh>();
            buildingLabel.text = text;
            buildingLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MeshRenderer labelRenderer = labelObject.GetComponent<MeshRenderer>();
            labelRenderer.sharedMaterial = buildingLabel.font.material;
            facilityLabels.Add(labelRenderer);
            buildingLabel.fontSize = 56;
            buildingLabel.characterSize = 0.034f;
            buildingLabel.anchor = TextAnchor.MiddleCenter;
            buildingLabel.color = new Color32(228, 242, 243, 255);
        }

        private void UpdateFacilitySigns()
        {
            Vector3 eye = view.transform.position;
            foreach (MeshRenderer sign in facilityLabels)
            {
                Transform face = sign.transform;
                // TextMesh uses the face pointing along the object's local negative Z axis.
                sign.enabled = Vector3.Dot(-face.forward, eye - face.position) > 0f;
            }
        }

        private void AddResident(Transform outpost, Place place, string name, Vector3 position, bool female, Color outfit, Vector3 dutyOffset)
        {
            var resident = new GameObject(name).transform;
            resident.SetParent(outpost, false);
            resident.localPosition = position;
            AddSettlementResident(resident, female, outfit, place == Place.Mira ? 14 : -18, dutyOffset);
            if (place == Place.Lev)
                residents[resident].SetWorkshopStations(
                    outpost.TransformPoint(new Vector3(8.0f, 0, 3.35f)),
                    outpost.TransformPoint(new Vector3(4.0f, 0, 1.8f)));
            sites.Add(new Site(place, name, "Поговорить", resident, 2.05f));
        }

        private void AddSettlementResident(Transform resident, bool female, Color outfit, float heading = 0,
            Vector3 patrolOffset = default)
        {
            var model = new ColonistAppearance(resident, female, outfit, Color.white, colonyShader);
            residents.Add(resident, new ResidentMotion(resident, model, heading, patrolOffset));
        }

        private void BuildWetland(Transform outpost)
        {
            Vector3 pool = new Vector3(-21.8f, 0, 21.3f);
            var bank = new Color32(95, 116, 95, 255);
            BuildPool(outpost, pool);
            // A shallow shore remains walkable. The deep channel has a physical boundary.
            var deepChannel = new GameObject("Deep water boundary").transform;
            deepChannel.SetParent(outpost, false);
            deepChannel.localPosition = pool + new Vector3(0, 0.6f, 0.65f);
            deepChannel.gameObject.AddComponent<BoxCollider>().size = new Vector3(9.7f, 1.2f, 5.2f);

            var random = new System.Random(462);
            for (int i = 0; i < 38; i++)
            {
                float angle = i * (Mathf.PI * 2f / 38f);
                var edge = pool + new Vector3(Mathf.Cos(angle) * 7.0f, 0, Mathf.Sin(angle) * 4.95f);
                for (int blade = 0; blade < 3; blade++)
                {
                    float height = random.Next(4, 12) * 0.1f;
                    Vector3 offset = new Vector3((blade - 1) * 0.09f, height * 0.5f, blade * 0.06f);
                    var stalk = Part(outpost, PrimitiveType.Cube, edge + offset,
                        new Vector3(0.023f, height, 0.026f), Color.Lerp(Leaf, bank, blade * 0.21f), false);
                    stalk.transform.localRotation = Quaternion.Euler(blade * 7 - 5, i * 13, blade * 9 - 8);
                }
            }

            for (int i = 0; i < 19; i++)
            {
                bool west = i < 11;
                float x = west ? -random.Next(16, 31) : random.Next(13, 30);
                float z = west && i < 5 ? random.Next(-23, 8) : random.Next(27, 38);
                BuildTree(outpost, new Vector3(x, GroundHeight(x, z), z), random.Next(22, 43) * 0.1f, random.Next(360));
            }
        }

        private void AddSample(Transform outpost, Place place, Vector3 position)
        {
            var plant = new GameObject("Blue marsh plant").transform;
            plant.SetParent(outpost, false);
            plant.localPosition = position;
            Part(plant, PrimitiveType.Cylinder, Vector3.up * 0.48f,
                new Vector3(0.08f, 0.48f, 0.08f), Leaf, false);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * (Mathf.PI * 0.5f);
                var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var petal = Part(plant, PrimitiveType.Sphere, side * 0.21f + Vector3.up * 0.84f,
                    new Vector3(0.43f, 0.13f, 0.16f), PlantBlue, false);
                petal.transform.localRotation = Quaternion.FromToRotation(Vector3.right, side);
            }
            Part(plant, PrimitiveType.Sphere, Vector3.up * 0.87f,
                new Vector3(0.24f, 0.20f, 0.24f), Signal, false);
            sites.Add(new Site(place, "Синий образец", "Собрать", plant, 1.34f));
        }

        private void Interact()
        {
            if (questProgressSyncPending || questProgressSyncFailed)
                return;
            if (edenMapOpen)
            {
                edenMapOpen = false;
                return;
            }
            if (edenOpen != null || activeDialogue != null)
            {
                if (!ShowingConversation)
                    SelectChatChannel(0);
                else if (activeDialogue != null)
                    ConfirmNpcDialogue();
                else
                    CloseActiveConversation();
                return;
            }

            Site site = NearestSite(false, InteractionRange);
            if (UseEdenService(site, true, out _) || site == null)
                return;

            int previousProgress = quests.Progress;
            activeDialogue = quests.Open(site.Place);
            SaveQuestProgress(previousProgress);
            dialogueSpeaker = activeDialogue != null ? site.Anchor : null;
            if (activeDialogue != null)
                AddDialogueLine(activeDialogue.Name, activeDialogue.Text, openConversation: true);
            if (quests.HasSample(site.Place))
                site.Anchor.gameObject.SetActive(false);
        }

        private string QuestProgressKey => ArrivalServer.OfflineMode ? "new-eden.quest-progress.offline"
            : "new-eden.quest-progress." + worldCharacterId;

        private void LoadQuestProgress()
        {
            quests.Restore(PlayerPrefs.GetInt(QuestProgressKey));
            RefreshQuestWorldState();
            if (!ArrivalServer.SignedIn || string.IsNullOrEmpty(worldCharacterId))
                return;

            questProgressSyncPending = true;
            questProgressSyncFailed = false;
            StartCoroutine(ArrivalServer.ReadNewEdenQuestProgress(worldCharacterId, state =>
            {
                quests.Restore(state.progress);
                firstContractReward = state.firstContractReward;
                firstContract = state.contract;
                firstVoyageReturned = state.firstVoyageReturned;
                campaignKernProduced = !string.IsNullOrEmpty(state.producedKernId);
                PlayerPrefs.SetInt(QuestProgressKey, state.progress);
                PlayerPrefs.Save();
                RefreshQuestWorldState();
                questProgressSyncPending = false;
            }, error =>
            {
                questProgressSyncPending = false;
                questProgressSyncFailed = true;
                AddSystemLine("Не удалось загрузить задания с сервера. Проверьте соединение и перезайдите в локацию.");
                Debug.LogWarning("New Eden campaign progress load failed: " + error);
            }));
        }

        private void RefreshQuestWorldState()
        {
            foreach (Site site in sites)
                if (site.Place is >= Place.SampleOne and <= Place.SampleThree)
                    site.Anchor.gameObject.SetActive(!quests.HasSample(site.Place));

            string destination = quests.CadetReturnDue || quests.CadetReturned && firstContractReward > 0 && firstContract == null
                ? SpaceportId : FirstContractInProgress ? "refinery"
                : quests.VisitAcademy || quests.AcademyEnrolled && !quests.CadetReturned ? AcademyId : null;
            if (destination != null)
            {
                foreach (EdenSite site in edenSites)
                    if (site.Id == destination)
                    {
                        edenDestination = site;
                        break;
                    }
            }
            else if (edenDestination?.Id == AcademyId || quests.CadetReturned && edenDestination?.Id is SpaceportId or "refinery")
                edenDestination = null;
        }

        private string CampaignInstruction => firstVoyageReturned ? "Стартовая кампания завершена"
            : FirstContractInProgress ? "Доставьте служебный пакет к терминалу Льва"
            : firstContract != null && campaignKernProduced ? "Откройте терминал грузов своего «Керна» и выберите рейс к «Меридиану»"
            : firstContract != null ? "Откройте рынок и верфь в Эскине, чтобы подготовить «Керн»"
            : quests.CadetReturned && firstContractReward > 0 ? "Возьмите у Рэя первый оплачиваемый заказ"
            : AcademyCourseInstruction;

        private void ActOnFirstContract(bool deliver)
        {
            if (firstContractBusy || AcademyProgressBusy || !ArrivalServer.SignedIn)
                return;
            firstContractBusy = true;
            StartCoroutine(ArrivalServer.ActOnFirstContract(worldCharacterId, deliver, state =>
            {
                firstContract = state.contract;
                firstContractReward = state.firstContractReward;
                firstContractBusy = false;
                RefreshQuestWorldState();
                if (deliver)
                {
                    if (edenOpen?.Id == "refinery")
                        SendEdenOrder();
                    AddSystemLine($"Эскин: Доставка принята. Фонд колонии перевёл {firstContract.rewardCredits} кр. Квитанция {firstContract.receiptId}.");
                    AddSystemLine("Эскин: На рынке найдите чертежи и материалы для «Керна». Изготовьте комплектующие в мастерской или купите готовые. Затем оформите заказ на верфи.");
                }
                else
                    AddSystemLine("Рэй · диспетчер: Передайте служебный пакет терминалу Льва. Маршрут отмечен на компасе.");
            }, error =>
            {
                firstContractBusy = false;
                AddSystemLine(error switch
                {
                    "contract-terminal-out-of-range" => "Сервер ещё не подтвердил ваше положение у терминала. Попробуйте снова.",
                    "contract-payment-unavailable" => "Фонд колонии пока не может оплатить доставку. Пакет остаётся у вас.",
                    _ => "Не удалось обновить контракт. Повторите запрос."
                });
            }));
        }

        private void SaveQuestProgress(int previous)
        {
            if (quests.Progress == previous || (!ArrivalServer.OfflineMode && string.IsNullOrEmpty(worldCharacterId)))
                return;

            RefreshQuestWorldState();
            if (ArrivalServer.OfflineMode)
            {
                PlayerPrefs.SetInt(QuestProgressKey, quests.Progress);
                PlayerPrefs.Save();
                return;
            }
            if (!ArrivalServer.SignedIn || questProgressSyncFailed)
                return;

            queuedQuestProgress.Enqueue(quests.Progress);
            if (!questProgressWriteRunning)
                StartCoroutine(FlushQuestProgress());
        }

        private System.Collections.IEnumerator FlushQuestProgress()
        {
            questProgressWriteRunning = true;
            while (queuedQuestProgress.Count > 0)
            {
                int target = queuedQuestProgress.Dequeue();
                bool finished = false;
                string error = null;
                int saved = target;
                yield return ArrivalServer.SaveNewEdenQuestProgress(worldCharacterId, target,
                    value => { saved = value; finished = true; },
                    message => { error = message; finished = true; });
                if (!finished || error != null)
                {
                    questProgressSyncFailed = true;
                    queuedQuestProgress.Clear();
                    Debug.LogWarning("New Eden campaign progress save failed: " + (error ?? "request interrupted"));
                    AddSystemLine("Не удалось сохранить задание на сервере. Прогресс не подтверждён.");
                    break;
                }

                PlayerPrefs.SetInt(QuestProgressKey, saved);
                PlayerPrefs.Save();
            }
            questProgressWriteRunning = false;
        }

        private Site NearestSite(bool objective, float maximumDistance)
        {
            Site result = null;
            float bestDistance = maximumDistance * maximumDistance;
            Vector3 position = walker.transform.position;
            foreach (Site site in sites)
            {
                if (objective ? !quests.IsObjective(site.Place) : !quests.Available(site.Place))
                    continue;

                float distance = (site.Anchor.position - position).sqrMagnitude;
                if (distance > bestDistance)
                    continue;
                result = site;
                bestDistance = distance;
            }
            return result;
        }

        private void EnsureSettlementHudStyles()
        {
            dialogueTitle ??= HudStyle(20, FontStyle.Bold, Color.white);
            dialogueText ??= HudStyle(17, FontStyle.Normal, new Color32(222, 234, 237, 255));
            hudCaption ??= HudStyle(15, FontStyle.Normal, Aqua);
            hudSmall ??= HudStyle(15, FontStyle.Normal, HudMuted);
            hudSiteName ??= new GUIStyle(hudCaption) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            hudButtonText ??= MakeHudButtonText(Color.white);
            hudPrimaryText ??= MakeHudButtonText(new Color32(12, 31, 36, 255));
        }

        private void DrawSettlementHud(Rect area, float scale)
        {
            EnsureSettlementHudStyles();
            if (eskinOpen)
            {
                DrawEskinDashboard();
                return;
            }

            if (meridianEgoOpen)
            {
                DrawMeridianEgo();
                return;
            }

            if (hangarPreview)
            {
                DrawMeridian();
                return;
            }
            if (inAcademyFlight)
            {
                if (CanOpenNewEdenMap && !flightHudHidden && DrawHudButton(PlanetFlightMapButton, "Карта"))
                {
                    TogglePlanetMap();
                }
                DrawFlightHud();
                return;
            }
            if (edenOpen != null || activeDialogue != null)
            {
                DrawWorldChat();
                return;
            }
            if (edenMapOpen)
            {
                DrawEdenMap();
                return;
            }


            HandleEskin();
            Rect safe = HudDragBounds(Screen.safeArea, Screen.height, area, scale);
            if (CanOpenNewEdenMap && DrawHudButton(new Rect(safe.xMin + 67, safe.yMin + 87, 97, 35), "Карта"))
            {
                TogglePlanetMap();
            }
            Rect questPanel = new Rect(safe.xMin + 12, safe.yMax - 94, 278, 82);
            if (!chatOpen || !ChatHitArea.Overlaps(questPanel))
            {
                DrawHudCard(questPanel);
                GUI.Label(new Rect(questPanel.x + 12, questPanel.y + 9, 254, 24),
                    questProgressSyncPending || questProgressWriteRunning ? "Синхронизация заданий…" : questProgressSyncFailed ? "Нет связи с журналом заданий" : quests.Title, dialogueTitle);
                GUI.Label(new Rect(questPanel.x + 12, questPanel.y + 35, 254, 39), questProgressSyncFailed ? "Перезайдите в локацию после восстановления соединения." : CampaignInstruction, dialogueText);
            }
            DrawSettlementClock(safe);

            bool hasGoal = TryNavigationGoal(out Transform goal, out string goalName, out float labelHeight);
            DrawObjectiveCompass(goalName, hasGoal ? goal.position : walker.transform.position);
            if (hasGoal)
                DrawSiteLabel(goalName, goal.position + Vector3.up * labelHeight, area, scale, questPanel);

            DrawJoystick();

            DrawChatAndEskin();
            Site nearby = NearestSite(false, InteractionRange);
            bool service = UseEdenService(nearby, false, out string serviceName);
            string action = service ? $"Открыть · {serviceName}" : nearby != null ? $"{nearby.Verb} · {nearby.Name}" : null;
            if (action != null && (!chatOpen || !ChatHitArea.Overlaps(InteractionButton)) && DrawHudButton(InteractionButton, action, primary: true))
                Interact();
        }

        private void DrawSettlementClock(Rect safe)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            if (deviceClock == null || Time.unscaledTime >= nextDeviceClockRefresh)
            {
                deviceClock = "Время устройства · " + System.DateTime.Now.ToString("HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture);
                nextDeviceClockRefresh = Time.unscaledTime + 1f;
            }
            Rect card = SettlementClockArea(safe, eskinPlacement.Area, compassPlacement.Area);
            DrawHudCard(card);
            GUI.Label(new Rect(card.x + 10, card.y + 5, card.width - 20, 20), deviceClock, hudSmall);
            GUI.Label(new Rect(card.x + 10, card.y + 25, card.width - 20, 20),
                $"Новая Эдем · {colonyMinutes / 60:00}:{colonyMinutes % 60:00} · {colonyDayPhase}", hudCaption);
            GUI.Label(new Rect(card.x + 10, card.y + 45, card.width - 20, 20), $"Погода · {WeatherCaption()}", hudSmall);
        }

        private static Rect SettlementClockArea(Rect safe, Rect eskin, Rect compass)
        {
            var card = new Rect(safe.xMin + 12, safe.yMin + 12, 240, 70);
            Rect first = eskin.xMin <= compass.xMin ? eskin : compass;
            Rect second = eskin.xMin <= compass.xMin ? compass : eskin;
            if (card.Overlaps(first))
                card.x = first.xMax + 8;
            if (card.Overlaps(second))
                card.x = second.xMax + 8;
            return card;
        }

        private void DrawChatAndEskin()
        {
            DrawWorldChat();
            DrawEskin();
        }

        private void DrawJoystick()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            if (joystickDisc == null)
                joystickDisc = MakeControlDisc(false);
            if (serverRing == null)
                serverRing = MakeControlDisc(true);

            Vector2 centre = JoystickCenter;
            DrawStickTexture(joystickDisc, centre, JoystickRadius, new Color32(9, 24, 35, 198));
            DrawStickTexture(serverRing, centre, JoystickRadius, new Color32(118, 178, 191, 170));
            DrawStickTexture(serverRing, centre, 45, new Color32(118, 178, 191, 80));
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                var axis = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                var across = new Vector2(-axis.y, axis.x);
                Vector2 tip = centre + axis * 63;
                Vector2 wings = tip - axis * 8;
                Color arrow = Vector2.Dot(joystickPosition, axis) > 10f ? Aqua : new Color32(225, 233, 239, 230);
                DrawCompassLine(wings + across * 7, tip, 2.4f, arrow);
                DrawCompassLine(tip, wings - across * 7, 2.4f, arrow);
            }
            Vector2 thumb = centre + joystickPosition;
            DrawStickTexture(joystickDisc, thumb, 20, new Color32(42, 84, 99, 245));
            DrawStickTexture(serverRing, thumb, 20, Aqua);
            DrawStickTexture(joystickDisc, thumb, 4, Aqua);
        }

        private static void DrawStickTexture(Texture2D texture, Vector2 center, float radius, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), texture);
            GUI.color = previous;
        }

        private void ConfirmNpcDialogue()
        {
            SettlementQuests.Dialogue finished = activeDialogue;
            CloseActiveConversation();
            int progress = quests.Progress;
            finished.Confirm();
            SaveQuestProgress(progress);
            if (quests.Progress != progress && quests.VisitAcademy)
                AddSystemLine("EGO: Вводные поручения завершены. Следующая цель — Академия ВКС. Найдите Таю; маршрут отмечен на компасе.");
        }

        private string ConversationHeading() => activeDialogue?.Name ?? (edenOpen.Id switch
        {
            SpaceportId => "Космопорт Новой Эдем",
            AcademyId => "Академия ВКС · Курс пилота",
            _ => edenOpen.Contact
        });

        private float ConversationActionsHeight()
        {
            if (activeDialogue != null)
                return 36f;
            return edenOpen.Id switch
            {
                SpaceportId => 78f,
                AcademyId => quests.LessonsPassed > 0 && !quests.AcademyDebriefDue && !quests.CadetReturnDue ? 78f : 36f,
                "refinery" when FirstContractInProgress => 134f,
                "reserve" => 0f,
                _ when edenState == null => 38f,
                "market" => 134f,
                _ => 91f
            };
        }

        private void DrawConversationActions(Rect area)
        {
            if (activeDialogue == null)
            {
                DrawEdenService(area);
                return;
            }

            string action = activeDialogue.Action;
            bool canLeave = action != "Закрыть";
            if (canLeave && DrawHudButton(new Rect(area.x, area.y, 96, 35), "Уйти"))
            {
                CloseActiveConversation();
                return;
            }

            float actionWidth = Mathf.Min(208f, area.width - (canLeave ? 104f : 0f));
            if (DrawHudButton(new Rect(area.xMax - actionWidth, area.y, actionWidth, 35), action, primary: true))
                ConfirmNpcDialogue();
        }

        private void DrawObjectiveCompass(string name, Vector3 position)
        {
            if (planetMapOpen)
                return;

            if (compassPlacement.Drag(ChatHitArea.Contains(Event.current.mousePosition) ? Rect.zero : compassPlacement.Area))
            {
                SetChatOpen(false);
                edenMapOpen = true;
            }
            if (Event.current.type != EventType.Repaint)
                return;

            compassCardinal ??= new GUIStyle(hudCaption)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = false
            };
            compassCardinal.normal.textColor = HudMuted;
            compassTitle ??= HudStyle(17, FontStyle.Bold, Color.white);
            Rect panel = compassPlacement.Area;
            DrawHudCard(panel);
            FillPanel(new Rect(panel.x + 77, panel.y + 11, 1, 54), HudRule);

            var center = new Vector2(panel.x + 39, panel.y + 38);
            Vector3 forward = view.transform.forward;
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            for (int i = 0; i < CompassDirections.Length; i++)
            {
                float angle = (i * 90f - heading) * Mathf.Deg2Rad;
                var axis = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                Vector2 mark = center + axis * 25f;
                GUI.Label(new Rect(mark.x - 10, mark.y - 10, 20, 20), CompassDirections[i], compassCardinal);
                DrawCompassLine(center + axis * 15f, center + axis * 17f, 1f, HudMuted);
            }

            Vector3 offset = position - walker.transform.position;
            var horizontal = new Vector2(offset.x, offset.z);
            FillPanel(new Rect(center.x - 2, center.y - 2, 4, 4), Signal);
            if (horizontal.sqrMagnitude > 0.04f)
            {
                float relative = Mathf.Atan2(horizontal.x, horizontal.y) - heading * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Sin(relative), -Mathf.Cos(relative));
                var across = new Vector2(-direction.y, direction.x);
                Vector2 tip = center + direction * 14;
                Vector2 wings = tip - direction * 6;
                DrawCompassLine(center, tip, 2.5f, Signal);
                DrawCompassLine(wings + across * 5, tip, 2.5f, Signal);
                DrawCompassLine(wings - across * 5, tip, 2.5f, Signal);
            }
            GUI.Label(new Rect(panel.x + 88, panel.y + 9, 132, 38), name ?? "Карта колонии", compassTitle);
            GUI.Label(new Rect(panel.x + 89, panel.y + 47, 128, 19),
                name == null ? "Открыть карту" : $"{horizontal.magnitude:0} м · карта", hudCaption);
        }

        private static void DrawCompassLine(Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 direction = to - from;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.TRS(from, Quaternion.Euler(0, 0, angle), Vector3.one);
            FillPanel(new Rect(0, -width * 0.5f, direction.magnitude, width), color);
            GUI.matrix = previous;
        }

        private void DrawSiteLabel(string name, Vector3 position, Rect area, float scale, Rect questPanel)
        {
            Vector3 projected = view.WorldToScreenPoint(position);
            if (projected.z <= 0)
                return;
            float x = (projected.x - area.x) / scale;
            float y = (Screen.height - projected.y - area.y) / scale;
            if (x < 100 || x > 900 || y < 94 || y > 365 || (x < 450 && y < 154))
                return;
            float width = Mathf.Max(60f, hudSiteName.CalcSize(new GUIContent(name)).x + 20f);
            var marker = new Rect(x - width * 0.5f, y - 23, width, 24);
            if (!compassPlacement.Area.Overlaps(marker) && !questPanel.Overlaps(marker))
            {
                FillPanel(marker, HudSurface);
                GUI.Label(marker, name, hudSiteName);
            }
        }

        private static float MeasureHudText(string text, float width, GUIStyle style) =>
            Mathf.Ceil(style.CalcHeight(new GUIContent(text), width));

        private static void DrawHudCard(Rect area, Color? accent = null)
        {
            FillPanel(area, HudSurface);
            FillPanel(new Rect(area.x, area.y, area.width, accent.HasValue ? 2 : 1), accent ?? HudRule);
        }

        private bool DrawHudButton(Rect area, string title, bool primary = false)
        {
            bool hover = GUI.enabled && area.Contains(Event.current.mousePosition);
            Color fill = primary
                ? (hover ? new Color32(173, 246, 232, 255) : Aqua)
                : (hover ? new Color32(54, 84, 101, 255) : new Color32(34, 57, 72, 255));
            if (!GUI.enabled)
                fill = new Color32(46, 58, 65, 255);
            FillPanel(area, fill);
            return GUI.Button(area, title, primary && GUI.enabled ? hudPrimaryText : hudButtonText);
        }

        private static GUIStyle MakeHudButtonText(Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            return style;
        }

        private static GUIStyle HudStyle(int size, FontStyle weight, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = weight,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            style.normal.textColor = color;
            return style;
        }

        private static void FillPanel(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DisposeResidents()
        {
            foreach (ResidentMotion resident in residents.Values)
                resident.Model.Dispose();
            residents.Clear();
        }
    }
}
