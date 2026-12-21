using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private static readonly Color Alloy = new Color32(104, 126, 139, 255);
        private static readonly Color Ceramic = new Color32(197, 208, 200, 255);
        private static readonly Color Frame = new Color32(44, 58, 68, 255);
        private static readonly Color Glass = new Color32(82, 133, 146, 255);
        private static readonly Color Safety = new Color32(211, 157, 84, 255);

        private void BuildArrivalRoad(Transform outpost)
        {
            const float roadWidth = 5.3f;
            const float roadLength = 35f;
            RegisterColonyMapRoad(outpost, Vector2.down * roadLength * .5f, Vector2.up * roadLength * .5f, roadWidth);
            Part(outpost, PrimitiveType.Cube, new Vector3(0, -0.02f, 0), new Vector3(roadWidth, 0.10f, roadLength),
                new Color32(161, 152, 137, 255), false, concreteTexture, 0.48f);
            BuildDeck(outpost, Arrival, new Vector3(7.7f, 0.08f, 7.7f));
            Part(outpost, PrimitiveType.Cylinder, Arrival + Vector3.up * 0.08f, new Vector3(7.26f, 0.018f, 7.26f),
                Alloy, false, concreteTexture, 0.55f);
            Part(outpost, PrimitiveType.Cylinder, Arrival + Vector3.up * 0.102f,
                new Vector3(5.55f, 0.01f, 5.55f), Safety, false);
            Part(outpost, PrimitiveType.Cylinder, Arrival + Vector3.up * 0.116f,
                new Vector3(5.35f, 0.008f, 5.35f), Alloy, false, concreteTexture, 0.55f);
            for (int angle = 0; angle < 360; angle += 45)
            {
                var radial = Quaternion.Euler(0, angle, 0);
                var marker = Panel(outpost, Arrival + radial * new Vector3(0, 0.12f, 3.25f),
                    new Vector3(0.55f, 0.025f, 0.13f), Safety, glow: 0.23f);
                marker.transform.localRotation = radial;
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -7; z <= 11; z += 3)
                {
                    Panel(outpost, new Vector3(side * 2.45f, 0.052f, z), new Vector3(0.055f, 0.015f, 1.21f), Ceramic);
                    if ((z + 7) % 6 != 0)
                        continue;
                    var post = new Vector3(side * 2.79f, 0, z);
                    Panel(outpost, post + Vector3.up * 0.32f, new Vector3(0.14f, 0.68f, 0.23f), Frame);
                    Panel(outpost, post + Vector3.up * 0.59f, new Vector3(0.15f, 0.085f, 0.24f), Safety, glow: 0.35f);
                }
            }

            // Low-profile utility raceways and service covers make the arrival route read as maintained infrastructure.
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(outpost, new Vector3(side * 3.52f, 0.075f, 0), new Vector3(0.16f, 0.12f, 34.2f), Frame);
                for (int cover = -2; cover <= 2; cover++)
                {
                    Panel(outpost, new Vector3(side * 3.52f, 0.145f, cover * 6.7f),
                        new Vector3(0.22f, 0.045f, 0.42f), Alloy);
                }
            }

            // The colony shader lights nearby surfaces beneath each emissive lens.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int lamp = 0; lamp < 4; lamp++)
                {
                    float z = -12f + lamp * 8.0f;
                    Vector3 foot = new Vector3(side * 3.34f, 0, z);
                    Panel(outpost, foot + Vector3.up * 0.58f, new Vector3(0.22f, 1.16f, 0.22f), Frame);
                    Panel(outpost, foot + Vector3.up * 1.17f, new Vector3(0.32f, 0.13f, 0.32f), Alloy);
                    Panel(outpost, foot + Vector3.up * 1.25f, new Vector3(0.24f, 0.035f, 0.24f),
                        new Color32(105, 190, 190, 255), glow: 0.62f);
                    AddColonyLamp(outpost.TransformPoint(foot + Vector3.up * 1.24f), 5.8f);
                    Panel(outpost, foot + new Vector3(0, 0.12f, 0), new Vector3(0.34f, 0.12f, 0.34f), Safety);
                }
            }
        }

        private void BuildHabitat(Transform outpost)
        {
            Transform root = Building(outpost, "Habitat · panoramic dormitory", new Vector3(-8, 0, 2));
            Part(root, PrimitiveType.Cube, new Vector3(0, 1.26f, 0), new Vector3(6.5f, 2.52f, 5.8f),
                Alloy, true, concreteTexture, 0.49f);
            Panel(root, new Vector3(0, 0.29f, -2.96f), new Vector3(6.7f, 0.57f, 0.38f), Frame);
            Panel(root, new Vector3(0, 2.6f, -0.13f), new Vector3(7.12f, 0.31f, 6.7f), Ceramic);
            Panel(root, new Vector3(-0.88f, 1.56f, -2.95f), new Vector3(4.62f, 1.34f, 0.20f), Frame);
            Panel(root, new Vector3(-0.88f, 1.58f, -3.08f), new Vector3(4.39f, 1.10f, 0.10f), WindowAmber, gloss: 0.42f, glow: 0.16f);
            for (int mullion = -2; mullion <= 2; mullion++)
                Panel(root, new Vector3(-0.88f + mullion * 0.86f, 1.58f, -3.16f), new Vector3(0.065f, 1.18f, 0.12f), Frame);
            Panel(root, new Vector3(2.05f, 1.06f, -3.03f), new Vector3(1.34f, 2.11f, 0.23f), Frame);
            Panel(root, new Vector3(2.05f, 1.03f, -3.17f), new Vector3(1.12f, 1.93f, 0.10f), Alloy);
            Panel(root, new Vector3(2.05f, 2.07f, -3.24f), new Vector3(1.09f, 0.095f, 0.18f), Safety, glow: 0.41f);
            Panel(root, new Vector3(1.95f, 0.07f, -3.39f), new Vector3(2.08f, 0.15f, 0.75f), Frame);
            for (int panel = -1; panel <= 1; panel++)
            {
                Panel(root, new Vector3(3.28f, 0.42f, panel * 1.65f), new Vector3(0.11f, 0.56f, 1.51f), Frame);
                Panel(root, new Vector3(3.30f, 1.77f, panel * 1.65f), new Vector3(0.09f, 0.91f, 1.36f), Glass, gloss: 0.45f);
            }
            // Recessed facade frame gives the panoramic glazing a readable architectural depth.
            Panel(root, new Vector3(-0.88f, 2.30f, -3.25f), new Vector3(4.72f, 0.105f, 0.18f), Alloy);
            Panel(root, new Vector3(-0.88f, 0.84f, -3.25f), new Vector3(4.72f, 0.105f, 0.18f), Alloy);
            for (int fin = -1; fin <= 1; fin++)
            {
                Panel(root, new Vector3(fin * 2.12f, 1.57f, -2.91f),
                    new Vector3(0.13f, 1.65f, 0.34f), Ceramic);
                Panel(root, new Vector3(fin * 2.12f, 1.57f, -3.10f),
                    new Vector3(0.045f, 1.39f, 0.045f), Safety, glow: 0.08f);
            }
            AddSolarArray(root, new Vector3(-0.68f, 2.99f, 0.49f));
            AddFacilitySign(root, new Vector3(-0.23f, 2.57f, -3.52f), "ЖИЛОЙ МОДУЛЬ", new Color32(88, 178, 184, 255));
        }

        private void BuildWorkshop(Transform outpost)
        {
            Transform root = Building(outpost, "Workshop · service hangar", new Vector3(8, 0, 7));
            Part(root, PrimitiveType.Cube, new Vector3(0, 1.68f, 0), new Vector3(6.8f, 3.36f, 6.5f),
                Alloy, true, concreteTexture, 0.51f);
            Panel(root, new Vector3(0.36f, 3.52f, 0.12f), new Vector3(7.43f, 0.45f, 6.88f), Frame);
            Panel(root, new Vector3(0.36f, 3.79f, 0.18f), new Vector3(6.55f, 0.17f, 6.1f), Alloy);
            Panel(root, new Vector3(-0.27f, 1.36f, -3.27f), new Vector3(4.40f, 2.75f, 0.28f), Frame);
            Panel(root, new Vector3(-0.27f, 1.37f, -3.42f), new Vector3(3.92f, 2.43f, 0.17f), Alloy);
            for (int section = 1; section <= 7; section++)
                Panel(root, new Vector3(-0.27f, 0.19f + section * 0.31f, -3.52f), new Vector3(3.87f, 0.036f, 0.04f), Frame);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(root, new Vector3(-0.27f + side * 2.22f, 1.41f, -3.52f), new Vector3(0.22f, 2.83f, 0.38f), Safety);
                Panel(root, new Vector3(side * 3.49f, 1.5f, -0.17f), new Vector3(0.22f, 2.91f, 5.75f), Frame);
            }
            Panel(root, new Vector3(0, 2.86f, -3.50f), new Vector3(5.07f, 0.17f, 0.52f), Safety, glow: 0.24f);
            Panel(root, new Vector3(2.76f, 4.12f, 1.3f), new Vector3(0.55f, 1.60f, 0.66f), Frame);
            Panel(root, new Vector3(2.76f, 4.92f, 1.3f), new Vector3(0.69f, 0.19f, 0.81f), Alloy);
            for (int rib = 0; rib < 5; rib++)
                Panel(root, new Vector3(-3.59f, 1.49f, -2.40f + rib * 1.18f),
                    new Vector3(0.18f, 2.93f, 0.13f), Alloy);
            // Roof-mounted ventilation and service equipment make the workshop read as an operating facility.
            for (int vent = -1; vent <= 1; vent++)
            {
                float x = vent * 1.72f;
                Panel(root, new Vector3(x, 3.96f, 1.55f), new Vector3(0.88f, 0.22f, 1.08f), Frame);
                Panel(root, new Vector3(x, 4.10f, 1.55f), new Vector3(0.69f, 0.10f, 0.84f), Alloy);
                for (int grille = 0; grille < 3; grille++)
                    Panel(root, new Vector3(x, 4.16f, 1.24f + grille * 0.28f),
                        new Vector3(0.55f, 0.025f, 0.035f), Safety);
            }
            Panel(root, new Vector3(3.51f, 2.35f, 1.55f), new Vector3(0.12f, 0.48f, 2.1f), Safety, glow: 0.07f);
            AddCargoCrate(root, new Vector3(2.81f, 0f, -4.46f), -9f);
            AddCargoCrate(root, new Vector3(3.85f, 0f, -4.37f), 12f);
            AddFacilitySign(root, new Vector3(-0.20f, 3.52f, -3.42f), "МАСТЕРСКАЯ", Safety);
            DressWorkshopRiverFacade(root);
        }

        private void AddCargoCrate(Transform parent, Vector3 position, float angle)
        {
            Transform root = Building(parent, "Workshop cargo crate", position);
            root.localRotation = Quaternion.Euler(0, angle, 0);
            Part(root, PrimitiveType.Cube, Vector3.up * 0.38f, new Vector3(0.96f, 0.76f, 0.71f), Frame);
            Panel(root, Vector3.up * 0.74f, new Vector3(1.01f, 0.12f, 0.76f), Alloy);
            Panel(root, new Vector3(0, 0.37f, -0.371f), new Vector3(0.69f, 0.21f, 0.08f), Safety);
        }

        private void AddSolarArray(Transform parent, Vector3 position)
        {
            Transform rack = Building(parent, "Roof solar array", position);
            rack.localRotation = Quaternion.Euler(-14, 0, 0);
            Panel(rack, Vector3.zero, new Vector3(3.65f, 0.12f, 2.18f), Frame);
            for (int cell = 0; cell < 6; cell++)
                Panel(rack, new Vector3(-1.48f + cell * 0.59f, 0.068f, 0),
                    new Vector3(0.55f, 0.031f, 2.05f), new Color32(32, 71, 108, 255), gloss: 0.6f);
        }

        private void BuildRelay(Transform outpost)
        {
            Transform root = Building(outpost, "Relay · survey mast", Relay);
            BuildDeck(root, Vector3.up * 0.045f, new Vector3(4.15f, 0.13f, 4.15f));
            Panel(root, Vector3.up * 0.4f, new Vector3(1.45f, 0.63f, 1.45f), Alloy);
            Part(root, PrimitiveType.Cylinder, Vector3.up * 2.48f, new Vector3(0.42f, 2.36f, 0.42f), Frame, false);
            for (int support = 0; support < 3; support++)
            {
                float angle = support * Mathf.PI * 2f / 3;
                var foot = new Vector3(Mathf.Cos(angle), 0.25f, Mathf.Sin(angle)) * 1.6f;
                var tip = new Vector3(0, 3.85f, 0);
                var strut = Panel(root, (foot + tip) * 0.5f, new Vector3(0.14f, (tip - foot).magnitude, 0.19f), Alloy);
                strut.transform.localRotation = Quaternion.FromToRotation(Vector3.up, tip - foot);
            }
            Panel(root, Vector3.up * 3.93f, new Vector3(1.29f, 0.60f, 0.23f), Ceramic);
            Panel(root, new Vector3(0, 3.93f, -0.13f), new Vector3(1.10f, 0.10f, 0.10f), Safety, glow: 0.54f);
            Panel(root, Vector3.up * 4.92f, new Vector3(0.07f, 1.30f, 0.08f), Alloy);
            Panel(root, Vector3.up * 5.58f, new Vector3(0.25f, 0.13f, 0.22f), Safety, glow: 0.65f);
        }

        private void BuildDeck(Transform parent, Vector3 position, Vector3 size)
        {
            var deck = Part(parent, PrimitiveType.Cylinder, position, size, Frame, false);
            deck.AddComponent<MeshCollider>().sharedMesh = deck.GetComponent<MeshFilter>().sharedMesh;
        }

        private static Transform Building(Transform parent, string name, Vector3 position)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            return root;
        }

        private GameObject Panel(Transform parent, Vector3 position, Vector3 size, Color tint,
            float gloss = 0.19f, float glow = 0f)
        {
            return Part(parent, PrimitiveType.Cube, position, size, tint, false, gloss: gloss, glow: glow);
        }
    }
}
