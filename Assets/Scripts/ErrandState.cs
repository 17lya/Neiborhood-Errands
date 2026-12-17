using System;

namespace NeighborhoodErrands
{
    public enum ItemKind { Tangerine, SeedPacket }

    [Serializable]
    public sealed class ErrandState
    {
        public const int Capacity = 4;
        public const int MarketStock = 5;
        public const int TradePrice = 2;

        public int version = 1;
        public int tangerines;
        public int seeds;
        public int pickedCrates;
        public bool planted;
        public float x;
        public float z = -5;

        public int Total => tangerines + seeds;
        public int RemainingCrates => MarketStock - CollectedCrates();
        public int Count(ItemKind item) => item == ItemKind.Tangerine ? tangerines : seeds;

        public bool TryPick(int crate)
        {
            if (crate < 0 || crate >= MarketStock || Total >= Capacity || WasPicked(crate))
                return false;
            pickedCrates |= 1 << crate;
            tangerines++;
            return true;
        }

        public bool WasPicked(int crate) => (pickedCrates & (1 << crate)) != 0;

        public bool TryTrade()
        {
            if (tangerines < TradePrice || seeds != 0 || planted)
                return false;
            tangerines -= TradePrice;
            seeds++;
            return true;
        }

        public bool TryUse(ItemKind item, bool besidePlanter)
        {
            if (item == ItemKind.Tangerine && tangerines > 0)
            {
                if (!planted && seeds == 0 && tangerines + RemainingCrates <= TradePrice)
                    return false;
                tangerines--;
                return true;
            }
            if (item == ItemKind.SeedPacket && besidePlanter && seeds == 1 && !planted)
            {
                seeds--;
                planted = true;
                return true;
            }
            return false;
        }

        public bool IsValid()
        {
            if (version != 1 || tangerines < 0 || tangerines > Capacity ||
                seeds < 0 || seeds > 1 || Total > Capacity || (planted && seeds != 0) ||
                pickedCrates < 0 || pickedCrates >= (1 << MarketStock) ||
                !(x >= -11 && x <= 11 && z >= -8 && z <= 8))
                return false;

            return tangerines + (planted || seeds == 1 ? TradePrice : 0) <= CollectedCrates();
        }

        private int CollectedCrates()
        {
            int collected = 0;
            for (int crate = 0; crate < MarketStock; crate++)
                if (WasPicked(crate))
                    collected++;
            return collected;
        }
    }
}
