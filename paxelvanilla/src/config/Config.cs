#nullable disable

namespace paxelvanilla.src.config
{
    public class ConfigClient
    {

        public Dictionary<string, bool> RecipeEnabled = new()
        {
            // Vanilla Stone Types
            { "andesite", true },
            { "basalt", true },
            { "chert", true },
            { "granite", true },
            { "peridotite", true },
            { "flint", true },
            { "obsidian", true },

            // Vanilla Metal Types
            { "copper", true },
            { "tinbronze", true },
            { "bismuthbronze", true },
            { "blackbronze", true },
            { "silver", true },
            { "gold", true },
            { "iron", true },
            { "meteoriciron", true },
            { "steel", true },
        };

        public Dictionary<string, bool> LootEnabled = new()
        {
            { "crackedvessel", true },
            { "ruins", true },
        };

        public Dictionary<string, bool> TraderEnabled = new()
        {
            { "buildmaterials", true },
            { "survivalgoods", true },
            { "treasurehunter", true }
        };

        public ConfigClient() { }

        public ConfigClient(ConfigClient previousConfig)
        {
            // Recipe Enabled - Vanilla Stone Types
            RecipeEnabled["andesite"] = previousConfig.RecipeEnabled["andesite"];
            RecipeEnabled["basalt"] = previousConfig.RecipeEnabled["basalt"];
            RecipeEnabled["chert"] = previousConfig.RecipeEnabled["chert"];
            RecipeEnabled["granite"] = previousConfig.RecipeEnabled["granite"];
            RecipeEnabled["peridotite"] = previousConfig.RecipeEnabled["peridotite"];
            RecipeEnabled["flint"] = previousConfig.RecipeEnabled["flint"];
            RecipeEnabled["obsidian"] = previousConfig.RecipeEnabled["obsidian"];

            // Recipe Enabled - Vanilla Metal Types
            RecipeEnabled["copper"] = previousConfig.RecipeEnabled["copper"];
            RecipeEnabled["tinbronze"] = previousConfig.RecipeEnabled["tinbronze"];
            RecipeEnabled["bismuthbronze"] = previousConfig.RecipeEnabled["bismuthbronze"];
            RecipeEnabled["blackbronze"] = previousConfig.RecipeEnabled["blackbronze"];
            RecipeEnabled["silver"] = previousConfig.RecipeEnabled["silver"];
            RecipeEnabled["gold"] = previousConfig.RecipeEnabled["gold"];
            RecipeEnabled["iron"] = previousConfig.RecipeEnabled["iron"];
            RecipeEnabled["meteoriciron"] = previousConfig.RecipeEnabled["meteoriciron"];
            RecipeEnabled["steel"] = previousConfig.RecipeEnabled["steel"];

            // Loot Enabled
            LootEnabled["crackedvessel"] = previousConfig.LootEnabled["crackedvessel"];
            LootEnabled["ruins"] = previousConfig.LootEnabled["ruins"];

            // Trader Enabled
            TraderEnabled["survivalgoods"] = previousConfig.TraderEnabled["survivalgoods"];
            TraderEnabled["buildmaterials"] = previousConfig.TraderEnabled["buildmaterials"];
            TraderEnabled["treasurehunter"] = previousConfig.TraderEnabled["treasurehunter"];
        }
    }
}
