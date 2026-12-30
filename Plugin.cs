using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace BeautifulBraceletRevert;

/// <summary>
/// Reverts the v0.111.0 nerf to the Ancient relic Beautiful Bracelet (华美手镯):
/// instead of enchanting 4 random cards with Swift 2 upon pickup, the player
/// chooses 4 cards in their deck via the native enchantment selection screen.
///
/// Standalone: only depends on sts2.dll + the game's bundled 0Harmony.dll.
/// </summary>
[ModInitializer("Initialize")]
public static class ModEntry
{
	public const string ModId = "BeautifulBraceletRevert";
	public const int CardCount = 4;
	public const int SwiftAmount = 2;

	private static readonly HashSet<string> VerifiedLanguages = new HashSet<string>(StringComparer.Ordinal);
	private static readonly HashSet<string> HealedLanguages = new HashSet<string>(StringComparer.Ordinal);
	private static Type? _braceletType;

	public static void Initialize()
	{
		Harmony harmony = new Harmony(ModId);
		List<string> active = new List<string>();
		List<string> failed = new List<string>();

		Apply("AfterObtainedRevert", delegate
		{
			_braceletType = FindBeautifulBraceletType();
			if (_braceletType == null)
			{
				throw new TypeLoadException("BeautifulBracelet (RelicModel) was not found in sts2.dll");
			}

			MethodInfo? afterObtained = _braceletType.GetMethod("AfterObtained", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (afterObtained == null)
			{
				throw new MissingMethodException("BeautifulBracelet.AfterObtained was not found");
			}

			harmony.Patch(afterObtained,
				new HarmonyMethod(typeof(ModEntry), nameof(AfterObtainedPrefix)),
				null);
			Log.Info($"[BeautifulBraceletRevert] Patched {_braceletType.FullName}.AfterObtained: choose {CardCount} cards -> Swift {SwiftAmount}.", 2);
		}, active, failed);

		Apply("LocalizationSelfHeal", delegate
		{
			MethodInfo? setLanguage = typeof(LocManager).GetMethod("SetLanguageInternal", BindingFlags.Instance | BindingFlags.NonPublic);
			if (setLanguage == null)
			{
				throw new MissingMethodException("LocManager.SetLanguageInternal was not found");
			}

			harmony.Patch(setLanguage,
				null,
				new HarmonyMethod(typeof(ModEntry), nameof(SetLanguageInternalPostfix)));
		}, active, failed);

		if (failed.Count == 0)
		{
			Log.Info($"[BeautifulBraceletRevert] Active: {active.Count}/2 layers installed ({string.Join(", ", active)}).", 2);
		}
		else
		{
			Log.Error($"[BeautifulBraceletRevert] Partially active: {active.Count}/2 layers installed ({string.Join(", ", active)}); failed: {string.Join(", ", failed)}.", 2);
		}
	}

	private static void Apply(string name, Action install, List<string> active, List<string> failed)
	{
		try
		{
			install();
			active.Add(name);
		}
		catch (Exception ex)
		{
			failed.Add(name);
			Log.Error($"[BeautifulBraceletRevert] Could not install '{name}': {ex.GetType().Name}: {ex.Message}", 2);
		}
	}

	private static Type? FindBeautifulBraceletType()
	{
		Assembly assembly = typeof(RelicModel).Assembly;
		Type? direct = assembly.GetType("MegaCrit.Sts2.Core.Models.Relics.BeautifulBracelet", throwOnError: false);
		if (direct != null && typeof(RelicModel).IsAssignableFrom(direct))
		{
			return direct;
		}

		try
		{
			return assembly.GetTypes().FirstOrDefault(t => t.Name == "BeautifulBracelet" && typeof(RelicModel).IsAssignableFrom(t));
		}
		catch (ReflectionTypeLoadException ex)
		{
			return ex.Types.Where(t => t != null).FirstOrDefault(t => t!.Name == "BeautifulBracelet" && typeof(RelicModel).IsAssignableFrom(t));
		}
	}

	private static bool IsBeautifulBracelet(RelicModel relic)
	{
		return _braceletType != null && _braceletType.IsInstanceOfType(relic);
	}

	/// <summary>
	/// Replaces the vanilla random-enchant implementation with the native
	/// "select cards to enchant" screen, keeping the CanonicalVars values (4 / Swift 2).
	/// </summary>
	private static bool AfterObtainedPrefix(object __instance, ref Task __result)
	{
		if (__instance is not RelicModel relic || !IsBeautifulBracelet(relic))
		{
			return true;
		}

		__result = ChooseAndEnchant(relic);
		return false;
	}

	private static async Task ChooseAndEnchant(RelicModel relic)
	{
		try
		{
			Player player = relic.Owner;
			EnchantmentModel swift = ModelDb.Enchantment<Swift>();
			int count = GetVarInt(relic, "Cards", CardCount);
			int amount = GetVarInt(relic, "Swift", SwiftAmount);

			CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, count);
			IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForEnchantment(player, swift, amount, prefs);

			int enchanted = 0;
			foreach (CardModel card in selected)
			{
				if (card == null || !swift.CanEnchant(card))
				{
					continue;
				}

				CardCmd.Enchant<Swift>(card, amount);
				NCardEnchantVfx? vfx = NCardEnchantVfx.Create(card);
				if (vfx != null)
				{
					NRun.Instance?.GlobalUi.CardPreviewContainer.AddChildSafely(vfx);
				}
				enchanted++;
			}

			Log.Info($"[BeautifulBraceletRevert] Player chose {enchanted} card(s); applied Swift {amount}.", 2);
		}
		catch (Exception ex)
		{
			Log.Error($"[BeautifulBraceletRevert] Choose-and-enchant failed: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}", 2);
		}
	}

	private static int GetVarInt(RelicModel relic, string key, int fallback)
	{
		try
		{
			if (relic.DynamicVars.TryGetValue(key, out DynamicVar? var) && var != null && var.IntValue > 0)
			{
				return var.IntValue;
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BeautifulBraceletRevert] Could not read DynamicVar '{key}': {ex.Message}; using {fallback}.", 2);
		}
		return fallback;
	}

	private static void SetLanguageInternalPostfix(object[]? __args)
	{
		if (__args == null)
		{
			return;
		}

		string? language = null;
		Dictionary<string, LocTable>? tables = null;
		foreach (object? arg in __args)
		{
			if (arg is string lang)
			{
				language = lang;
			}
			else if (arg is Dictionary<string, LocTable> locTables)
			{
				tables = locTables;
			}
		}

		if (language == null || tables == null)
		{
			return;
		}

		if (EnforceDescriptions(tables, language, out string changed))
		{
			if (HealedLanguages.Add(language))
			{
				Log.Warn($"[BeautifulBraceletRevert] Localization self-heal for '{language}': {changed}", 2);
			}
		}
		else if (VerifiedLanguages.Add(language) &&
			tables.TryGetValue(Descriptions.LocTableName, out LocTable? relics) &&
			relics != null &&
			relics.HasEntry(Descriptions.DescriptionKey))
		{
			Log.Info($"[BeautifulBraceletRevert] Localization verified for '{language}': choose-{CardCount}-cards text is active.", 2);
		}
	}

	internal static bool EnforceDescriptions(Dictionary<string, LocTable> tables, string language, out string changed)
	{
		changed = string.Empty;
		if (!tables.TryGetValue(Descriptions.LocTableName, out LocTable? relics) || relics == null)
		{
			return false;
		}

		if (!Descriptions.TryGet(language, out Dictionary<string, string> entries))
		{
			return false;
		}

		List<string> diffs = new List<string>();
		try
		{
			foreach (KeyValuePair<string, string> entry in entries)
			{
				string before = relics.HasEntry(entry.Key) ? relics.GetRawText(entry.Key) : "<missing>";
				if (before == entry.Value)
				{
					continue;
				}

				relics.MergeWith(new Dictionary<string, string> { [entry.Key] = entry.Value });
				diffs.Add($"{entry.Key}: '{before}' -> '{entry.Value}'");
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BeautifulBraceletRevert] Localization check skipped for '{language}': {ex.Message}", 2);
			return false;
		}

		if (diffs.Count > 0)
		{
			changed = string.Join("; ", diffs);
			return true;
		}
		return false;
	}
}
