#nullable disable

namespace paxelvanilla.src.config
{
    static class ModConfig
    {
        private const string jsonConfig = "Paxel_Vanilla_Config.json";

        public static ConfigClient ReadConfig(ICoreAPI api)
        {
            ConfigClient config;

            try
            {
                config = LoadConfig(api);

                if (config == null)
                {
                    GenerateConfig(api);
                    config = LoadConfig(api);
                }
                else
                {
                    GenerateConfig(api, config);
                }
            }
            catch
            {
                GenerateConfig(api);
                config = LoadConfig(api);
            }

            return config;
        }

        public static void WriteConfig(ICoreAPI api, ConfigClient config) => GenerateConfig(api, config);

        private static ConfigClient LoadConfig(ICoreAPI api)
        {
            return api.LoadModConfig<ConfigClient>(jsonConfig);
        }

        private static void GenerateConfig(ICoreAPI api)
        {
            api.StoreModConfig(new ConfigClient(), jsonConfig);
        }

        private static void GenerateConfig(ICoreAPI api, ConfigClient previousConfig)
        {
            api.StoreModConfig(new ConfigClient(previousConfig), jsonConfig);
        }

    }

}
