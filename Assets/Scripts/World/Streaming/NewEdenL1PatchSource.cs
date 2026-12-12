using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace EternalGalaxy.World.Streaming
{
    internal static class NewEdenL1Catalog
    {
        internal const int West = 66, South = 45, Degrees = 4;
        internal const int PatchDegrees = Degrees / 2;
        internal const string SourceSha = "fd4890c361f352dd8bdce92b8032db7484ff7ac9422e5b809c1b44e8c0dd281e";
        internal const string RelativeFile = "docs/reports/NEW_EDEN_L1_REGIONAL_STREAMING_PILOT_1_0/test-window.bytes";
        internal const string PlayerFile = "NewEdenL1TestWindow.bytes";
        internal static RectInt Cells => new RectInt(West + 180, South + 90, Degrees, Degrees);
        internal static string DataPath => Application.isEditor
            ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, RelativeFile)
            : Path.Combine(Application.dataPath, PlayerFile);
    }

    // One bounded, immutable float32 snapshot. Cancellation also applies when the file is in OS cache.
    internal sealed class NewEdenL1PatchSource
    {
        private const int Magic = 0x314C454E; // NEL1 in little-endian order
        internal const int Samples = (NewEdenL1Catalog.Degrees + 1) * (NewEdenL1Catalog.Degrees + 1);
        internal const int ResidentBytes = Samples * 24;
        internal const int FileBytes = ResidentBytes + 4 * sizeof(int) + 32;
        internal readonly Vector3[] Positions;
        internal readonly Vector3[] Normals;

        internal NewEdenL1PatchSource(Vector3[] positions, Vector3[] normals)
        {
            Positions = positions;
            Normals = normals;
        }

        internal static async Task<NewEdenL1PatchSource> ReadAsync(string path, CancellationToken token)
        {
            var bytes = new byte[FileBytes];
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                       FileBytes, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                if (stream.Length != FileBytes)
                    throw new InvalidDataException("Unexpected New Eden L1 snapshot size.");
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int read = await stream.ReadAsync(bytes, offset, bytes.Length - offset, token)
                        .ConfigureAwait(false);
                    if (read == 0)
                        throw new EndOfStreamException(path);
                    offset += read;
                }
            }

            token.ThrowIfCancellationRequested();
            using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
            {
                if (reader.ReadInt32() != Magic || reader.ReadInt32() != NewEdenL1Catalog.West
                    || reader.ReadInt32() != NewEdenL1Catalog.South || reader.ReadInt32() != NewEdenL1Catalog.Degrees
                    || BitConverter.ToString(reader.ReadBytes(32)).Replace("-", "").ToLowerInvariant() != NewEdenL1Catalog.SourceSha)
                    throw new InvalidDataException("New Eden L1 snapshot does not match the catalog.");
                var positions = new Vector3[Samples];
                var normals = new Vector3[Samples];
                for (int i = 0; i < Samples; i++)
                {
                    positions[i] = ReadVector(reader);
                    normals[i] = ReadVector(reader);
                    if (!(positions[i].sqrMagnitude > 1f && positions[i].sqrMagnitude < 11000f
                        && normals[i].sqrMagnitude > 0.99f && normals[i].sqrMagnitude < 1.01f
                        && Vector3.Dot(positions[i], normals[i]) > 0))
                        throw new InvalidDataException("Invalid New Eden L1 position or normal.");
                }
                return new NewEdenL1PatchSource(positions, normals);
            }
        }

        internal void Write(string path)
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(Magic);
                writer.Write(NewEdenL1Catalog.West);
                writer.Write(NewEdenL1Catalog.South);
                writer.Write(NewEdenL1Catalog.Degrees);
                for (int i = 0; i < 64; i += 2)
                    writer.Write(Convert.ToByte(NewEdenL1Catalog.SourceSha.Substring(i, 2), 16));
                for (int i = 0; i < Samples; i++)
                {
                    WriteVector(writer, Positions[i]);
                    WriteVector(writer, Normals[i]);
                }
            }
        }

        private static Vector3 ReadVector(BinaryReader reader) =>
            new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        private static void WriteVector(BinaryWriter writer, Vector3 v)
        {
            writer.Write(v.x);
            writer.Write(v.y);
            writer.Write(v.z);
        }
    }

    internal sealed class NewEdenL1PreparedPatch
    {
        internal const int Side = 65;
        internal const int VertexCount = Side * Side;
        internal const int IndexCount = (Side - 1) * (Side - 1) * 6;
        internal const int PayloadBytes = VertexCount * 48 + IndexCount * sizeof(int);
        internal readonly Vector3[] Positions;
        internal readonly Vector3[] Normals;
        internal readonly Vector3[] TargetPositions;
        internal readonly Vector3[] TargetNormals;
        internal readonly int[] Indices;
        internal int UsedIndices { get; private set; }

        internal NewEdenL1PreparedPatch(int side, bool detailed)
        {
            Positions = new Vector3[side * side];
            Normals = new Vector3[side * side];
            Indices = new int[(side - 1) * (side - 1) * 6];
            if (detailed)
            {
                TargetPositions = new Vector3[side * side];
                TargetNormals = new Vector3[side * side];
            }
        }

        internal static NewEdenL1PreparedPatch Build(NewEdenL1PatchSource source, int patch,
            bool detailed, bool synthetic, CancellationToken token)
        {
            int degrees = NewEdenL1Catalog.PatchDegrees;
            int side = detailed ? Side : degrees + 1;
            int offsetX = patch % 2 * degrees;
            int offsetY = patch / 2 * degrees;
            var result = new NewEdenL1PreparedPatch(side, detailed);
            int next = 0;

            for (int y = 0; y < side; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = 0; x < side; x++)
                {
                    int i = y * side + x;
                    float u = (float)x / (side - 1);
                    float v = (float)y / (side - 1);
                    float gridX = offsetX + u * degrees;
                    float gridY = offsetY + v * degrees;
                    var position = Sample(source.Positions, gridX, gridY);
                    var normal = Sample(source.Normals, gridX, gridY);
                    result.Positions[i] = position;
                    result.Normals[i] = normal;
                    if (detailed)
                    {
                        bool interior = x != 0 && y != 0 && x != side - 1 && y != side - 1;
                        result.TargetPositions[i] = synthetic && interior
                            ? Displaced(source, gridX, gridY, offsetX, offsetY, position) : position;
                        result.TargetNormals[i] = synthetic && interior
                            ? SyntheticNormal(source, gridX, gridY, offsetX, offsetY, normal) : normal;
                    }

                    if (x + 1 < side && y + 1 < side)
                    {
                        int sw = BorderIndex(x, y);
                        int nw = BorderIndex(x, y + 1);
                        int ne = BorderIndex(x + 1, y + 1);
                        int se = BorderIndex(x + 1, y);
                        AddTriangle(sw, nw, ne);
                        AddTriangle(sw, ne, se);
                    }
                }
            }
            result.UsedIndices = next;
            return result;

            // Both levels use the same three referenced vertices along each patch edge.
            // Collapse intermediate boundary indices to the nearest DEM corner on that edge.
            int BorderIndex(int x, int y)
            {
                int last = side - 1;
                int step = last / degrees;
                if (y == 0 || y == last)
                    x = (x + step / 2) / step * step;
                if (x == 0 || x == last)
                    y = (y + step / 2) / step * step;
                return y * side + x;
            }

            void AddTriangle(int a, int b, int c)
            {
                if (a == b || b == c || c == a)
                    return;
                result.Indices[next++] = a;
                result.Indices[next++] = b;
                result.Indices[next++] = c;
            }
        }

        // Match the triangles and cell diagonals of Macro Terrain exactly, including their edges.
        internal static Vector3 Sample(Vector3[] values, float x, float y)
        {
            int degreeCount = NewEdenL1Catalog.Degrees;
            int column = Math.Min((int)x, degreeCount - 1);
            int row = Math.Min((int)y, degreeCount - 1);
            float u = x - column;
            float v = y - row;
            int stride = degreeCount + 1;
            int sw = row * stride + column;
            return (1f - Math.Max(u, v)) * values[sw] + Math.Min(u, v) * values[sw + stride + 1]
                + (v > u ? (v - u) * values[sw + stride] : (u - v) * values[sw + 1]);
        }

        private static Vector3 Displaced(NewEdenL1PatchSource source, float x, float y,
            int west, int south, Vector3 position)
        {
            float u = (x - west) / NewEdenL1Catalog.PatchDegrees;
            float v = (y - south) / NewEdenL1Catalog.PatchDegrees;
            float sx = Mathf.Sin(Mathf.PI * u);
            float sy = Mathf.Sin(Mathf.PI * v);
            // Zero displacement and derivative on every patch edge. Units are diagnostic only.
            float elevation = 0.18f * sx * sx * sy * sy * Mathf.Sin(15f * u + 11f * v);
            return position + Sample(source.Normals, x, y).normalized * elevation;
        }

        private static Vector3 SyntheticNormal(NewEdenL1PatchSource source, float x, float y,
            int west, int south, Vector3 macroNormal)
        {
            const float step = 1f / 128f;
            Vector3 left = Sample(source.Positions, x - step, y);
            Vector3 right = Sample(source.Positions, x + step, y);
            Vector3 down = Sample(source.Positions, x, y - step);
            Vector3 up = Sample(source.Positions, x, y + step);
            var baseline = Vector3.Cross(up - down, right - left).normalized;
            var perturbed = Vector3.Cross(
                Displaced(source, x, y + step, west, south, up) - Displaced(source, x, y - step, west, south, down),
                Displaced(source, x + step, y, west, south, right) - Displaced(source, x - step, y, west, south, left)
            ).normalized;
            return macroNormal + perturbed - baseline;
        }
    }
}
