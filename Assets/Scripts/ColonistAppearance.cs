using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class ColonistAppearance
    {
        private readonly Material uniform;
        private readonly Material eyes;
        private readonly Bone[] thighs = new Bone[2];
        private readonly Bone[] calves = new Bone[2];
        private readonly Bone[] arms = new Bone[2];
        private readonly Bone[] forearms = new Bone[2];
        private readonly Bone chest;
        private readonly Bone neck;
        private float clock;
        private float phase;
        private float strideBlend;
        private float speechBlend;
        private float workBlend;
        private float headYaw;
        private float turnBank;

        public Transform Root { get; }
        public bool Female { get; }
        public Color Outfit => uniform.GetColor("_Color");
        public Color Complexion => uniform.GetColor("_SkinTint");

        public ColonistAppearance(Transform parent, bool female, Color outfit, Color complexion, Shader shader)
        {
            Female = female;
            string model = female ? "Female" : "Male";
            Root = new GameObject("Colonist appearance").transform;
            Root.SetParent(parent, false);
            var mesh = Object.Instantiate(Resources.Load<GameObject>($"Colonists/{model}"), Root);
            var renderers = mesh.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            float scale = 1.76f / Mathf.Max(bounds.size.y, 0.01f);
            Vector3 localFoot = Root.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            mesh.transform.localScale *= scale;
            mesh.transform.localPosition -= localFoot * scale;

            uniform = new Material(shader);
            uniform.SetFloat("_Clothing", 1f);
            uniform.SetColor("_Color", outfit);
            uniform.SetColor("_SkinTint", complexion);
            uniform.SetTexture("_SkinTex", Resources.Load<Texture2D>($"Colonists/{model}Color"));
            eyes = new Material(shader);
            eyes.mainTexture = Resources.Load<Texture2D>("Colonists/Eyes");
            foreach (var renderer in renderers)
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    var original = renderer.sharedMaterials[i];
                    bool eye = original != null && original.name.Contains("Eyes", System.StringComparison.OrdinalIgnoreCase);
                    materials[i] = eye ? eyes : uniform;
                }
                renderer.sharedMaterials = materials;
                renderer.updateWhenOffscreen = true;
            }

            var bones = new Dictionary<string, Transform>(System.StringComparer.OrdinalIgnoreCase);
            foreach (Transform bone in mesh.GetComponentsInChildren<Transform>())
                bones[bone.name] = bone;

            LowerArm(bones, "l");
            LowerArm(bones, "r");
            for (int i = 0; i < thighs.Length; i++)
            {
                string side = i == 0 ? "_l" : "_r";
                thighs[i] = FindBone(bones, "thigh" + side);
                calves[i] = FindBone(bones, "calf" + side);
                arms[i] = FindBone(bones, "upperarm" + side);
                forearms[i] = FindBone(bones, "lowerarm" + side);
            }
            chest = FindBone(bones, "spine_02");
            neck = bones.ContainsKey("head") ? FindBone(bones, "head") : FindBone(bones, "neck_01");
        }

        public void Animate(float footHeight, float speed, float distance, float dt,
            float look = 0f, float turn = 0f, bool speaking = false, float cycleLength = 3.45f,
            bool working = false)
        {
            clock += dt;
            phase = Mathf.Repeat(phase + distance * (2f * Mathf.PI / cycleLength), Mathf.PI * 2f);
            float blend = 1f - Mathf.Exp(-10f * dt);
            strideBlend = Mathf.Lerp(strideBlend, Mathf.Clamp01(speed), blend);
            speechBlend = Mathf.Lerp(speechBlend, speaking ? 1f : 0f, blend);
            workBlend = Mathf.Lerp(workBlend, working ? 1f : 0f, blend);
            headYaw = Mathf.Lerp(headYaw, Mathf.Clamp(look, -42f, 42f), blend);
            turnBank = Mathf.Lerp(turnBank, Mathf.Clamp(turn * -0.022f, -5f, 5f), blend);

            float breath = Mathf.Sin(clock * 2.4f);
            float bob = 0.008f * breath * (1f - strideBlend)
                + (0.5f - 0.5f * Mathf.Cos(phase * 2f)) * strideBlend * 0.042f;
            Root.localPosition = Vector3.up * bob;
            float scale = Root.parent.lossyScale.y;
            uniform.SetFloat("_Bottom", footHeight + bob * scale);
            uniform.SetFloat("_BodyScale", scale);

            chest.Pose(Root, -4.5f * strideBlend + breath * 1.2f,
                Mathf.Sin(phase) * strideBlend * 4f, turnBank);
            neck.Pose(Root, speechBlend * Mathf.Sin(clock * 4.8f) * 2.5f, headYaw);
            for (int i = 0; i < thighs.Length; i++)
            {
                float step = phase + i * Mathf.PI;
                float swing = Mathf.Sin(step) * strideBlend;
                float knee = Mathf.Max(0f, Mathf.Cos(step)) * strideBlend;
                float gesture = i == 1 ? speechBlend * (0.5f + 0.5f * Mathf.Sin(clock * 4.1f)) : 0f;
                float toolMotion = Mathf.Sin(clock * 5.2f + i * 0.8f) * workBlend;
                thighs[i].Pose(Root, swing * 27f);
                calves[i].Pose(Root, -knee * 38f);
                arms[i].Pose(Root, -swing * 17f + gesture * 13f + breath
                    + workBlend * (i == 0 ? -31f : -20f), workBlend * (i == 0 ? -9f : 9f));
                forearms[i].Pose(Root, knee * 10f + gesture * 24f
                    + workBlend * (i == 0 ? -54f : -43f) + toolMotion * (i == 0 ? 8f : -6f));
            }
        }

        private static Bone FindBone(Dictionary<string, Transform> bones, string name) =>
            new Bone(bones.TryGetValue(name, out Transform joint) ? joint : null);

        private readonly struct Bone
        {
            private readonly Transform joint;
            private readonly Quaternion rest;

            internal Bone(Transform joint)
            {
                this.joint = joint;
                rest = joint != null ? joint.localRotation : Quaternion.identity;
            }

            internal void Pose(Transform root, float pitch, float yaw = 0, float roll = 0)
            {
                if (joint == null)
                    return;
                joint.localRotation = rest;
                Quaternion rotation = Quaternion.Euler(pitch, yaw, roll);
                joint.rotation = root.rotation * rotation * Quaternion.Inverse(root.rotation) * joint.rotation;
            }
        }

        public void SetColors(Color outfit, Color complexion)
        {
            uniform.SetColor("_Color", outfit);
            uniform.SetColor("_SkinTint", complexion);
        }

        private void LowerArm(Dictionary<string, Transform> bones, string side)
        {
            if (bones.TryGetValue("upperarm_" + side, out Transform upper) &&
                bones.TryGetValue("lowerarm_" + side, out Transform elbow))
            {
                Vector3 arm = elbow.position - upper.position;
                Vector3 outward = Vector3.Dot(arm, Root.right) < 0 ? -Root.right : Root.right;
                upper.rotation = Quaternion.FromToRotation(arm, (-Root.up + outward * 0.19f).normalized)
                    * upper.rotation;
            }
        }

        public void Dispose()
        {
            Object.Destroy(uniform);
            Object.Destroy(eyes);
            if (Root != null)
                Object.Destroy(Root.gameObject);
        }
    }
}
