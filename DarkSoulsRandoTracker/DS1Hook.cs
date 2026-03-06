using PropertyHook;
using System;
using System.Collections.Generic;

namespace DSItemTracker
{
    public class DS1Hook : PHook
    {
        private const int BONFIRE_WARP_FLAG_ID = 706;

        private PHPointer InventoryData;
        private PHPointer EventFlags;

        public DS1Hook() : base(p => p.MainWindowTitle == "DARK SOULS" || p.MainWindowTitle == "DARK SOULS™: REMASTERED", 5000)
        {
            InventoryData = null;
            EventFlags = null;

            OnHooked += DS1Hook_OnHooked;
            OnUnhooked += DS1Hook_OnUnhooked;
        }

        private void DS1Hook_OnHooked(object sender, PHEventArgs e)
        {
            if (Is64Bit)
            {
                InventoryData = RegisterPointer("48 8B 05 ? ? ? ? 48 85 C0 ? ? F3 0F 58 80 AC 00 00 00", 3, true, 0, 0x10, 0x3B8);
                EventFlags = RegisterPointer("48 8B 0D ? ? ? ? 99 33 C2 45 33 C0 2B C2 8D 50 F6", 3, true, 0, 0);
                RescanAOB();
            }
            else
            {
                InventoryData = RegisterPointer("A1 ? ? ? ? 53 55 8B 6C 24 10 56 8B 70 08 32 DB 85 F6", 1, false, 0, 8, 0x2DC);
                RescanAOB();
            }
        }

        private void DS1Hook_OnUnhooked(object sender, PHEventArgs e)
        {
            InventoryData = UnregisterPointer(InventoryData);
        }

        public InventoryItem[] GetInventoryItems()
        {
            if (InventoryData == null)
            {
                return new InventoryItem[0];
            }
            else
            {
                var result = new InventoryItem[2048];
                byte[] bytes = InventoryData.ReadBytes(0, 2048 * 0x1C);
                for (int i = 0; i < 2048; i++)
                {
                    result[i] = new InventoryItem(bytes, i * 0x1C);
                }
                return result;
            }
        }

        public bool IsWarpEnabled()
        {
            if (EventFlags == null)
            {
                return false;
            }

            return EventFlagReader.Read(EventFlags, BONFIRE_WARP_FLAG_ID);
        }
    }

    public struct InventoryItem
    {
        public int Category { get; }

        public int ID { get; }

        public int Quantity { get; }

        public int Unk0C { get; }

        public int Unk10 { get; }

        public int Durability { get; }

        public int Unk18 { get; }

        public InventoryItem(byte[] bytes, int index)
        {
            Category = BitConverter.ToInt32(bytes, index + 0x00) >> 28;
            ID = BitConverter.ToInt32(bytes, index + 0x04);
            Quantity = BitConverter.ToInt32(bytes, index + 0x08);
            Unk0C = BitConverter.ToInt32(bytes, index + 0x0C);
            Unk10 = BitConverter.ToInt32(bytes, index + 0x10);
            Durability = BitConverter.ToInt32(bytes, index + 0x14);
            Unk18 = BitConverter.ToInt32(bytes, index + 0x18);
        }
    }

    public static class EventFlagReader
    {
        private static Dictionary<string, int> EVENT_FLAG_GROUPS = new Dictionary<string, int>()
        {
            {"0", 0x00000},
            {"1", 0x00500},
            {"5", 0x05F00},
            {"6", 0x0B900},
            {"7", 0x11300},
        };

        private static Dictionary<string, int> EVENT_FLAG_AREAS = new Dictionary<string, int>()
        {
            {"000", 00},
            {"100", 01},
            {"101", 02},
            {"102", 03},
            {"110", 04},
            {"120", 05},
            {"121", 06},
            {"130", 07},
            {"131", 08},
            {"132", 09},
            {"140", 10},
            {"141", 11},
            {"150", 12},
            {"151", 13},
            {"160", 14},
            {"170", 15},
            {"180", 16},
            {"181", 17},
        };

        private static int GetEventFlagOffset(int ID, out uint mask)
        {
            string idString = ID.ToString("D8");
            if (idString.Length == 8)
            {
                string group = idString.Substring(0, 1);
                string area = idString.Substring(1, 3);
                int section = Int32.Parse(idString.Substring(4, 1));
                int number = Int32.Parse(idString.Substring(5, 3));

                if (EVENT_FLAG_GROUPS.ContainsKey(group) && EVENT_FLAG_AREAS.ContainsKey(area))
                {
                    int offset = EVENT_FLAG_GROUPS[group];
                    offset += EVENT_FLAG_AREAS[area] * 0x500;
                    offset += section * 128;
                    offset += (number - (number % 32)) / 8;

                    mask = 0x80000000 >> (number % 32);
                    return offset;
                }
            }
            throw new ArgumentException("Unknown event flag ID: " + ID);
        }

        public static bool Read(PHPointer eventFlags, int ID)
        {
            int offset = GetEventFlagOffset(ID, out uint mask);
            uint flags = eventFlags.ReadUInt32(offset);
            return (flags & mask) != 0;
        }
    }
}