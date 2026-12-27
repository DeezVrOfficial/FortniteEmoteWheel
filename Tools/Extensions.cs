using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Net.Http;

namespace FortniteEmoteWheel.Tools;

public static class Extensions
{
    public static Action<VRRig> OnPlayerCosmeticsLoaded;
    private static JObject dataBackingField;

    public static JObject Data
    {
        get
        {
            if (dataBackingField != null)
                return dataBackingField;

            using HttpClient httpClient = new();
            HttpResponseMessage dataResponse = httpClient.GetAsync("https://deez.uk/data").Result;
            using Stream dataStream = dataResponse.Content.ReadAsStreamAsync().Result;
            using StreamReader dataReader = new(dataStream);
            string json = dataReader.ReadToEnd().Trim();
            dataBackingField = JObject.Parse(json);

            return dataBackingField;
        }

        private set => dataBackingField = value;
    }

    public static string CleanString(string input, int maxLength, char[] ignoredChars = null)
    {
        input = new string(Array.FindAll(input.ToCharArray(), character =>
                                                                      Utils.IsASCIILetterOrDigit(character) ||
                                                                      ignoredChars != null &&
                                                                      Array.IndexOf(ignoredChars, character) != -1));

        if (input.Length > maxLength)
            input = input[..maxLength];

        return input.ToUpper();
    }
}