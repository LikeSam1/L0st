using System;
using System.IO;
using System.Text;

namespace MekaSim.VoxelSystem
{
    public sealed class VoxelWorldSnapshot
    {
        private readonly VoxelEdit[] _edits;

        public VoxelWorldSnapshot(
            int chunkCountX,
            int chunkCountY,
            int chunkCountZ,
            int seed,
            VoxelEdit[] edits)
        {
            if (edits == null)
            {
                throw new ArgumentNullException(nameof(edits));
            }

            ChunkCountX = chunkCountX;
            ChunkCountY = chunkCountY;
            ChunkCountZ = chunkCountZ;
            Seed = seed;
            _edits = (VoxelEdit[])edits.Clone();
        }

        public int ChunkCountX { get; }
        public int ChunkCountY { get; }
        public int ChunkCountZ { get; }
        public int Seed { get; }

        public VoxelEdit[] CopyEdits()
        {
            return (VoxelEdit[])_edits.Clone();
        }
    }

    public static class VoxelWorldSaveCodec
    {
        private const int Version = 1;
        private const int MaximumChunkCount = 4096;
        private const int MaximumEditCount = 1000000;
        private const int ChecksumLength = sizeof(ulong);
        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("MSVX");

        public static byte[] Serialize(VoxelWorld world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            var edits = world.CopyEdits();
            if (edits.Length > MaximumEditCount)
            {
                throw new InvalidOperationException("The voxel world contains too many edits for this save format.");
            }

            using (var stream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
                {
                    writer.Write(Magic);
                    writer.Write(Version);
                    writer.Write(world.ChunkCountX);
                    writer.Write(world.ChunkCountY);
                    writer.Write(world.ChunkCountZ);
                    writer.Write(world.Seed);
                    writer.Write(edits.Length);
                    for (var index = 0; index < edits.Length; index++)
                    {
                        writer.Write(edits[index].X);
                        writer.Write(edits[index].Y);
                        writer.Write(edits[index].Z);
                        writer.Write(edits[index].BlockId);
                    }
                }

                var data = stream.ToArray();
                var checksum = ComputeChecksum(data, data.Length);
                using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
                {
                    writer.Write(checksum);
                }

                return stream.ToArray();
            }
        }

        public static bool TryDeserialize(byte[] data, out VoxelWorldSnapshot snapshot, out string error)
        {
            snapshot = null;
            error = null;
            if (data == null || data.Length < Magic.Length + sizeof(int) * 5 + sizeof(int) + ChecksumLength)
            {
                error = "The save file is missing or truncated.";
                return false;
            }

            try
            {
                using (var stream = new MemoryStream(data, false))
                using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    var magic = reader.ReadBytes(Magic.Length);
                    if (!BytesEqual(magic, Magic))
                    {
                        error = "The save file has an invalid signature.";
                        return false;
                    }

                    var version = reader.ReadInt32();
                    if (version != Version)
                    {
                        error = $"Unsupported voxel save version {version}.";
                        return false;
                    }

                    var chunkCountX = reader.ReadInt32();
                    var chunkCountY = reader.ReadInt32();
                    var chunkCountZ = reader.ReadInt32();
                    var seed = reader.ReadInt32();
                    var editCount = reader.ReadInt32();
                    var chunkCount = (long)chunkCountX * chunkCountY * chunkCountZ;
                    var worldCellCount = chunkCount * VoxelChunk.BlockCount;
                    if (chunkCountX <= 0 || chunkCountY <= 0 || chunkCountZ <= 0
                        || chunkCount > MaximumChunkCount
                        || editCount < 0 || editCount > MaximumEditCount || editCount > worldCellCount
                        || stream.Length < ChecksumLength
                        || stream.Position > stream.Length - ChecksumLength)
                    {
                        error = "The save file contains invalid world dimensions or edit counts.";
                        return false;
                    }

                    var edits = new VoxelEdit[editCount];
                    var previous = default(VoxelEdit);
                    for (var index = 0; index < edits.Length; index++)
                    {
                        var edit = new VoxelEdit(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadByte());
                        if (edit.X < 0 || edit.X >= chunkCountX * VoxelChunk.EdgeLength
                            || edit.Y < 0 || edit.Y >= chunkCountY * VoxelChunk.EdgeLength
                            || edit.Z < 0 || edit.Z >= chunkCountZ * VoxelChunk.EdgeLength
                            || index > 0 && Compare(previous, edit) >= 0)
                        {
                            error = "The save file contains an out-of-world or duplicate edit.";
                            return false;
                        }

                        edits[index] = edit;
                        previous = edit;
                    }

                    var checksumPosition = stream.Position;
                    if (checksumPosition != stream.Length - ChecksumLength)
                    {
                        error = "The save file contains unexpected trailing data.";
                        return false;
                    }

                    var storedChecksum = reader.ReadUInt64();
                    var actualChecksum = ComputeChecksum(data, (int)checksumPosition);
                    if (storedChecksum != actualChecksum)
                    {
                        error = "The save file checksum does not match.";
                        return false;
                    }

                    snapshot = new VoxelWorldSnapshot(chunkCountX, chunkCountY, chunkCountZ, seed, edits);
                    return true;
                }
            }
            catch (EndOfStreamException)
            {
                error = "The save file is truncated.";
                return false;
            }
            catch (IOException)
            {
                error = "The save file could not be decoded.";
                return false;
            }
        }

        private static bool BytesEqual(byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
            {
                return false;
            }

            for (var index = 0; index < first.Length; index++)
            {
                if (first[index] != second[index])
                {
                    return false;
                }
            }

            return true;
        }

        private static int Compare(VoxelEdit first, VoxelEdit second)
        {
            var compareX = first.X.CompareTo(second.X);
            if (compareX != 0)
            {
                return compareX;
            }

            var compareY = first.Y.CompareTo(second.Y);
            return compareY != 0 ? compareY : first.Z.CompareTo(second.Z);
        }

        private static ulong ComputeChecksum(byte[] data, int length)
        {
            var checksum = FnvOffsetBasis;
            unchecked
            {
                for (var index = 0; index < length; index++)
                {
                    checksum = (checksum ^ data[index]) * FnvPrime;
                }
            }

            return checksum;
        }
    }
}
