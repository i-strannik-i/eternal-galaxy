using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    internal sealed class KernVisual : MonoBehaviour
    {
        private Material[] finishes;

        internal static Transform Create(Transform parent, Vector3 position, float length, bool survey = false)
        {
            var prefab = Resources.Load<GameObject>("Ships/Kern/Kern");
            if (prefab == null)
                throw new InvalidOperationException("The authored Kern FBX is missing from Resources.");
            var carrier = new GameObject("Керн · INDUSTRIAL_KERN");
            carrier.transform.SetParent(parent, false);
            carrier.transform.localPosition = position;
            Transform model = Instantiate(prefab, carrier.transform, false).transform;
            model.localRotation = Quaternion.Euler(0, 90, 0);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            model.localPosition -= carrier.transform.InverseTransformPoint(bounds.center);
            carrier.transform.localScale = Vector3.one * (length / Mathf.Max(bounds.size.x, bounds.size.z, .001f));

            var visual = carrier.AddComponent<KernVisual>();
            Shader materialShader = Resources.Load<Shader>("Colony/ColonySurface");
            visual.finishes = new[]
            {
                Finish(materialShader, new Color(.76f,.83f,.88f), .34f, 0f, survey),
                Finish(materialShader, new Color(.035f, .29f, .40f), .87f, .09f, survey),
                Finish(materialShader, new Color(.16f, .70f, 1f), .28f, .92f, survey),
                Finish(materialShader, new Color(1f, .58f, .16f), .23f, .72f, survey),
                Finish(materialShader, new Color(.32f, .40f, .46f), .67f, 0f, survey),
                Finish(materialShader, new Color(.055f, .074f, .089f), .40f, 0f, survey),
                Finish(materialShader, new Color(.58f, .63f, .64f), .48f, 0f, survey)
            };
            Texture2D livery = Resources.Load<Texture2D>("Ships/Kern/KernLivery");
            if (livery == null)
                throw new InvalidOperationException("The Kern livery must import into Resources as Texture2D.");
            visual.finishes[0].SetTexture("_MainTex", livery);
            foreach (MeshRenderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i] != null ? materials[i].name : "";
                    int index = name switch
                    {
                        _ when name.Contains("glazing") => 1,
                        _ when name.Contains("emitter") => 2,
                        _ when name.Contains("status") => 3,
                        _ when name.Contains("alloy hardware") => 4,
                        _ when name.Contains("graphite hardware") => 5,
                        _ when name.Contains("ceramic armor") => 6,
                        _ => 0
                    };
                    materials[i] = visual.finishes[index];
                }
                renderer.sharedMaterials = materials;
                var paint = new MaterialPropertyBlock();
                paint.SetTexture("_MainTex", livery);
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] == visual.finishes[0])
                        renderer.SetPropertyBlock(paint, i);
                renderer.shadowCastingMode = survey ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            return carrier.transform;
        }

        private static Material Finish(Shader shader, Color color, float gloss, float glow, bool survey)
        {
            var material = new Material(shader) { color = color };
            material.SetFloat("_Gloss", gloss);
            material.SetFloat("_Glow", glow);
            material.SetFloat("_SurveyLight", survey ? 1 : 0);
            return material;
        }

        private void OnDestroy()
        {
            if (finishes == null)
                return;
            foreach (Material finish in finishes)
                Destroy(finish);
        }
    }
}
