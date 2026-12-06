using System.Collections.Generic;
using Crpg.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Crpg.Game.Saves
{
    /// <summary>How saves are written: indented camelCase JSON, enums as words, nulls left out.</summary>
    public static class SaveFormat
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = new List<JsonConverter> { new StringEnumConverter(new CamelCaseNamingStrategy()) },
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented,
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
        };

        public static readonly JsonSerializer Serializer = JsonSerializer.Create(Settings);

        /// <summary>Builds use the content format, so a saved build reads exactly like a build file.</summary>
        public static readonly JsonSerializer Content = JsonSerializer.Create(ContentLoader.Settings);

        public static JObject ToJson(object value) => JObject.FromObject(value, Serializer);

        public static T From<T>(JToken token) => token.ToObject<T>(Serializer);

        public static string Text(JObject save) => save.ToString(Formatting.Indented);

        public static JObject Parse(string text)
        {
            using (var reader = new JsonTextReader(new System.IO.StringReader(text)) { DateParseHandling = DateParseHandling.None })
            {
                return JObject.Load(reader);
            }
        }
    }
}
