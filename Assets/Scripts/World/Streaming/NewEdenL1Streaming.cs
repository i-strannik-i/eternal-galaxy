using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Streaming
{
    internal sealed class NewEdenL1Streaming : IDisposable
    {
        internal const int TileCount = 4;
        private const float MorphSeconds = 0.45f;
        private static readonly int MorphId = Shader.PropertyToID("_Morph");

        private readonly Transform root;
        private readonly Material material;
        private readonly string sourcePath;
        private readonly NewEdenL1PatchSource fallback;
        private readonly Tile[] parents = new Tile[TileCount];
        private readonly Tile[] children = new Tile[TileCount];
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private NewEdenL1PatchSource cache;
        private NewEdenL1PreparedPatch[] staged;
        private CancellationTokenSource cancellation;
        private Task<PreparedBatch> job;
        private int desiredCount;
        private int currentCount;
        private int revision;
        private int jobRevision;
        private int failedRevision = -1;
        private bool synthetic;
        private bool replacing;
        private float morph;

        internal int ActiveCount => currentCount;
        internal int DesiredCount => desiredCount;
        internal int Pending => job != null ? jobCount : staged != null ? desiredCount - uploaded : 0;
        internal int ParentCount => TileCount - currentCount;
        internal float Morph => morph;
        internal bool Synthetic => synthetic;
        internal int Cancelled { get; private set; }
        internal int Stale { get; private set; }
        internal int Publications { get; private set; }
        internal string LastRead { get; private set; } = "none";
        internal string Error { get; private set; }
        internal double LoadMs { get; private set; }
        internal double PrepareMs { get; private set; }
        internal double MaxPatchMs { get; private set; }
        internal double MaxUploadMs { get; private set; }
        internal double ActivationMs { get; private set; }
        internal double ReleaseMs { get; private set; }
        internal int CachedBytes => cache == null ? 0 : NewEdenL1PatchSource.ResidentBytes;
        internal int SnapshotBytes => NewEdenL1PatchSource.ResidentBytes + CachedBytes;
        internal int StagingCapacity => Pending * NewEdenL1PreparedPatch.PayloadBytes
            + (job != null && cache == null ? NewEdenL1PatchSource.FileBytes : 0);

        private int uploaded;
        private int jobCount;

        private sealed class Tile
        {
            internal GameObject Object;
            internal Mesh Mesh;
            internal MeshRenderer Renderer;
        }

        private sealed class PreparedBatch
        {
            internal NewEdenL1PatchSource Source;
            internal NewEdenL1PreparedPatch[] Tiles;
            internal bool Cold;
            internal double ReadMs;
            internal double PrepareMs;
            internal double MaxPatchMs;
        }

        internal NewEdenL1Streaming(Transform root, Material material, string sourcePath, NewEdenL1PatchSource fallback)
        {
            this.root = root;
            this.material = material;
            this.sourcePath = sourcePath;
            this.fallback = fallback;
            for (int i = 0; i < TileCount; i++)
            {
                parents[i] = Upload(NewEdenL1PreparedPatch.Build(fallback, i, false, false, CancellationToken.None),
                    $"L0 parent {i + 1}", false);
                parents[i].Object.SetActive(true);
            }
        }

        internal void Request(int count, bool useSynthetic, bool dropCache = false)
        {
            if (count != 0 && count != 1 && count != 2 && count != TileCount)
                throw new ArgumentOutOfRangeException(nameof(count));

            if (!dropCache && desiredCount == count && synthetic == useSynthetic && failedRevision != revision)
                return;

            desiredCount = count;
            synthetic = useSynthetic;
            revision++;
            Error = null;
            replacing = true;
            if (dropCache)
                cache = null;
            if (job != null && !cancellation.IsCancellationRequested)
            {
                cancellation.Cancel();
                Cancelled++;
            }
            if (staged != null)
                ReleaseChildren();
            // Start immediately if the previous frame is fully covered by parents.
            if (job == null && currentCount == 0 && desiredCount != 0)
                StartJob();
        }

        internal void Tick(float seconds)
        {
            CompleteJob();
            if (replacing && currentCount > 0)
            {
                SetMorph(Mathf.MoveTowards(morph, 0, seconds / MorphSeconds));
                if (morph > 0)
                    return;
                ReleaseChildren();
            }
            if (staged != null)
            {
                UploadNext();
                return;
            }
            if (replacing && job == null && desiredCount > 0 && failedRevision != revision)
                StartJob();
            if (!replacing && currentCount > 0 && morph < 1)
                SetMorph(Mathf.MoveTowards(morph, 1, seconds / MorphSeconds));
        }

        private void StartJob()
        {
            jobRevision = revision;
            jobCount = desiredCount;
            int count = jobCount;
            bool detail = synthetic;
            var cachedSource = cache;
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            MaxUploadMs = ActivationMs = 0;
            job = Task.Run(async () =>
            {
                var timer = Stopwatch.StartNew();
                var source = cachedSource ?? await NewEdenL1PatchSource.ReadAsync(sourcePath, token).ConfigureAwait(false);
                // The offline snapshot and the live L0 geometry must come from the same DEM and projection.
                for (int i = 0; i < NewEdenL1PatchSource.Samples; i++)
                    if (!source.Positions[i].Equals(fallback.Positions[i])
                        || !source.Normals[i].Equals(fallback.Normals[i]))
                        throw new InvalidDataException("Local snapshot does not match the live L0 surface.");

                var result = new PreparedBatch
                {
                    Source = source,
                    Cold = cachedSource == null,
                    ReadMs = cachedSource == null ? timer.Elapsed.TotalMilliseconds : 0,
                    Tiles = new NewEdenL1PreparedPatch[count]
                };
                timer.Restart();
                for (int tile = 0; tile < count; tile++)
                {
                    double start = timer.Elapsed.TotalMilliseconds;
                    result.Tiles[tile] = NewEdenL1PreparedPatch.Build(source, tile, true, detail, token);
                    result.MaxPatchMs = Math.Max(result.MaxPatchMs, timer.Elapsed.TotalMilliseconds - start);
                }
                token.ThrowIfCancellationRequested();
                result.PrepareMs = timer.Elapsed.TotalMilliseconds;
                return result;
            }, token);
        }

        private void CompleteJob()
        {
            if (job == null || !job.IsCompleted)
                return;

            var complete = job;
            job = null;
            cancellation.Dispose();
            cancellation = null;
            if (jobRevision != revision)
            {
                _ = complete.Exception;
                Stale++;
                return;
            }
            try
            {
                var result = complete.GetAwaiter().GetResult();
                cache = result.Source;
                staged = result.Tiles;
                LastRead = result.Cold ? "local file" : "warm cache";
                LoadMs = result.ReadMs;
                PrepareMs = result.PrepareMs;
                MaxPatchMs = result.MaxPatchMs;
            }
            catch (Exception exception)
            {
                failedRevision = revision;
                Error = exception.GetBaseException().Message;
                UnityEngine.Debug.LogWarning("[New Eden L1] Keeping L0 fallback: " + Error);
            }
        }

        private void UploadNext()
        {
            var timer = Stopwatch.StartNew();
            try
            {
                children[uploaded] = Upload(staged[uploaded], $"L1 child {uploaded + 1}", true);
                staged[uploaded++] = null;
                MaxUploadMs = Math.Max(MaxUploadMs, timer.Elapsed.TotalMilliseconds);
                if (uploaded != desiredCount)
                    return;
            }
            catch (Exception exception)
            {
                ReleaseChildren();
                failedRevision = revision;
                Error = exception.GetBaseException().Message;
                UnityEngine.Debug.LogWarning("[New Eden L1] Keeping L0 fallback: " + Error);
                return;
            }

            // All selected children are ready and still inactive. Swap at base geometry in one frame.
            timer.Restart();
            staged = null;
            currentCount = uploaded;
            SetMorph(0);
            for (int i = 0; i < currentCount; i++)
            {
                children[i].Object.SetActive(true);
                parents[i].Object.SetActive(false);
            }
            ActivationMs = timer.Elapsed.TotalMilliseconds;
            replacing = false;
            Publications++;
        }

        private Tile Upload(NewEdenL1PreparedPatch data, string name, bool child)
        {
            var tile = new Tile { Mesh = new Mesh { name = name } };
            try
            {
                tile.Mesh.vertices = data.Positions;
                tile.Mesh.normals = data.Normals;
                if (child)
                {
                    tile.Mesh.SetUVs(1, data.TargetPositions);
                    tile.Mesh.SetUVs(2, data.TargetNormals);
                }
                tile.Mesh.SetTriangles(data.Indices, 0, data.UsedIndices, 0);
                if (child)
                {
                    var bounds = tile.Mesh.bounds;
                    bounds.Expand(0.4f);
                    tile.Mesh.bounds = bounds;
                }
                tile.Mesh.UploadMeshData(true);
                tile.Object = new GameObject(name);
                tile.Object.SetActive(false);
                tile.Object.transform.SetParent(root, false);
                tile.Object.AddComponent<MeshFilter>().sharedMesh = tile.Mesh;
                tile.Renderer = tile.Object.AddComponent<MeshRenderer>();
                tile.Renderer.sharedMaterial = material;
                return tile;
            }
            catch
            {
                DestroyTile(tile);
                throw;
            }
        }

        private void SetMorph(float value)
        {
            morph = value;
            properties.SetFloat(MorphId, Mathf.SmoothStep(0, 1, value));
            for (int i = 0; i < currentCount; i++)
                children[i].Renderer.SetPropertyBlock(properties);
        }

        private void ReleaseChildren()
        {
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < TileCount; i++)
            {
                if (parents[i]?.Object != null)
                    parents[i].Object.SetActive(true);
                DestroyTile(children[i]);
                children[i] = null;
            }
            uploaded = currentCount = 0;
            morph = 0;
            staged = null;
            ReleaseMs = timer.Elapsed.TotalMilliseconds;
        }

        private static void DestroyTile(Tile tile)
        {
            if (tile == null)
                return;
            if (tile.Object != null)
            {
                tile.Object.SetActive(false);
                Object.Destroy(tile.Object);
            }
            Object.Destroy(tile.Mesh);
        }

        public void Dispose()
        {
            if (job != null)
            {
                cancellation.Cancel();
                var tokenSource = cancellation;
                _ = job.ContinueWith(task =>
                {
                    _ = task.Exception;
                    tokenSource.Dispose();
                }, TaskScheduler.Default);
            }
            ReleaseChildren();
            foreach (var tile in parents)
                DestroyTile(tile);
            cache = null;
        }
    }
}
