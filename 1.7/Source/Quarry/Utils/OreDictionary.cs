using System;
using System.Collections.Generic;
using System.Linq;
//using Multiplayer.API;
using RimWorld;
using Verse;
using UnityEngine;

namespace Quarry {
    [StaticConstructorOnStartup]
    public static class OreDictionary
    {
        public const int MaxWeight = 1000;

		private static SimpleCurve commonalityCurve = new SimpleCurve
        {
			{ new CurvePoint(0.0f, 10f) },
			{ new CurvePoint(0.02f, 9f) },
			{ new CurvePoint(0.04f, 8f) },
			{ new CurvePoint(0.06f, 6f) },
			{ new CurvePoint(0.08f, 3f) },
			{ new CurvePoint(float.MaxValue, 1f) }
		};

		private static Predicate<ThingDef> validOre = 
        (
		(ThingDef def) => def.mineable && 
		def != QuarryDefOf.MineableComponentsIndustrial &&
		def.building != null && 
		def.building.isResourceRock && 
		def.building.mineableThing != null
		);


		public static void Build(bool rebuild = false)
        {
		//	Log.Message("Quarry:: OreDictionary Buld()");
			List<ThingCountExposable> newDict = rebuild || QuarrySettings.oreDictionary.NullOrEmpty() ? new List<ThingCountExposable>() : QuarrySettings.oreDictionary;

			// Get all ThingDefs that have mineable resources
			IEnumerable<ThingDef> ores = DefDatabase<ThingDef>.AllDefs.Where((ThingDef def) => validOre(def));

			// Assign commonality values for ores
			foreach (ThingDef ore in ores) 
			{
				if (rebuild || newDict.NullOrEmpty () || !newDict.Any(x => ore == x.thingDef)) newDict.Add(new ThingCountExposable(ore.building.mineableThing, ValueForMineableOre(ore)));
				else newDict.Find(x => ore == x.thingDef).weight = ValueForMineableOre(ore);
			}

			// Get the rarest mineable ore in the list (ignore zero-weight ores)
			int rarest = int.MaxValue;
			for (int i = 0; i < newDict.Count; i++) {
				int weight = EffectiveWeight(newDict[i]);
				if (weight > 0 && weight < rarest) {
					rarest = weight;
				}
			}
			int num = rarest == int.MaxValue ? 0 : (int)Math.Min((long)rarest + rarest / 2, MaxWeight);

			// Manually add components
			if (rebuild || !newDict.Any(x => ThingDefOf.ComponentIndustrial == x.thingDef)) newDict.Add(new ThingCountExposable(ThingDefOf.ComponentIndustrial, num));
			else newDict.Find(x => ThingDefOf.ComponentIndustrial == x.thingDef).weight = num;
			// Assign this dictionary for the mod to use
			QuarrySettings.oreDictionary = newDict;
		}


		public static int ValueForMineableOre(ThingDef def) {
			if (!validOre(def)) {
				Log.Error($"{Static.Quarry}:: Unable to process def {def.LabelCap} as a mineable resource rock.");
				return 0;
			}
			float valDeep = Mathf.Clamp(def.building.mineableThing.deepCommonality, 0f, 1.5f);
			float valScatter = def.building.mineableScatterCommonality * commonalityCurve.Evaluate(def.building.mineableScatterCommonality);
			float valMarket = Math.Max(def.building.mineableThing.BaseMarketValue / 5f, 2f);

			return (int)((valDeep * valScatter * 50f) / valMarket);
		}


		private static int EffectiveWeight(ThingCountExposable entry) =>
			entry?.Loaded == true && entry.count > 0 ? entry.count : 0;

		private static int TotalWeight(List<ThingCountExposable> entries) {
			int total = 0;
			foreach (var entry in entries) total += EffectiveWeight(entry);
			return total;
		}

		public static float WeightAsPercentageOf(this List<ThingCountExposable> dictionary, int weight) {
			if (dictionary == null || weight <= 0) return 0f;
			int total = TotalWeight(dictionary);
			return total > 0 ? 100f * weight / total : 0f;
		}

		public static ThingDef TakeOne() {
			if (QuarrySettings.oreDictionary == null) Build(true);
			var entries = QuarrySettings.oreDictionary;
			int total = TotalWeight(entries);
			if (total == 0) return null;

			int roll = Rand.Range(0, total);
			foreach (var entry in entries) {
				int weight = EffectiveWeight(entry);
				if (roll < weight) return entry.thingDef;
				roll -= weight;
			}
			return null;
		}
    }
}
