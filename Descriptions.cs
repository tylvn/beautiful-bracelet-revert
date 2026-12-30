using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MegaCrit.Sts2.Core.Logging;

namespace BeautifulBraceletRevert;

/// <summary>
/// Single source of truth for the reverted Beautiful Bracelet localization.
/// The JSON is embedded in the DLL and also packed into the PCK as
/// BeautifulBraceletRevert/localization/&lt;lang&gt;/relics.json.
/// </summary>
internal static class Descriptions
{
	public const string LocTableName = "relics";
	public const string DescriptionKey = "BEAUTIFUL_BRACELET.description";
	public const string EventDescriptionKey = "BEAUTIFUL_BRACELET.eventDescription";

	private static readonly Dictionary<string, Dictionary<string, string>> _byLanguage = Load();

	public static bool TryGet(string language, out Dictionary<string, string> entries)
	{
		return _byLanguage.TryGetValue(language, out entries!);
	}

	private static Dictionary<string, Dictionary<string, string>> Load()
	{
		Dictionary<string, Dictionary<string, string>> fallback = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
		{
			["eng"] = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				[DescriptionKey] = "Upon pickup, [gold]Choose[/gold] [blue]{Cards}[/blue] {Cards:plural:card|cards} in your [gold]Deck[/gold]. [gold]Enchant[/gold] them with [purple]Swift[/purple] [blue]2[/blue].",
				[EventDescriptionKey] = "[gold]Choose[/gold] [blue]{Cards}[/blue] {Cards:plural:card|cards} in your [gold]Deck[/gold]. [gold]Enchant[/gold] them with [purple]Swift {Swift}[/purple]."
			},
			["zhs"] = new Dictionary<string, string>(StringComparer.Ordinal)
			{
				[DescriptionKey] = "拾起时，[gold]选择[/gold]你[gold]牌组[/gold]中的[blue]{Cards}[/blue]张牌，[gold]附魔[/gold]：[purple]迅捷[/purple][blue]2[/blue]。",
				[EventDescriptionKey] = "[gold]选择[/gold]你[gold]牌组[/gold]中的[blue]{Cards}[/blue]张牌，[gold]附魔[/gold]：[purple]迅捷{Swift}[/purple]。"
			}
		};

		try
		{
			using Stream? stream = typeof(Descriptions).Assembly.GetManifestResourceStream("BeautifulBraceletRevert.descriptions.json");
			if (stream == null)
			{
				Log.Warn("[BeautifulBraceletRevert] Embedded descriptions.json missing; using eng/zhs fallback only.", 2);
				return fallback;
			}

			using JsonDocument doc = JsonDocument.Parse(stream);
			Dictionary<string, Dictionary<string, string>> result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
			foreach (JsonProperty languageProp in doc.RootElement.EnumerateObject())
			{
				Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.Ordinal);
				foreach (JsonProperty entry in languageProp.Value.EnumerateObject())
				{
					entries[entry.Name] = entry.Value.GetString() ?? string.Empty;
				}
				result[languageProp.Name] = entries;
			}
			Log.Info($"[BeautifulBraceletRevert] Loaded reverted descriptions for {result.Count} languages.", 2);
			return result;
		}
		catch (Exception ex)
		{
			Log.Warn($"[BeautifulBraceletRevert] Could not load embedded descriptions: {ex.GetType().Name}: {ex.Message}; using eng/zhs fallback.", 2);
			return fallback;
		}
	}
}
