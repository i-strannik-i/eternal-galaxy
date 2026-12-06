using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class ColonistAppearance
    {
        private readonly Material uniform;
        private readonly Material eyes;
        private readonly Transform[] legs = new Transform[2];
        private readonly Quaternion[] rest = new Quaternion[2];

        public Transform Root { get; }

        public ColonistAppearance(Transform parent, bool female, Color outfit, Color complexion, Shader shader)
        {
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

            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in mesh.GetComponentsInChildren<Transform>())
                bones[bone.name] = bone;

            LowerArm(bones, "l");
            LowerArm(bones, "r");
            for (int i = 0; i < legs.Length; i++)
            {
                if (bones.TryGetValue(i == 0 ? "thigh_l" : "thigh_r", out legs[i]))
                    rest[i] = legs[i].localRotation;
            }
        }

        public void UpdatePose(float footHeight, float stride)
        {
            uniform.SetFloat("_Bottom", footHeight);
            for (int i = 0; i < legs.Length; i++)
            {
                Transform leg = legs[i];
                if (leg == null)
                    continue;
                leg.localRotation = rest[i];
                leg.Rotate(Root.right, (i == 0 ? stride : -stride), Space.World);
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
            Object.Destroy(Root.gameObject);
        }
    }
}
