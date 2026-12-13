using System;
using CityBuilder.Core;

namespace CityBuilder.Resources
{
    /// <summary>
    /// What a resource is called in the UI.
    ///
    /// The name itself lives in the localization sheet under `#resource_<type>` -- the key is
    /// derived from the enum rather than stored anywhere, so a new resource needs one row in the
    /// sheet and no code at all. An untranslated one shows its key, which is the point: a blank
    /// label would be a bug nobody notices.
    /// </summary>
    public static class ResourceNames
    {
        public static string Of(ResourceType type) => Localization.Get(KeyFor(type));

        public static string KeyFor(ResourceType type) => "#resource_" + type.ToString().ToLowerInvariant();

        /// <summary>A resource as the sheet writes it: the Russian dropdown name («Дерево», «Медный слиток») or the enum name.
        /// The balance importer and «Правки на лету» (RemoteTweaks) both read names through it.</summary>
        public static bool TryParse(string name, out ResourceType type)
        {
            switch ((name ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "дерево": type = ResourceType.Wood; return true;
                case "камень": type = ResourceType.Stone; return true;
                case "уголь": type = ResourceType.Coal; return true;
                case "медная руда": type = ResourceType.CopperOre; return true;
                case "железная руда": case "железо": type = ResourceType.Iron; return true;
                case "золотая руда": case "золото": type = ResourceType.Gold; return true;
                case "медный слиток": type = ResourceType.CopperBar; return true;
                case "железный слиток": type = ResourceType.IronBar; return true;
                case "золотой слиток": type = ResourceType.GoldBar; return true;
                case "монеты": type = ResourceType.Coins; return true;
                case "еда": type = ResourceType.Food; return true;
            }
            return Enum.TryParse((name ?? string.Empty).Trim(), true, out type) && Enum.IsDefined(typeof(ResourceType), type);
        }
    }
}
