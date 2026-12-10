using System;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    /// <summary>
    /// Lightweight local fauna for the New Eden arrival valley.
    /// The catalog IDs and behaviors follow SPECIES_CATALOG.md; distant populations
    /// remain a server-side ecology responsibility and are not simulated here.
    /// </summary>
    public sealed class NewEdenWildlife : MonoBehaviour
    {
        public enum Species { LeafTail, ValleyStag, RiverOtter, Glasswing }

        public struct SpawnPoint
        {
            public Species species;
            public Vector3 position;
            public float roamRadius;

            public SpawnPoint(Species species, Vector3 position, float roamRadius)
            {
                this.species = species;
                this.position = position;
                this.roamRadius = roamRadius;
            }
        }

        private enum Behaviour { Forage, Wander, Rest, Flee }

        private sealed class Animal
        {
            public Transform root;
            public Transform body;
            public Transform head;
            public Transform[] legs;
            public Transform leftWing;
            public Transform rightWing;
            public float hoverHeight;
            public bool isPollinator;
            public Vector3 home;
            public Vector3 target;
            public Vector3 bodyRest;
            public float radius;
            public float speed;
            public float timer;
            public float phase;
            public Behaviour behaviour;
        }

        private readonly List<Animal> animals = new List<Animal>();
        private readonly System.Random random = new System.Random(481516);
        private Func<float, float, float> sampleHeight;
        private Transform player;
        private int currentSeason = -1;
        private Material leafTailMaterial;
        private Material stagMaterial;
        private Material otterMaterial;
        private Material darkMaterial;
        private Material antlerMaterial;
        private Material wingMaterial;

        public void Initialize(Func<float, float, float> heightSampler, params SpawnPoint[] spawnPoints)
        {
            sampleHeight = heightSampler;
            leafTailMaterial = MakeMaterial(new Color32(133, 119, 83, 255));
            stagMaterial = MakeMaterial(new Color32(137, 101, 69, 255));
            otterMaterial = MakeMaterial(new Color32(75, 96, 91, 255));
            darkMaterial = MakeMaterial(new Color32(38, 48, 45, 255));
            antlerMaterial = MakeMaterial(new Color32(173, 151, 112, 255));
            wingMaterial = MakeMaterial(new Color32(164, 196, 190, 255));

            foreach (SpawnPoint point in spawnPoints)
                animals.Add(CreateAnimal(point));
        }

        public void SetPlayer(Transform target) => player = target;

        public void SetSeason(int season)
        {
            season = Mathf.Clamp(season, 0, 3);
            if (currentSeason == season)
                return;
            currentSeason = season;
            bool pollinatorsActive = season == 0 || season == 1;
            foreach (Animal animal in animals)
            {
                if (animal.isPollinator)
                    animal.root.gameObject.SetActive(pollinatorsActive);
            }
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (delta <= 0f || sampleHeight == null)
                return;

            foreach (Animal animal in animals)
                TickAnimal(animal, delta);
        }

        private Animal CreateAnimal(SpawnPoint spawn)
        {
            var animal = new Animal
            {
                home = spawn.position,
                target = spawn.position,
                radius = Mathf.Max(2f, spawn.roamRadius),
                speed = spawn.species == Species.LeafTail ? 1.25f
                    : spawn.species == Species.ValleyStag ? 1.65f
                    : spawn.species == Species.Glasswing ? 0.82f : 0.95f,
                hoverHeight = spawn.species == Species.Glasswing ? 0.72f : 0.035f,
                isPollinator = spawn.species == Species.Glasswing,
                phase = (float)random.NextDouble() * Mathf.PI * 2f,
                behaviour = Behaviour.Forage,
                timer = 1.5f + (float)random.NextDouble() * 2f
            };

            string id = spawn.species switch
            {
                Species.LeafTail => "FA-ED-001 Leaf-tail",
                Species.ValleyStag => "FA-ED-002 Valley stag",
                Species.Glasswing => "FA-ED-005 Glasswing pollinator",
                _ => "FA-ED-004 River otter"
            };
            animal.root = new GameObject(id).transform;
            animal.root.SetParent(transform, false);
            animal.root.localPosition = spawn.position;

            if (spawn.species == Species.Glasswing)
            {
                animal.body = CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(0f, 0.19f, 0f), new Vector3(0.13f, 0.12f, 0.34f),
                    Quaternion.identity, darkMaterial).transform;
                animal.bodyRest = animal.body.localPosition;
                animal.head = CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(0.19f, 0.22f, 0f), Vector3.one * 0.13f,
                    Quaternion.identity, leafTailMaterial).transform;
                CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(0.245f, 0.245f, -0.045f), Vector3.one * 0.026f,
                    Quaternion.identity, darkMaterial);
                CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(0.245f, 0.245f, 0.045f), Vector3.one * 0.026f,
                    Quaternion.identity, darkMaterial);
                animal.leftWing = CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(-0.035f, 0.29f, -0.17f), new Vector3(0.31f, 0.025f, 0.19f),
                    Quaternion.identity, wingMaterial).transform;
                animal.rightWing = CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(-0.035f, 0.29f, 0.17f), new Vector3(0.31f, 0.025f, 0.19f),
                    Quaternion.identity, wingMaterial).transform;
                animal.legs = new Transform[6];
                for (int i = 0; i < animal.legs.Length; i++)
                {
                    float x = 0.08f - (i / 2) * 0.12f;
                    float z = (i % 2 == 0 ? -1f : 1f) * 0.075f;
                    animal.legs[i] = CreatePart(animal.root, PrimitiveType.Capsule,
                        new Vector3(x, 0.10f, z), new Vector3(0.022f, 0.095f, 0.022f),
                        Quaternion.Euler(0f, 0f, 18f), darkMaterial).transform;
                }
                return animal;
            }

            Material coat = spawn.species == Species.LeafTail ? leafTailMaterial
                : spawn.species == Species.ValleyStag ? stagMaterial : otterMaterial;
            float bodyLength = spawn.species == Species.ValleyStag ? 0.72f
                : spawn.species == Species.RiverOtter ? 0.70f : 0.48f;
            float bodyHeight = spawn.species == Species.RiverOtter ? 0.27f
                : spawn.species == Species.ValleyStag ? 0.43f : 0.31f;
            float bodyWidth = spawn.species == Species.ValleyStag ? 0.34f
                : spawn.species == Species.RiverOtter ? 0.26f : 0.25f;

            animal.body = CreatePart(animal.root, PrimitiveType.Capsule,
                new Vector3(0f, bodyHeight + 0.16f, 0f),
                new Vector3(bodyWidth, bodyHeight * 0.58f, bodyLength),
                Quaternion.Euler(0f, 0f, 90f), coat).transform;
            animal.bodyRest = animal.body.localPosition;

            float headX = bodyLength * 0.72f;
            float headY = bodyHeight + 0.27f;
            animal.head = CreatePart(animal.root, PrimitiveType.Sphere, new Vector3(headX, headY, 0f),
                Vector3.one * (spawn.species == Species.ValleyStag ? 0.29f : 0.23f),
                Quaternion.identity, coat).transform;

            CreatePart(animal.root, PrimitiveType.Sphere,
                new Vector3(headX + 0.095f, headY + 0.025f, -0.078f),
                Vector3.one * 0.045f, Quaternion.identity, darkMaterial);
            CreatePart(animal.root, PrimitiveType.Sphere,
                new Vector3(headX + 0.095f, headY + 0.025f, 0.078f),
                Vector3.one * 0.045f, Quaternion.identity, darkMaterial);

            if (spawn.species == Species.LeafTail)
            {
                CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(-bodyLength * 0.83f, bodyHeight + 0.18f, 0f),
                    new Vector3(0.17f, 0.12f, 0.13f), Quaternion.identity, leafTailMaterial);
                CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(headX - 0.08f, headY + 0.19f, -0.09f),
                    new Vector3(0.075f, 0.18f, 0.055f), Quaternion.Euler(0f, 0f, -18f), coat);
                CreatePart(animal.root, PrimitiveType.Sphere,
                    new Vector3(headX - 0.08f, headY + 0.19f, 0.09f),
                    new Vector3(0.075f, 0.18f, 0.055f), Quaternion.Euler(0f, 0f, -18f), coat);
            }
            else if (spawn.species == Species.ValleyStag)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side * 0.11f;
                    CreatePart(animal.root, PrimitiveType.Capsule,
                        new Vector3(headX - 0.045f, headY + 0.23f, z),
                        new Vector3(0.045f, 0.22f, 0.045f),
                        Quaternion.Euler(0f, 0f, -18f), antlerMaterial);
                    CreatePart(animal.root, PrimitiveType.Capsule,
                        new Vector3(headX + 0.045f, headY + 0.34f, z),
                        new Vector3(0.032f, 0.13f, 0.032f),
                        Quaternion.Euler(0f, 0f, 24f), antlerMaterial);
                }
            }
            else
            {
                CreatePart(animal.root, PrimitiveType.Capsule,
                    new Vector3(-bodyLength * 0.88f, bodyHeight + 0.08f, 0f),
                    new Vector3(0.11f, 0.28f, 0.12f),
                    Quaternion.Euler(0f, 0f, 90f), coat);
            }

            animal.legs = new Transform[4];
            for (int i = 0; i < animal.legs.Length; i++)
            {
                float x = (i < 2 ? -1f : 1f) * bodyLength * 0.31f;
                float z = (i % 2 == 0 ? -1f : 1f) * bodyWidth * 0.62f;
                animal.legs[i] = CreatePart(animal.root, PrimitiveType.Capsule,
                    new Vector3(x, 0.22f, z), new Vector3(0.075f, 0.22f, 0.075f),
                    Quaternion.identity, coat).transform;
            }

            return animal;
        }

        private static GameObject CreatePart(Transform parent, PrimitiveType shape, Vector3 position,
            Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = shape.ToString();
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = false;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return part;
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Legacy Shaders/Diffuse");
            var material = new Material(shader);
            material.color = color;
            material.enableInstancing = true;
            return material;
        }

        private void TickAnimal(Animal animal, float delta)
        {
            animal.timer -= delta;
            Vector3 current = animal.root.localPosition;
            Vector3 toPlayer = player == null ? Vector3.zero : player.position - transform.TransformPoint(current);
            toPlayer.y = 0f;

            if (player != null && toPlayer.sqrMagnitude < 64f
                && animal.behaviour != Behaviour.Flee)
            {
                Vector3 away = -toPlayer.normalized;
                if (away.sqrMagnitude < 0.1f)
                    away = Vector3.forward;
                animal.target = animal.home + away * animal.radius;
                animal.behaviour = Behaviour.Flee;
                animal.timer = 2.4f;
            }
            else if (animal.timer <= 0f)
            {
                float choice = (float)random.NextDouble();
                if (choice < 0.22f)
                {
                    animal.behaviour = Behaviour.Rest;
                    animal.timer = 2.0f + (float)random.NextDouble() * 3.5f;
                }
                else
                {
                    animal.behaviour = choice < 0.67f ? Behaviour.Forage : Behaviour.Wander;
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float distance = (float)random.NextDouble() * animal.radius;
                    animal.target = animal.home + new Vector3(Mathf.Cos(angle) * distance, 0f,
                        Mathf.Sin(angle) * distance);
                    animal.timer = 2.5f + (float)random.NextDouble() * 4.5f;
                }
            }

            Vector3 next = current;
            if (animal.behaviour != Behaviour.Rest)
            {
                Vector3 direction = animal.target - current;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.04f)
                {
                    direction.Normalize();
                    float speed = animal.speed * (animal.behaviour == Behaviour.Flee ? 2.3f : 1f);
                    next += direction * speed * delta;
                    animal.root.localRotation = Quaternion.Slerp(animal.root.localRotation,
                        Quaternion.LookRotation(direction), Mathf.Clamp01(delta * 4.5f));
                }
            }

            next.x = Mathf.Clamp(next.x, animal.home.x - animal.radius, animal.home.x + animal.radius);
            next.z = Mathf.Clamp(next.z, animal.home.z - animal.radius, animal.home.z + animal.radius);
            next.y = sampleHeight(next.x, next.z) + animal.hoverHeight;
            animal.root.localPosition = next;

            float moving = animal.behaviour == Behaviour.Rest ? 0f : 1f;
            float bob = Mathf.Sin(Time.time * (animal.behaviour == Behaviour.Flee ? 11f : 5f) + animal.phase);
            animal.body.localPosition = animal.bodyRest + Vector3.up * (bob * (animal.hoverHeight > 0.1f ? 0.055f : 0.018f) * moving);
            if (animal.leftWing != null && animal.rightWing != null)
            {
                float flap = Mathf.Sin(Time.time * 24f + animal.phase) * 48f;
                animal.leftWing.localRotation = Quaternion.Euler(flap, 0f, -12f);
                animal.rightWing.localRotation = Quaternion.Euler(-flap, 0f, 12f);
            }
            Quaternion feedingPose = animal.behaviour == Behaviour.Forage
                ? Quaternion.Euler(22f, 0f, 0f) : Quaternion.identity;
            if (animal.hoverHeight < 0.1f)
                animal.head.localRotation = Quaternion.Slerp(animal.head.localRotation,
                    feedingPose, Mathf.Clamp01(delta * 2.8f));
            for (int i = 0; i < animal.legs.Length; i++)
            {
                float phase = Time.time * 6.5f + animal.phase + (i % 2) * Mathf.PI;
                animal.legs[i].localRotation = Quaternion.Euler(Mathf.Sin(phase) * 17f * moving, 0f, 0f);
            }

            if (animal.behaviour == Behaviour.Flee && animal.timer <= 0f)
                animal.behaviour = Behaviour.Wander;
        }

        private void OnDestroy()
        {
            Destroy(leafTailMaterial);
            Destroy(stagMaterial);
            Destroy(otterMaterial);
            Destroy(darkMaterial);
            Destroy(antlerMaterial);
            Destroy(wingMaterial);
        }
    }
}
