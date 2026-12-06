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
        private static readonly string[] DirectionNames = { "север", "восток", "юг", "запад" };

        private readonly SettlementQuests quests = new SettlementQuests();
        private readonly List<Site> sites = new List<Site>();
        private readonly List<ColonistAppearance> residents = new List<ColonistAppearance>();
        private SettlementQuests.Dialogue activeDialogue;
        private GUIStyle dialogueText;
        private GUIStyle dialogueTitle;
        private GUIStyle hudCaption;
        private GUIStyle siteLabel;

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

            AddFacilitySign(outpost, new Vector3(-8, 2.45f, -1.08f), "ЖИЛОЙ МОДУЛЬ", new Color32(90, 165, 182, 255));
            AddFacilitySign(outpost, new Vector3(8, 2.45f, 3.92f), "МАСТЕРСКАЯ", Signal);
            BuildClinic(outpost);

            AddResident(outpost, Place.Mira, "Мира", new Vector3(1.05f, 0, -7.5f), true,
                new Color32(39, 130, 126, 255));
            AddResident(outpost, Place.Lev, "Лев", new Vector3(7.7f, 0, 2.4f), false,
                new Color32(176, 97, 52, 255));
            AddResident(outpost, Place.Medic, "Ада", new Vector3(-7.3f, 0, 19.7f), true,
                new Color32(156, 179, 183, 255));

            var relayAnchor = new GameObject("Relay interaction").transform;
            relayAnchor.SetParent(outpost, false);
            relayAnchor.localPosition = Relay;
            sites.Add(new Site(Place.Relay, "Ретранслятор", "Осмотреть", relayAnchor, 4.65f));

            BuildWetland(outpost);
            AddSample(outpost, Place.SampleOne, new Vector3(-16.4f, 0, 14.1f));
            AddSample(outpost, Place.SampleTwo, new Vector3(-20.3f, 0, 13.2f));
            AddSample(outpost, Place.SampleThree, new Vector3(-23.3f, 0, 17.4f));
        }

        private void BuildClinic(Transform outpost)
        {
            Vector3 center = new Vector3(-8.8f, 0, 24.9f);
            var wall = new Color32(188, 206, 211, 255);
            var frame = new Color32(46, 83, 91, 255);
            var stripe = new Color32(185, 113, 128, 255);

            Part(outpost, PrimitiveType.Cube, center + Vector3.up * 1.35f, new Vector3(6.6f, 2.7f, 4.7f), wall);
            Part(outpost, PrimitiveType.Cube, center + Vector3.up * 2.75f, new Vector3(7f, 0.28f, 5f), frame, false);
            Part(outpost, PrimitiveType.Cube, center + new Vector3(0, 1.25f, -2.37f),
                new Vector3(1.42f, 2.45f, 0.12f), frame, false);
            Part(outpost, PrimitiveType.Cube, center + new Vector3(0, 2.38f, -3.1f),
                new Vector3(3.05f, 0.14f, 1.6f), frame, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(outpost, PrimitiveType.Cube, center + new Vector3(side * 2.05f, 1.55f, -2.39f),
                    new Vector3(1.7f, 0.75f, 0.15f), new Color32(80, 161, 167, 255), false);
                Part(outpost, PrimitiveType.Cube, center + new Vector3(side * 1.38f, 1.15f, -3.76f),
                    new Vector3(0.13f, 2.32f, 0.13f), wall, false);
                Part(outpost, PrimitiveType.Cube, center + new Vector3(side * 2.88f, 0.55f, -2.39f),
                    new Vector3(0.26f, 0.93f, 0.14f), stripe, false);
            }
            AddFacilitySign(outpost, center + new Vector3(0, 2.99f, -2.43f), "МЕДПУНКТ", stripe);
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
            labelObject.GetComponent<MeshRenderer>().sharedMaterial = buildingLabel.font.material;
            buildingLabel.fontSize = 56;
            buildingLabel.characterSize = 0.034f;
            buildingLabel.anchor = TextAnchor.MiddleCenter;
            buildingLabel.color = new Color32(228, 242, 243, 255);
        }

        private void AddResident(Transform outpost, Place place, string name, Vector3 position, bool female, Color outfit)
        {
            var resident = new GameObject(name).transform;
            resident.SetParent(outpost, false);
            resident.localPosition = position;
            var model = new ColonistAppearance(resident, female, outfit, Color.white, colonyShader);
            model.Root.localRotation = Quaternion.Euler(0, place == Place.Mira ? 14 : -18, 0);
            model.UpdatePose(position.y, 0f);
            residents.Add(model);
            sites.Add(new Site(place, name, "Поговорить", resident, 2.05f));
        }

        private void BuildWetland(Transform outpost)
        {
            Vector3 pool = new Vector3(-21.8f, 0, 21.3f);
            var bank = new Color32(95, 116, 95, 255);
            Part(outpost, PrimitiveType.Cylinder, pool + Vector3.up * 0.045f, new Vector3(14.2f, 0.045f, 10.1f),
                bank, false);
            Part(outpost, PrimitiveType.Cylinder, pool + Vector3.up * 0.125f, new Vector3(12.85f, 0.03f, 8.8f),
                new Color32(55, 126, 139, 255), false);
            Part(outpost, PrimitiveType.Cylinder, pool + new Vector3(-1.6f, 0.163f, 0.22f),
                new Vector3(8.75f, 0.009f, 6.8f), new Color32(61, 143, 156, 255), false);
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
                        new Vector3(0.045f, height, 0.048f), Color.Lerp(Leaf, bank, blade * 0.21f), false);
                    stalk.transform.localRotation = Quaternion.Euler(blade * 7 - 5, i * 13, blade * 9 - 8);
                }
            }

            for (int i = 0; i < 19; i++)
            {
                bool west = i < 11;
                float x = west ? -random.Next(16, 31) : random.Next(13, 30);
                float z = west && i < 5 ? random.Next(-23, 8) : random.Next(27, 38);
                BuildTree(outpost, new Vector3(x, 0, z), random.Next(22, 43) * 0.1f, random.Next(360));
            }

            for (int i = 0; i < 27; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * random.Next(6, 31);
                float z = random.Next(-27, 35);
                if (x < -13 && z > 12 && z < 28)
                    continue;
                float width = random.Next(4, 13) * 0.1f;
                Part(outpost, PrimitiveType.Sphere, new Vector3(x, width * 0.15f, z),
                    new Vector3(width, width * 0.5f, width * 0.8f), Color.Lerp(Leaf, bank, (i % 5) * 0.16f), false);
            }
        }

        private void BuildTree(Transform outpost, Vector3 position, float height, float turn)
        {
            var tree = new GameObject("New Eden tree").transform;
            tree.SetParent(outpost, false);
            tree.localPosition = position;
            tree.localRotation = Quaternion.Euler(0, turn, 0);
            Part(tree, PrimitiveType.Cylinder, Vector3.up * (height * 0.42f),
                new Vector3(height * 0.125f, height * 0.42f, height * 0.125f), Trunk);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2.09f;
                Vector3 side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var branch = Part(tree, PrimitiveType.Cylinder, side * (height * 0.15f) + Vector3.up * (height * 0.68f),
                    new Vector3(height * 0.07f, height * 0.20f, height * 0.07f), Trunk, false);
                branch.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.up + side);
                Part(tree, PrimitiveType.Sphere, side * (height * 0.29f) + Vector3.up * (height * (0.86f + i * 0.05f)),
                    new Vector3(height * 0.78f, height * 0.48f, height * 0.65f),
                    Color.Lerp(Leaf, new Color32(120, 157, 101, 255), i * 0.24f), false);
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
            if (activeDialogue != null)
            {
                var finished = activeDialogue;
                activeDialogue = null;
                finished.Confirm();
                return;
            }

            Site site = NearestSite(false, InteractionRange);
            if (site == null)
                return;
            activeDialogue = quests.Open(site.Place);
            if (quests.HasSample(site.Place))
                site.Anchor.gameObject.SetActive(false);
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

        private void DrawSettlementHud(Rect area, float scale)
        {
            dialogueTitle ??= HudStyle(22, FontStyle.Bold, Color.white);
            dialogueText ??= HudStyle(19, FontStyle.Normal, new Color32(222, 234, 237, 255));
            hudCaption ??= HudStyle(15, FontStyle.Normal, Aqua);
            siteLabel ??= new GUIStyle(label) { fontSize = 17 };
            siteLabel.normal.textColor = Aqua;

            FillPanel(new Rect(24, 21, 328, 117), Ink);
            GUI.Label(new Rect(40, 31, 296, 22), $"{creator.Nickname} · {creator.Background}", hudCaption);
            GUI.Label(new Rect(40, 54, 296, 23), quests.Complete ? "Задания завершены" : quests.Title, dialogueTitle);
            GUI.Label(new Rect(40, 81, 294, 45), quests.Instruction, dialogueText);

            if (activeDialogue != null)
            {
                FillPanel(new Rect(272, 291, 695, 168), Ink);
                GUI.Label(new Rect(293, 304, 640, 28), activeDialogue.Name, dialogueTitle);
                GUI.Label(new Rect(293, 343, 647, 51), activeDialogue.Text, dialogueText);
                if (GUI.Button(new Rect(665, 406, 276, 42), activeDialogue.Action, button))
                    Interact();
                return;
            }

            Site target = NearestSite(true, float.PositiveInfinity);
            if (target != null)
            {
                Vector3 offset = target.Anchor.position - walker.transform.position;
                float angle = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                int index = Mathf.RoundToInt(Mathf.Repeat(angle, 360) / 90f) % DirectionNames.Length;
                FillPanel(new Rect(691, 21, 285, 58), Ink);
                GUI.Label(new Rect(708, 32, 251, 28),
                    $"{target.Name} · {offset.magnitude:0} м · {DirectionNames[index]}", dialogueText);
                DrawSiteLabel(target, area, scale);
            }

            for (int i = 0; i < Directions.Length; i++)
                GUI.Box(Directions[i], Arrows[i], button);

            Site nearby = NearestSite(false, InteractionRange);
            if (nearby != null && GUI.Button(new Rect(688, 399, 289, 56), $"{nearby.Verb} · {nearby.Name}", button))
                Interact();
        }

        private void DrawSiteLabel(Site target, Rect area, float scale)
        {
            Vector3 projected = view.WorldToScreenPoint(target.Anchor.position + Vector3.up * target.LabelHeight);
            if (projected.z <= 0)
                return;
            float x = (projected.x - area.x) / scale;
            float y = (Screen.height - projected.y - area.y) / scale;
            if (x < 100 || x > 900 || y < 94 || y > 365 || (x < 450 && y < 154))
                return;
            GUI.Box(new Rect(x - 89, y - 25, 178, 31), target.Name, siteLabel);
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
            foreach (ColonistAppearance resident in residents)
                resident.Dispose();
            residents.Clear();
        }
    }
}
