using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class NewEdenRiverReflection : MonoBehaviour
    {
        private static readonly int ReflectionTexture = Shader.PropertyToID("_RiverReflection");
        private static readonly int ReflectionEnabled = Shader.PropertyToID("_ReflectValley");
        private MaterialPropertyBlock properties;
        private Vector3 normal;
        private Camera source;
        private Camera reflected;
        private Renderer water;
        private RenderTexture target;
        private Vector3 plane;
        private Vector3 lastPosition;
        private Quaternion lastRotation;
        private float refreshAfter;
        private bool hasReflection;

        internal void Initialize(Camera camera, Renderer renderer, Vector3 surfacePoint, float grade)
        {
            source = camera;
            water = renderer;
            plane = surfacePoint;
            normal = new Vector3(0, 1, -grade).normalized;
            properties = new MaterialPropertyBlock();
            Camera.onPreCull += BeforeCull;
        }

        private void BeforeCull(Camera camera)
        {
            if (camera != source || !isActiveAndEnabled)
                return;
            Vector3 eye = camera.transform.position;
            if (eye.x < 14 || eye.x > 86 || eye.z < -85 || eye.z > 180 || eye.y < plane.y)
            {
                if (hasReflection)
                    SetReflection(false);
                return;
            }

            Quaternion rotation = camera.transform.rotation;
            bool viewpointChanged = Vector3.Distance(lastPosition, eye) > 3
                || Quaternion.Angle(lastRotation, rotation) > 12;
            if (hasReflection && !viewpointChanged && Time.unscaledTime < refreshAfter)
                return;

            if (reflected == null)
            {
                var rig = new GameObject("River reflection camera");
                rig.transform.SetParent(transform, false);
                reflected = rig.AddComponent<Camera>();
                reflected.enabled = false;
                target = new RenderTexture(448, 252, 16, RenderTextureFormat.ARGB32)
                {
                    name = "New Eden water reflection",
                    filterMode = FilterMode.Bilinear
                };
            }

            Matrix4x4 mirror = PlaneReflection(plane, normal);
            reflected.CopyFrom(camera);
            reflected.enabled = false;
            reflected.targetTexture = target;
            reflected.allowMSAA = false;
            reflected.allowHDR = false;
            reflected.useOcclusionCulling = false;
            reflected.transform.SetPositionAndRotation(mirror.MultiplyPoint(eye),
                Quaternion.LookRotation(mirror.MultiplyVector(camera.transform.forward), Vector3.up));
            Skybox sourceSky = camera.GetComponent<Skybox>();
            if (sourceSky != null && sourceSky.enabled)
            {
                if (!reflected.TryGetComponent(out Skybox reflectedSky))
                    reflectedSky = reflected.gameObject.AddComponent<Skybox>();
                reflectedSky.material = sourceSky.material;
            }
            reflected.worldToCameraMatrix = camera.worldToCameraMatrix * mirror;
            Vector3 clipPoint = reflected.worldToCameraMatrix.MultiplyPoint(plane + normal * .035f);
            Vector3 clipNormal = reflected.worldToCameraMatrix.MultiplyVector(normal).normalized;
            var clipPlane = new Vector4(clipNormal.x, clipNormal.y, clipNormal.z, -Vector3.Dot(clipNormal, clipPoint));
            reflected.projectionMatrix = camera.CalculateObliqueMatrix(clipPlane);
            reflected.cullingMatrix = reflected.projectionMatrix * reflected.worldToCameraMatrix;
            bool previousCull = GL.invertCulling;
            try
            {
                GL.invertCulling = !previousCull;
                water.forceRenderingOff = true;
                reflected.Render();
            }
            finally
            {
                water.forceRenderingOff = false;
                GL.invertCulling = previousCull;
            }
            SetReflection(true);
            refreshAfter = Time.unscaledTime + .12f;
            lastPosition = eye;
            lastRotation = rotation;
        }

        private static Matrix4x4 PlaneReflection(Vector3 point, Vector3 n)
        {
            float offset = -Vector3.Dot(n, point);
            var matrix = Matrix4x4.identity;
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                    matrix[row, column] -= 2 * n[row] * n[column];
                matrix[row, 3] = -2 * n[row] * offset;
            }
            return matrix;
        }

        private void SetReflection(bool enabled)
        {
            hasReflection = enabled;
            water.GetPropertyBlock(properties);
            if (enabled)
                properties.SetTexture(ReflectionTexture, target);
            properties.SetFloat(ReflectionEnabled, enabled ? 1f : 0f);
            water.SetPropertyBlock(properties);
        }

        private void OnDestroy()
        {
            Camera.onPreCull -= BeforeCull;
            if (target != null)
            {
                target.Release();
                Destroy(target);
            }
        }
    }
}
