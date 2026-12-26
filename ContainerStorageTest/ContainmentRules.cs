namespace ContainerStorageTest
{
    internal static class ContainmentRules
    {
        internal static bool Allows(string destination, string incoming, bool backpack, bool lockedContainer)
        {
            if (destination == "storage_bay_chem")
                return incoming == "heating_plate" || incoming == "blender" || incoming == "evaporator" || incoming == "chem_finisher";
            bool storage = destination == "makeshift_storage_bay" || destination == "storage_bay" || destination == "storage_bay_large";
            bool machineBay = destination == "machine_bay" || destination == "machine_bay_ext";
            if (!storage && !machineBay) return false;
            if (backpack || lockedContainer) return true;
            return storage && (incoming == "recharger" || incoming == "printer" || incoming == "bottle_printer");
        }
    }
}
