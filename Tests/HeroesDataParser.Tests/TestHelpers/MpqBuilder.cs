using System.Buffers.Binary;
using System.Text;

namespace HeroesDataParser.Tests.TestHelpers;

/// <summary>
/// Creates an MPQ file with files that are stored uncompressed, for the kinds of files that the MPQs of the game don't have.
/// </summary>
internal static class MpqBuilder
{
    public const uint Exists = 0x80000000;
    public const uint SingleUnit = 0x01000000;
    public const uint Encrypted = 0x00010000;

    private const int HeaderSize = 32;
    private const int HashTableSize = 16;

    private static readonly uint[] _stormBuffer = CreateStormBuffer();

    /// <summary>
    /// Creates the MPQ file. A file that is not listed is left out of the MPQ's list of file names, so its name is not known when it is read.
    /// </summary>
    /// <param name="path">The path of the MPQ file to create.</param>
    /// <param name="files">The files in the MPQ. There is room for up to 15.</param>
    public static void Create(string path, params (string Name, string Content, uint Flags, bool IsListed)[] files)
    {
        string listfile = string.Join("\r\n", files.Where(file => file.IsListed).Select(file => file.Name));

        List<(string Name, string Content, uint Flags, bool IsListed)> allFiles = [.. files, ("(listfile)", listfile, Exists | SingleUnit, false)];

        using MemoryStream data = new();
        uint[] hashTable = new uint[HashTableSize * 4];
        uint[] blockTable = new uint[allFiles.Count * 4];

        Array.Fill(hashTable, uint.MaxValue);

        for (int i = 0; i < allFiles.Count; i++)
        {
            byte[] content = Encoding.UTF8.GetBytes(allFiles[i].Content);

            blockTable[i * 4] = (uint)(HeaderSize + data.Position);
            blockTable[(i * 4) + 1] = (uint)content.Length;
            blockTable[(i * 4) + 2] = (uint)content.Length;
            blockTable[(i * 4) + 3] = allFiles[i].Flags;

            data.Write(content);

            uint slot = HashString(allFiles[i].Name, 0) % HashTableSize;

            while (hashTable[(slot * 4) + 3] != uint.MaxValue)
                slot = (slot + 1) % HashTableSize;

            hashTable[slot * 4] = HashString(allFiles[i].Name, 0x100);
            hashTable[(slot * 4) + 1] = HashString(allFiles[i].Name, 0x200);
            hashTable[(slot * 4) + 2] = 0;
            hashTable[(slot * 4) + 3] = (uint)i;
        }

        uint hashTablePosition = (uint)(HeaderSize + data.Length);
        uint blockTablePosition = hashTablePosition + (HashTableSize * 16);

        using BinaryWriter writer = new(File.Create(path));

        writer.Write(0x1a51504d);
        writer.Write(HeaderSize);
        writer.Write((uint)(blockTablePosition + (blockTable.Length * 4)));
        writer.Write((ushort)0);
        writer.Write((ushort)3);
        writer.Write(hashTablePosition);
        writer.Write(blockTablePosition);
        writer.Write(HashTableSize);
        writer.Write(allFiles.Count);
        writer.Write(data.ToArray());
        writer.Write(EncryptTable(hashTable, "(hash table)"));
        writer.Write(EncryptTable(blockTable, "(block table)"));
    }

    private static uint HashString(string input, int offset)
    {
        uint seed1 = 0x7fed7fed;
        uint seed2 = 0xeeeeeeee;

        foreach (char c in input.ToUpperInvariant())
        {
            seed1 = _stormBuffer[offset + c] ^ (seed1 + seed2);
            seed2 = c + seed1 + seed2 + (seed2 << 5) + 3;
        }

        return seed1;
    }

    private static byte[] EncryptTable(uint[] table, string key)
    {
        byte[] result = new byte[table.Length * 4];
        uint seed1 = HashString(key, 0x300);
        uint seed2 = 0xeeeeeeee;

        for (int i = 0; i < table.Length; i++)
        {
            seed2 += _stormBuffer[0x400 + (seed1 & 0xff)];
            BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(i * 4), table[i] ^ (seed1 + seed2));

            seed1 = ((~seed1 << 21) + 0x11111111) | (seed1 >> 11);
            seed2 = table[i] + seed2 + (seed2 << 5) + 3;
        }

        return result;
    }

    private static uint[] CreateStormBuffer()
    {
        uint seed = 0x100001;
        uint[] result = new uint[0x500];

        for (uint i = 0; i < 0x100; i++)
        {
            for (uint index = i; index < 0x500; index += 0x100)
            {
                seed = ((seed * 125) + 3) % 0x2aaaab;
                uint high = (seed & 0xffff) << 16;
                seed = ((seed * 125) + 3) % 0x2aaaab;

                result[index] = high | (seed & 0xffff);
            }
        }

        return result;
    }
}
