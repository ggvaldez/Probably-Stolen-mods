using System;

namespace ContainerStorageTest
{
    internal static class ContainmentRules
    {
        internal static bool Allows(string destination, string incoming, bool destinationBackpack, bool incomingBackpack, bool lockedContainer, int destW, int destH, int itemW, int itemH)
        {
            if (destinationBackpack && incomingBackpack)
            {
                if (destW <= 0 || destH <= 0 || itemW <= 0 || itemH <= 0) return false;
                return Math.Min(itemW, itemH) < Math.Min(destW, destH) && Math.Max(itemW, itemH) < Math.Max(destW, destH);
            }
            if (destination == "storage_bay_chem")
                return incoming == "heating_plate" || incoming == "blender" || incoming == "evaporator" || incoming == "chem_finisher";
            bool storage = destination == "makeshift_storage_bay" || destination == "storage_bay" || destination == "storage_bay_large";
            bool machineBay = destination == "machine_bay" || destination == "machine_bay_ext";
            if (!storage && !machineBay) return false;
            if (incomingBackpack || lockedContainer) return true;
            return storage && (incoming == "recharger" || incoming == "printer" || incoming == "bottle_printer");
        }
    }
}
